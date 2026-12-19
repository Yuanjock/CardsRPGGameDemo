/// <summary>
/// StartBattleResponse 处理器。
/// 服务器是发送方，正常不会收到这个协议；保留注册只是为了协议对齐/转发测试。
/// </summary>
public sealed class StartBattleResponseHandler : HandlerBase
{
    public StartBattleResponseHandler() : base(MsgId.StartBattleResponse)
    {
    }

    public override void MsgHandler(NetPacket packet)
    {
        Broadcast(packet);
    }
}