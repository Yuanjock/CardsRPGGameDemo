/// <summary>
/// 网络连接抽象：服务器端的 ClientSocket 和客户端的 NetClient 都实现它，
/// 这样消息处理器可以统一通过 packet.Sender 回包，而不用关心是服务器还是客户端。
/// </summary>
public interface INetConnection
{
    /// <summary>连接地址（IP:Port）。</summary>
    string Address { get; }

    /// <summary>是否仍然连接中。</summary>
    bool IsConnected { get; }

    /// <summary>按消息序列号发送一个包（内部组包为 4 字节协议号 + 4 字节长度 + 包体）。</summary>
    void Send(MsgId id, byte[] body);
}