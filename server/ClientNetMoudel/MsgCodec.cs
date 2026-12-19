using System;
using System.Collections.Concurrent;
using Google.Protobuf;

/// <summary>
/// 消息编解码器（单例）：只负责 protobuf 的序列化和反序列化。
/// 泛型接口，业务层不需要自己写 Parser。
/// </summary>
public sealed class MsgCodec : Singleton<MsgCodec>
{
    /// <summary>消息类型 → Parser 的缓存，避免每次反序列化都 new 一个实例取 Descriptor。</summary>
    private readonly ConcurrentDictionary<Type, MessageParser> parsers =
        new ConcurrentDictionary<Type, MessageParser>();

    /// <summary>把消息序列化成字节数组（protobuf 包体）。</summary>
    public byte[] Serialize<T>(T message) where T : class, IMessage
    {
        if (message == null)
            return Array.Empty<byte>();

        return message.ToByteArray();
    }

    /// <summary>把字节数组反序列化成指定消息类型。</summary>
    public T Deserialize<T>(byte[] body) where T : class, IMessage<T>, new()
    {
        MessageParser parser = parsers.GetOrAdd(
            typeof(T), _ => new T().Descriptor.Parser);

        return (T)parser.ParseFrom(body ?? Array.Empty<byte>());
    }

    /// <summary>清空 Parser 缓存（一般不需要调用）。</summary>
    public void ClearCache()
    {
        parsers.Clear();
    }
}