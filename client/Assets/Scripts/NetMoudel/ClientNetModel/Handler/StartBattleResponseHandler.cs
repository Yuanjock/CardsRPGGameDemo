public class StartBattleResponseHandler : HandlerBase
{
    public StartBattleResponseHandler(MsgId id) : base(id)
    {
    }

    public override void MsgHandler(NetPacket packet)
    {
        Broadcast(packet);
    }
}