/// <summary>
/// 测试协议 Hello 的处理器。
/// 继承 HandlerBase，实现 MsgHandler，收到消息后广播给事件中心，
/// 由订阅者从消息包里反序列化出 Hello 并处理。
/// </summary>
public sealed class HelloHandler : HandlerBase
{
    public HelloHandler() : base(MsgId.Hello)
    {
    }

    public override void MsgHandler(NetPacket packet)
    {
        Broadcast(packet);
    }
}