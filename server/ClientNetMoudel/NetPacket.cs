using System;
using Google.Protobuf;

/// <summary>
/// 网络消息包：消息序列号 + 原始包体 + 发送方连接。
/// 业务层通过 Deserialize&lt;T&gt;() 或 MsgCodec 把 Body 反序列化成具体消息。
/// </summary>
public sealed class NetPacket
{
    /// <summary>消息序列号。</summary>
    public MsgId Id { get; }

    /// <summary>protobuf 序列化后的包体（不含 8 字节包头）。</summary>
    public byte[] Body { get; }

    /// <summary>发送方连接（服务器端是 ClientSocket，客户端是 NetClient）。</summary>
    public INetConnection Sender { get; }

    public NetPacket(MsgId id, byte[] body, INetConnection sender = null)
    {
        Id = id;
        Body = body ?? Array.Empty<byte>();
        Sender = sender;
    }

    /// <summary>把包体反序列化成指定消息类型。</summary>
    public T Deserialize<T>() where T : class, IMessage<T>, new()
    {
        return MsgCodec.Instance.Deserialize<T>(Body);
    }

    public override string ToString()
    {
        return "NetPacket(" + Id + ", " + Body.Length + " bytes)";
    }
}