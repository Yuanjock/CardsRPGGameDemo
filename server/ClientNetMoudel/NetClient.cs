using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Google.Protobuf;

/// <summary>
/// 客户端网络类（纯 .NET 实现，可直接移植到 Unity 的 .NET Standard 2.1 工程）。
///
/// 功能：
///   - ConnectAsync(host, port, timeout) 连接服务器；
///   - Send(protocolId, body) 按约定组包：4 字节协议号 + 4 字节包体长度 + 包体，一次性整包发送；
///   - 接收循环自动处理 TCP 粘包/分包，解析出完整包后交给消息处理中心（MsgCenter）；
///   - 内置心跳：定时发送协议 0 的空包，服务器会原样回发；超过 HeartbeatTimeoutMs 没收到任何数据则断开。
///
/// 注意：
///   - 在 Unity 主线程创建（Awake/Start 里第一次访问 NetClient.Instance）时，
///     收包和连接回调会自动切回主线程；如果在后台线程创建，则回调仍在后台线程执行；
///   - 本类使用 TcpClient/NetworkStream，WebGL 平台不可用（WebGL 需改用浏览器 WebSocket）。
/// </summary>
public sealed class NetClient :Singleton<NetClient>, IDisposable, INetConnection
{
    private static readonly double TimestampToMs = 1000.0 / Stopwatch.Frequency;

    private readonly ConcurrentQueue<byte[]> sendQueue = new ConcurrentQueue<byte[]>();
    private readonly SemaphoreSlim sendSignal = new SemaphoreSlim(0);

    private CancellationTokenSource cancellation = new CancellationTokenSource();
    private TcpClient tcpClient;
    private NetworkStream stream;
    private Task receiveTask;
    private Task sendTask;
    private Task heartbeatTask;
    private Task heartbeatWatchTask;

    private byte[] receiveBuffer = new byte[1024];
    private int buffered;
    private long lastReceiveMs;
    private int connected;
    private readonly SynchronizationContext callbackContext;

    /// <summary>服务器地址（连接成功后为 IP:Port）。</summary>
    public string Address { get; private set; } = string.Empty;

    /// <summary>是否已连接。</summary>
    public bool IsConnected => Volatile.Read(ref connected) == 1 && tcpClient != null && tcpClient.Connected;

    /// <summary>距离最后一次收到数据的毫秒数。</summary>
    public long IdleMs => NowMs() - Volatile.Read(ref lastReceiveMs);

    /// <summary>心跳发送间隔（毫秒），&lt;= 0 表示不心跳。</summary>
    public int HeartbeatIntervalMs = 10000;

    /// <summary>心跳超时（毫秒），超过这个时间没收到任何数据就断开，&lt;= 0 表示不检测。</summary>
    public int HeartbeatTimeoutMs = 30000;

    /// <summary>心跳超时检测间隔（毫秒）。</summary>
    public int HeartbeatCheckIntervalMs = 1000;

    /// <summary>连接成功（主线程，若构造时捕获到主线程上下文）。</summary>
    public event Action OnConnected;

    /// <summary>连接断开（主线程，若构造时捕获到主线程上下文；主动 Close 或异常都会触发一次）。</summary>
    public event Action OnDisconnected;

    /// <summary>网络异常（主线程，若构造时捕获到主线程上下文）。</summary>
    public event Action<Exception> OnError;

    public NetClient()
    {
        // 在 Unity 主线程创建时捕获主线程上下文；收包/连接回调会自动切回主线程。
        callbackContext = SynchronizationContext.Current;
    }

    /// <summary>把回调切到主线程执行（没有上下文时直接执行，例如服务器端）。</summary>
    private void RaiseOnMainThread(Action action)
    {
        if (action == null)
            return;

        SynchronizationContext context = callbackContext;
        if (context != null && SynchronizationContext.Current != context)
            context.Post(_ => action(), null);
        else
            action();
    }

    /// <summary>消息包统一切到主线程后再交给消息处理中心。</summary>
    private void DispatchPacket(NetPacket packet)
    {
        SynchronizationContext context = callbackContext;
        if (context != null && SynchronizationContext.Current != context)
            context.Post(_ => MsgCenter.Instance.Dispatch(packet), null);
        else
            MsgCenter.Instance.Dispatch(packet);
    }

    private static long NowMs()
    {
        return (long)(Stopwatch.GetTimestamp() * TimestampToMs);
    }

