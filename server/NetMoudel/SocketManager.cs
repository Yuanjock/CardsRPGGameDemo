using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// TCP 网络管理类（核心网络模块的服务端部分）：
///   - Initialize(port) 创建监听 Socket、启动 Accept 循环和心跳检测；
///   - Clients 字典保存所有在线客户端，key = ClientSocket 的地址（IP:Port）；
///   - 收到完整包后交给 MsgCenter（消息处理中心），由它按序列号找到具体处理器。
///
/// 线程说明：
///   - Accept / Receive 都在线程池线程执行；
///   - ClientConnected/ClientDisconnected 也在后台线程触发；
///   - 业务消息最终由 MsgCenter.Dispatch 在后台线程分发，Unity 侧需要自行切回主线程。
/// </summary>
public sealed class SocketManager : Singleton<SocketManager>
{
    private readonly ConcurrentDictionary<string, ClientSocket> clients =
        new ConcurrentDictionary<string, ClientSocket>();

    private TcpListener listener;
    private CancellationTokenSource cancellation;
    private int running;

    /// <summary>
    /// 预留的心跳协议号：客户端定时发送这个包（包体可为空），服务器原样回发，
    /// 双方都用“最后一次收到数据的时间”判断对方是否存活。业务协议不要占用 0。
    /// </summary>
    public const int HeartbeatProtocolId = PacketCodec.HeartbeatProtocolId;

    /// <summary>心跳超时毫秒数：超过这么久没收到任何数据就断开该客户端。</summary>
    public int HeartbeatTimeoutMs = 30000;

    /// <summary>心跳检测间隔毫秒数。</summary>
    public int HeartbeatCheckIntervalMs = 1000;

    /// <summary>在线客户端，key 为客户端地址（IP:Port）。</summary>
    public ConcurrentDictionary<string, ClientSocket> Clients => clients;

    /// <summary>监听端口（未启动时为 0）。</summary>
    public int Port { get; private set; }

    /// <summary>是否已启动监听。</summary>
    public bool IsRunning => Volatile.Read(ref running) == 1;

    public event Action<ClientSocket> ClientConnected;
    public event Action<ClientSocket> ClientDisconnected;

    /// <summary>初始化 Socket 并开始监听。</summary>
    /// <param name="port">监听端口</param>
    /// <param name="backlog">等待队列长度</param>
    public void Initialize(int port, int backlog = 128)
    {
        if (IsRunning)
            throw new InvalidOperationException("SocketManager 已经启动，端口: " + Port);

        if (port <= 0 || port > 65535)
            throw new ArgumentOutOfRangeException(nameof(port), "端口必须在 1~65535 之间");

        cancellation = new CancellationTokenSource();

        listener = new TcpListener(IPAddress.Any, port);
        listener.Start(backlog);

        Port = port;
        Volatile.Write(ref running, 1);

        Debuger.Log("SocketManager 开始监听端口: " + port);
        _ = AcceptLoopAsync(cancellation.Token);
        _ = HeartbeatLoopAsync(cancellation.Token);
    }

    private async Task AcceptLoopAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            Socket socket;
            try
            {
                socket = await listener.AcceptSocketAsync().ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (SocketException e)
            {
                if (token.IsCancellationRequested)
                    break;

                Debuger.LogError("接受连接异常: " + e.SocketErrorCode + " " + e.Message);
                continue;
            }
            catch (Exception e)
            {
                Debuger.LogError("接受连接异常: " + e.Message);
                break;
            }

            ClientSocket client = null;
            try
            {
                client = new ClientSocket(socket, this);

                // 同一地址重连时，先关闭旧连接
                ClientSocket old;
                if (clients.TryGetValue(client.Address, out old) && old != client)
                    old.Close();

                clients[client.Address] = client;

                Debuger.Log("客户端连接: " + client.Address + "，当前在线: " + clients.Count);
                ClientConnected?.Invoke(client);

                _ = client.ReceiveLoopAsync();
            }
            catch (Exception e)
            {
                Debuger.LogError("处理新连接异常: " + e.Message);
                client?.Close();
                try { socket.Close(); } catch { }
            }
        }
    }

    /// <summary>心跳检测：定期扫描所有客户端，长时间没有收到任何数据就断开。</summary>
    private async Task HeartbeatLoopAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(HeartbeatCheckIntervalMs, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            int timeout = HeartbeatTimeoutMs;
            if (timeout <= 0)
                continue;

            foreach (ClientSocket client in clients.Values)
            {
                if (!client.IsConnected)
                    continue;

                long idleMs = client.IdleMs;
                if (idleMs > timeout)
                {
                    Debuger.LogError("客户端心跳超时: " + client.Address + "，空闲 " + idleMs + "ms");
                    client.Close();
                }
            }
        }
    }

    /// <summary>
    /// 由 ClientSocket 的接收循环在解析出完整包后调用：
    /// 心跳包在这里直接处理，业务包交给消息处理中心（MsgCenter）。
    /// </summary>
    internal void Dispatch(ClientSocket client, int protocolId, byte[] body)
    {
        try
        {
            // 心跳包：刷新活跃时间并原样回发，让客户端也能判断服务器存活
            if (protocolId == HeartbeatProtocolId)
            {
                client.MarkReceive();
                client.Send(HeartbeatProtocolId, body);
                return;
            }

            MsgCenter.Instance.Dispatch(new NetPacket((MsgId)protocolId, body, client));
        }
        catch (Exception e)
        {
            Debuger.LogError("协议处理异常 protocolId=" + protocolId + "，客户端 " + client.Address + ": " + e);
        }
    }

    /// <summary>由 ClientSocket 在断开时调用（内部使用）。</summary>
    internal void HandleClientClosed(ClientSocket client)
    {
        if (client == null)
            return;

        bool removed = clients.TryRemove(
            new KeyValuePair<string, ClientSocket>(client.Address, client));

        client.Close();

        if (!removed)
            return;

        Debuger.Log("客户端断开: " + client.Address + "，当前在线: " + clients.Count);
        ClientDisconnected?.Invoke(client);
    }

    /// <summary>向所有在线客户端广播一个包。</summary>
    public void Broadcast(MsgId id, byte[] body)
    {
        foreach (ClientSocket client in clients.Values)
        {
            if (client.IsConnected)
                client.Send(id, body);
        }
    }

    /// <summary>停止监听并关闭所有客户端连接。</summary>
    public void Stop()
    {
        if (Interlocked.Exchange(ref running, 0) == 0)
            return;

        Debuger.Log("SocketManager 停止监听端口: " + Port);

        try { cancellation.Cancel(); } catch { }

        try { listener.Stop(); } catch { }
        listener = null;

        foreach (ClientSocket client in clients.Values)
            client.Close();

        clients.Clear();

        try { cancellation.Dispose(); } catch { }
        cancellation = null;

        Port = 0;
    }
}