using System;

/// <summary>
/// 二进制协议编解码：
/// 包结构 = 4 字节协议号 + 4 字节包体长度 + 包体，整数统一小端（Little-Endian）。
/// 该格式与后续 protobuf 无关，protobuf 只负责“包体”的序列化/反序列化。
/// </summary>
public static class PacketCodec
{
    /// <summary>包头长度：4 字节协议号 + 4 字节包体长度。</summary>
    public const int HeaderSize = 8;

    /// <summary>心跳协议号（业务协议不要占用 0）。</summary>
    public const int HeartbeatProtocolId = 0;

    /// <summary>单个包体的上限（防止恶意长度导致内存爆炸）。</summary>
    public const int MaxBodySize = 8 * 1024 * 1024;

    /// <summary>把一个协议号 + protobuf 包体组装成完整的数据包。</summary>
    public static byte[] Build(int protocolId, byte[] body)
    {
        int bodyLength = body != null ? body.Length : 0;
        if (bodyLength > MaxBodySize)
            throw new ArgumentOutOfRangeException(nameof(body), "包体长度超过上限: " + bodyLength);

        byte[] packet = new byte[HeaderSize + bodyLength];
        WriteInt32LittleEndian(packet, 0, protocolId);
        WriteInt32LittleEndian(packet, 4, bodyLength);
        if (bodyLength > 0)
            Buffer.BlockCopy(body, 0, packet, HeaderSize, bodyLength);

        return packet;
    }

    public static void WriteInt32LittleEndian(byte[] buffer, int offset, int value)
    {
        buffer[offset] = (byte)value;
        buffer[offset + 1] = (byte)(value >> 8);
        buffer[offset + 2] = (byte)(value >> 16);
        buffer[offset + 3] = (byte)(value >> 24);
    }

    public static int ReadInt32LittleEndian(byte[] buffer, int offset)
    {
        return buffer[offset]
             | (buffer[offset + 1] << 8)
             | (buffer[offset + 2] << 16)
             | (buffer[offset + 3] << 24);
    }
}