using System;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// 封装一个已连接的客户端 Socket：
///   - 负责接收循环（ReceiveLoopAsync），把原始字节交给 MsgHandler 处理粘包/分包；
///   - 负责发送接口（Send / SendAsync），内部串行化，避免多线程同时 Send 交错；
///   - 负责连接关闭与资源释放。
///
/// 注意：接收/发送都运行在线程池线程上，业务层不要在回调里直接操作 Unity/主线程状态，
/// 需要切回主线程时请自行投递到主线程队列。
/// </summary>
public sealed class ClientSocket : IDisposable, INetConnection
{
    private readonly Socket socket;
    private readonly SocketManager manager;
    private readonly MsgHandler msgHandler;
    private readonly SemaphoreSlim sendLock = new SemaphoreSlim(1, 1);
    private readonly CancellationTokenSource cancellation = new CancellationTokenSource();

    private int closed;

    // ---------------- 战斗结果（每个客户端保存自己最近一场战斗） ----------------
    private readonly object battleSync = new object();
    private Task<bool> battleTask;
    private int battleID;
    private bool battleIsWin;
    private bool hasBattleResult;

    /// <summary>最后一次收到数据的时刻（Environment.TickCount64，毫秒）。</summary>
    private long lastReceiveMs;

    /// <summary>客户端地址（IP:Port），也是 SocketManager 字典的 key。</summary>
    public string Address { get; }

    /// <summary>底层 Socket（尽量不要在业务层直接使用）。</summary>
    public Socket Socket => socket;

    /// <summary>连接建立时间。</summary>
    public DateTime ConnectedTime { get; }

    /// <summary>该客户端的包解析器（每个客户端独立缓存）。</summary>
    public MsgHandler MsgHandler => msgHandler;

    /// <summary>是否仍然连接中。</summary>
    public bool IsConnected => Volatile.Read(ref closed) == 0;

    /// <summary>最近一次战斗的 id（未开始为 0）。</summary>
    public int BattleID
    {
        get { lock (battleSync) return battleID; }
    }

    /// <summary>最近一次战斗是否胜利（结果未就绪时无意义）。</summary>
    public bool BattleIsWin
    {
        get { lock (battleSync) return battleIsWin; }
    }

    /// <summary>最近一次战斗的结果是否已经写入。</summary>
    public bool HasBattleResult
    {
        get { lock (battleSync) return hasBattleResult; }
    }

    /// <summary>距离最后一次收到数据的毫秒数（心跳超时判断用）。</summary>
    public long IdleMs => Environment.TickCount64 - Volatile.Read(ref lastReceiveMs);

    /// <summary>最后一次收到数据的本地时间。</summary>
    public DateTime LastReceiveTime => DateTime.Now.AddMilliseconds(-IdleMs);

    /// <summary>收到任意数据时刷新活跃时间。</summary>
    internal void MarkReceive()
    {
        Volatile.Write(ref lastReceiveMs, Environment.TickCount64);
    }

    /// <summary>
    /// 记录新的战斗 id，并在后台线程执行战斗。
    /// 战斗结束后把胜负写回本连接，供后续 BattleResultRequest 查询。
    /// </summary>
    public void BeginBattle(int id, Func<bool> runBattle)
    {
        if (runBattle == null)
            throw new ArgumentNullException(nameof(runBattle));

        lock (battleSync)
        {
            battleID = id;
            battleIsWin = false;
            hasBattleResult = false;
            battleTask = Task.Run(() =>
            {
                bool win = false;
                try
                {
                    win = runBattle();
                }
                catch (Exception e)
                {
                    Debuger.LogError("客户端 " + Address + " 战斗执行异常: " + e);
                }

                lock (battleSync)
                {
                    // 已经被新的一场战斗覆盖，丢弃旧结果
                    if (battleID != id)
                        return win;

                    battleIsWin = win;
                    hasBattleResult = true;
                }
                return win;
            });
        }
    }

