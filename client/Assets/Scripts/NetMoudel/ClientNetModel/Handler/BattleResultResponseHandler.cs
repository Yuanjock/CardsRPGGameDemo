public class BattleResultResponseHandler : HandlerBase
{
    public BattleResultResponseHandler(MsgId id) : base(id)
    {
    }

    public override void MsgHandler(NetPacket packet)
    {
        Broadcast(packet);
    }
}