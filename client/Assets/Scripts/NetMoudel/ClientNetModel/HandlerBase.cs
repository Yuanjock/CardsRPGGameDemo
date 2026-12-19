/// <summary>
/// 消息处理器基类。
/// 每种业务消息写一个具体处理器继承它，实现 MsgHandler，
/// 并在消息处理中心注册。处理器负责把消息包广播到网络消息事件中心。
/// </summary>
public abstract class HandlerBase
{
    protected HandlerBase(MsgId id)
    {
        Id = id;
    }

    /// <summary>该处理器负责的消息序列号。</summary>
    public MsgId Id { get; }

    /// <summary>
    /// 处理一个完整消息包（运行在网络 IO 线程）。
    /// 具体处理器在这里做自己的逻辑，然后再决定是否广播给订阅者。
    /// </summary>
    public abstract void MsgHandler(NetPacket packet);

    /// <summary>把消息包广播给网络消息事件中心的订阅者。</summary>
    protected void Broadcast(NetPacket packet)
    {
        NetEventCenter.Instance.Trigger(packet.Id, packet);
    }
}