    /// <summary>
    /// 查询指定战斗的结果；如果战斗还没跑完，最多等待 timeoutMs 毫秒。
    /// 返回 false 表示 id 不匹配或等待超时。
    /// </summary>
    public bool TryGetBattleResult(int id, int timeoutMs, out bool isWin)
    {
        isWin = false;

        Task<bool> task;
        lock (battleSync)
        {
            if (id != battleID)
                return false;

            if (hasBattleResult)
            {
                isWin = battleIsWin;
                return true;
            }

            task = battleTask;
        }

        if (task != null)
        {
            try { task.Wait(timeoutMs); }
            catch { }
        }

        lock (battleSync)
        {
            if (id != battleID || !hasBattleResult)
                return false;

            isWin = battleIsWin;
            return true;
        }
    }

    internal ClientSocket(Socket socket, SocketManager manager)
    {
        this.socket = socket ?? throw new ArgumentNullException(nameof(socket));
        this.manager = manager ?? throw new ArgumentNullException(nameof(manager));
        Address = socket.RemoteEndPoint != null ? socket.RemoteEndPoint.ToString() : "unknown";
        ConnectedTime = DateTime.Now;
        lastReceiveMs = Environment.TickCount64;
        msgHandler = new MsgHandler(this, manager);
    }

    /// <summary>启动接收循环（由 SocketManager 在连接建立后调用）。</summary>
    internal async Task ReceiveLoopAsync()
    {
        byte[] buffer = new byte[8192];
        CancellationToken token = cancellation.Token;

        try
        {
            while (!token.IsCancellationRequested)
            {
                int received = await socket.ReceiveAsync(
                    new ArraySegment<byte>(buffer), SocketFlags.None, token).ConfigureAwait(false);

                if (received <= 0)
                    break;

                MarkReceive();
                msgHandler.OnReceive(buffer, 0, received);
            }
        }
        catch (OperationCanceledException)
        {
            // 正常关闭
        }
        catch (ObjectDisposedException)
        {
            // Socket 已被关闭
        }
        catch (Exception e)
        {
            Debuger.LogError("客户端接收异常 [" + Address + "]: " + e.Message);
        }
        finally
        {
            manager.HandleClientClosed(this);
        }
    }

    /// <summary>
    /// 发送一个包（4 字节协议号 + 4 字节长度 + 包体）。
    /// 这是“投递”接口，不等待发送完成；失败会记录日志并关闭连接。
    /// </summary>
    public void Send(int protocolId, byte[] body)
    {
        _ = SendAsync(protocolId, body);
    }

    /// <summary>按消息序列号发送一个包（INetConnection 接口实现）。</summary>
    public void Send(MsgId id, byte[] body)
    {
        Send((int)id, body);
    }

    /// <summary>发送一个包并等待发送完成。</summary>
    public async Task<bool> SendAsync(int protocolId, byte[] body)
    {
        if (!IsConnected)
            return false;

        byte[] packet;
        try
        {
            packet = PacketCodec.Build(protocolId, body);
        }
        catch (Exception e)
        {
            Debuger.LogError("打包失败 protocolId=" + protocolId + ": " + e.Message);
            return false;
        }

        await sendLock.WaitAsync().ConfigureAwait(false);
        try
        {
            int offset = 0;
            while (offset < packet.Length)
            {
                int sent = await socket.SendAsync(
                    new ArraySegment<byte>(packet, offset, packet.Length - offset),
                    SocketFlags.None).ConfigureAwait(false);

                if (sent <= 0)
                    return false;

                offset += sent;
            }

            return true;
        }
        catch (Exception e)
        {
            Debuger.LogError("客户端发送异常 [" + Address + "]: " + e.Message);
            Close();
            return false;
        }
        finally
        {
            sendLock.Release();
        }
    }

    /// <summary>关闭连接（幂等）。</summary>
    public void Close()
    {
        if (Interlocked.Exchange(ref closed, 1) != 0)
            return;

        try { cancellation.Cancel(); } catch { }
        try { socket.Shutdown(SocketShutdown.Both); } catch { }
        try { socket.Close(); } catch { }
    }

    public void Dispose()
    {
        Close();
    }
}
