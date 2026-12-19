/// <summary>
/// LoginRequest 的处理器：收到登录请求后广播给事件中心，
/// 由订阅者校验 requsetcode 并回复 200 / 400。
/// </summary>
public sealed class LoginRequestHandler : HandlerBase
{
    public LoginRequestHandler() : base(MsgId.LoginRequest)
    {
    }

    public override void MsgHandler(NetPacket packet)
    {
        Broadcast(packet);
    }
}