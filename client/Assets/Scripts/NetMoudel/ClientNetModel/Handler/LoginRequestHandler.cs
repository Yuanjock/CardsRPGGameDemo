
public class LoginRequestHandler : HandlerBase
{
    public LoginRequestHandler(MsgId id) : base(id)
    {
        
    }

    public override void MsgHandler(NetPacket packet)
    {
       Broadcast(packet);
    }
}