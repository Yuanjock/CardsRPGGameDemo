


using UnityEngine.Assertions.Must;

public class HelloHandler : HandlerBase
{
    public HelloHandler(MsgId id) : base(id)
    {
        
    }

    public override void MsgHandler(NetPacket packet)
    {
        Broadcast(packet);
    }
}