    /// <summary>
    /// 连接服务器。
    /// </summary>
    public async Task<bool> ConnectAsync(string host, int port, int timeoutMs = 5000)
    {
        if (IsConnected)
            throw new InvalidOperationException("NetClient 已经连接: " + Address);

        if (string.IsNullOrEmpty(host))
            throw new ArgumentException("host 不能为空", nameof(host));
        if (port <= 0 || port > 65535)
            throw new ArgumentOutOfRangeException(nameof(port), "端口必须在 1~65535 之间");

        Cleanup();
        cancellation = new CancellationTokenSource();
        buffered = 0;
        Address = host + ":" + port;

        tcpClient = new TcpClient();
        tcpClient.NoDelay = true;

        try
        {
            Task connectTask = tcpClient.ConnectAsync(host, port);
            Task completed = await Task.WhenAny(connectTask, Task.Delay(timeoutMs == 0 ? 5000 : timeoutMs)).ConfigureAwait(false);

            if (completed != connectTask)
            {
                Debuger.LogError("连接超时: " + Address);
                Cleanup();
                return false;
            }

            await connectTask.ConfigureAwait(false);
        }
        catch (Exception e)
        {
            Debuger.LogError("连接失败: " + Address + "，" + e.Message);
            RaiseOnMainThread(() => OnError?.Invoke(e));
            Cleanup();
            return false;
        }

        stream = tcpClient.GetStream();
        Address = tcpClient.Client.RemoteEndPoint != null ? tcpClient.Client.RemoteEndPoint.ToString() : Address;
        Volatile.Write(ref lastReceiveMs, NowMs());
        Volatile.Write(ref connected, 1);

        Debuger.Log("已连接服务器: " + Address);
        RaiseOnMainThread(() => OnConnected?.Invoke());

        CancellationToken token = cancellation.Token;
        receiveTask = ReceiveLoopAsync(token);
        sendTask = SendLoopAsync(token);

        if (HeartbeatIntervalMs > 0)
            heartbeatTask = HeartbeatLoopAsync(token);
        if (HeartbeatTimeoutMs > 0)
            heartbeatWatchTask = HeartbeatWatchAsync(token);

        return true;
    }

    /// <summary>连接服务器（不等待结果，失败会走 OnError/日志）。</summary>
    public void Connect(string host, int port, int timeoutMs = 5000)
    {
        _ = ConnectAsync(host, port, timeoutMs);
    }

    /// <summary>
    /// 发送一个业务包：内部组包为“4 字节协议号 + 4 字节长度 + 包体”后整包发送。
    /// 线程安全，可以在任意线程调用。
    /// </summary>
    public void Send(int protocolId, byte[] body)
    {
        if (!IsConnected)
        {
            Debuger.LogError("发送失败，未连接: protocolId=" + protocolId);
            return;
        }

        byte[] packet;
        try
        {
            packet = PacketCodec.Build(protocolId, body);
        }
        catch (Exception e)
        {
            Debuger.LogError("打包失败 protocolId=" + protocolId + ": " + e.Message);
            return;
        }

        sendQueue.Enqueue(packet);
        sendSignal.Release();
    }

    /// <summary>按消息序列号发送一个包（INetConnection 接口实现）。</summary>
    public void Send(MsgId id, byte[] body)
    {
        Send((int)id, body);
    }

    /// <summary>把 protobuf 消息序列化后按序列号发送。</summary>
    public void Send<T>(MsgId id, T message) where T : class, IMessage
    {
        Send((int)id, MsgCodec.Instance.Serialize(message));
    }

    /// <summary>主动关闭连接（幂等）。</summary>
    public void Close()
    {
        if (Interlocked.Exchange(ref connected, 0) == 0)
            return;

        try { cancellation.Cancel(); } catch { }
        try { stream?.Close(); } catch { }
        try { tcpClient?.Close(); } catch { }

        Debuger.Log("已断开服务器: " + Address);
        RaiseOnMainThread(() => OnDisconnected?.Invoke());
    }

    public void Dispose()
    {
        Close();
        Cleanup();
    }

    // ------------------------------------------------------------------ 内部循环

