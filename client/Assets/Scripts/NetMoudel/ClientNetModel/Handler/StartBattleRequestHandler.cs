
public class StartBattleRequestHandler : HandlerBase
{
    public StartBattleRequestHandler(MsgId id) : base(id)
    {
    }

    public override void MsgHandler(NetPacket packet)
    {
        Broadcast(packet);
    }
}