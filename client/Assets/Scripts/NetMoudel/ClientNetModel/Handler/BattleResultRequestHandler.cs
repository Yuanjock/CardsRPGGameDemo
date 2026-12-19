public class BattleResultRequestHandler : HandlerBase
{
    public BattleResultRequestHandler(MsgId id) : base(id)
    {
    }

    public override void MsgHandler(NetPacket packet)
    {
        Broadcast(packet);
    }
}