    private async Task ReceiveLoopAsync(CancellationToken token)
    {
        byte[] buffer = new byte[8192];
        try
        {
            while (!token.IsCancellationRequested)
            {
                int received = await stream.ReadAsync(buffer, 0, buffer.Length, token).ConfigureAwait(false);
                if (received <= 0)
                    break;

                Volatile.Write(ref lastReceiveMs, NowMs());
                AppendAndParse(buffer, 0, received);
            }
        }
        catch (OperationCanceledException)
        {
            // 正常关闭
        }
        catch (ObjectDisposedException)
        {
            // 正常关闭
        }
        catch (Exception e)
        {
            Debuger.LogError("接收异常: " + e.Message);
            RaiseOnMainThread(() => OnError?.Invoke(e));
        }
        finally
        {
            Close();
        }
    }

    private async Task SendLoopAsync(CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                await sendSignal.WaitAsync(token).ConfigureAwait(false);

                while (sendQueue.TryDequeue(out byte[] packet))
                {
                    await stream.WriteAsync(packet, 0, packet.Length, token).ConfigureAwait(false);
                    await stream.FlushAsync(token).ConfigureAwait(false);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // 正常关闭
        }
        catch (Exception e)
        {
            Debuger.LogError("发送异常: " + e.Message);
            RaiseOnMainThread(() => OnError?.Invoke(e));
            Close();
        }
    }

    private async Task HeartbeatLoopAsync(CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                await Task.Delay(HeartbeatIntervalMs, token).ConfigureAwait(false);

                if (IsConnected)
                    Send(PacketCodec.HeartbeatProtocolId, Array.Empty<byte>());
            }
        }
        catch (OperationCanceledException)
        {
            // 正常关闭
        }
    }

    private async Task HeartbeatWatchAsync(CancellationToken token)
    {
        int checkInterval = HeartbeatCheckIntervalMs > 0 ? HeartbeatCheckIntervalMs : 1000;
        try
        {
            while (!token.IsCancellationRequested)
            {
                await Task.Delay(checkInterval, token).ConfigureAwait(false);

                if (HeartbeatTimeoutMs <= 0)
                    continue;

                long idleMs = IdleMs;
                if (idleMs > HeartbeatTimeoutMs)
                {
                    Debuger.LogError("服务器心跳超时: " + Address + "，空闲 " + idleMs + "ms");
                    Close();
                    return;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // 正常关闭
        }
    }

    // ------------------------------------------------------------------ 粘包/分包

    private void AppendAndParse(byte[] data, int offset, int count)
    {
        EnsureCapacity(buffered + count);
        Buffer.BlockCopy(data, offset, receiveBuffer, buffered, count);
        buffered += count;

        while (TryParsePacket(out int protocolId, out byte[] body))
        {
            // 心跳回包不派发给业务
            if (protocolId == PacketCodec.HeartbeatProtocolId)
                continue;

            // 交给消息处理中心，由它按序列号找到具体处理器
            DispatchPacket(new NetPacket((MsgId)protocolId, body, this));
        }
    }

    private bool TryParsePacket(out int protocolId, out byte[] body)
    {
        protocolId = 0;
        body = null;

        if (buffered < PacketCodec.HeaderSize)
            return false;

        protocolId = PacketCodec.ReadInt32LittleEndian(receiveBuffer, 0);
        int bodyLength = PacketCodec.ReadInt32LittleEndian(receiveBuffer, 4);

        if (bodyLength < 0 || bodyLength > PacketCodec.MaxBodySize)
        {
            Debuger.LogError("非法的包体长度: " + bodyLength);
            Close();
            return false;
        }

        int packetLength = PacketCodec.HeaderSize + bodyLength;
        if (buffered < packetLength)
            return false;

        body = new byte[bodyLength];
        if (bodyLength > 0)
            Buffer.BlockCopy(receiveBuffer, PacketCodec.HeaderSize, body, 0, bodyLength);

        int remain = buffered - packetLength;
        if (remain > 0)
            Buffer.BlockCopy(receiveBuffer, packetLength, receiveBuffer, 0, remain);
        buffered = remain;

        return true;
    }

    private void EnsureCapacity(int required)
    {
        if (required <= receiveBuffer.Length)
            return;

        int size = receiveBuffer.Length;
        while (size < required)
            size *= 2;

        Array.Resize(ref receiveBuffer, size);
    }

    private void Cleanup()
    {
        try { cancellation.Cancel(); } catch { }
        try { stream?.Close(); } catch { }
        try { tcpClient?.Close(); } catch { }

        stream = null;
        tcpClient = null;
        buffered = 0;

        while (sendQueue.TryDequeue(out _)) { }
    }
}
