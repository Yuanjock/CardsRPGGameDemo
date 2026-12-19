using System;

/// <summary>
/// 单个客户端的包解析器，负责处理 TCP 的粘包/分包。
///
/// 每个 ClientSocket 持有一个实例，内部维护一个可增长的接收缓冲区：
///   - 收到的字节先追加到缓冲区；
///   - 只要缓冲区里凑够 8 字节包头，就读取协议号和包体长度；
///   - 包体长度合法且数据到齐，就切出一个完整包交给 SocketManager.Dispatch；
///   - 然后继续循环解析，处理“一次收到多个包”（粘包）。
///
/// 协议号与包体含义由上层决定（后续接 protobuf 时，body 就是 protobuf 序列化后的字节）。
/// </summary>
public sealed class MsgHandler
{
    private readonly ClientSocket client;
    private readonly SocketManager manager;

    private byte[] buffer = new byte[1024];
    private int buffered;

    public MsgHandler(ClientSocket client, SocketManager manager)
    {
        this.client = client ?? throw new ArgumentNullException(nameof(client));
        this.manager = manager ?? throw new ArgumentNullException(nameof(manager));
    }

    /// <summary>当前已缓存、还未解析的字节数（排查用）。</summary>
    public int BufferedLength => buffered;

    /// <summary>
    /// 收到一段原始字节（一次 Receive 的结果），追加进缓冲区并尽可能多地解析出完整包。
    /// 由 ClientSocket 的接收循环调用，运行在后台线程。
    /// </summary>
    public void OnReceive(byte[] data, int offset, int count)
    {
        if (data == null || count <= 0)
            return;

        EnsureCapacity(buffered + count);
        Buffer.BlockCopy(data, offset, buffer, buffered, count);
        buffered += count;

        while (TryParsePacket(out int protocolId, out byte[] body))
        {
            manager.Dispatch(client, protocolId, body);
        }
    }

    /// <summary>清空未解析的缓存（连接重置时用）。</summary>
    public void Reset()
    {
        buffered = 0;
    }

    private bool TryParsePacket(out int protocolId, out byte[] body)
    {
        protocolId = 0;
        body = null;

        // 包头都没收全，继续等
        if (buffered < PacketCodec.HeaderSize)
            return false;

        protocolId = PacketCodec.ReadInt32LittleEndian(buffer, 0);
        int bodyLength = PacketCodec.ReadInt32LittleEndian(buffer, 4);

        if (bodyLength < 0 || bodyLength > PacketCodec.MaxBodySize)
            throw new InvalidOperationException(
                "非法的包体长度: " + bodyLength + "，客户端: " + client.Address);

        int packetLength = PacketCodec.HeaderSize + bodyLength;
        if (buffered < packetLength)
            return false;

        body = new byte[bodyLength];
        if (bodyLength > 0)
            Buffer.BlockCopy(buffer, PacketCodec.HeaderSize, body, 0, bodyLength);

        // 把已消费的包头+包体移出缓冲区（剩下的可能是下一个包的一部分）
        int remain = buffered - packetLength;
        if (remain > 0)
            Buffer.BlockCopy(buffer, packetLength, buffer, 0, remain);
        buffered = remain;

        return true;
    }

    private void EnsureCapacity(int required)
    {
        if (required <= buffer.Length)
            return;

        int size = buffer.Length;
        while (size < required)
            size *= 2;

        Array.Resize(ref buffer, size);
    }
}