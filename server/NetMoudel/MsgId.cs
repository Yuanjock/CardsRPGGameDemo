/// <summary>
/// 消息序列号（协议号）。
/// 0 保留给心跳，业务消息从 1001 开始按模块分段。
/// </summary>
public enum MsgId
{
    /// <summary>保留：心跳包，不进入业务分发。</summary>
    None = 0,

    /// <summary>测试协议 Hello（Hello.proto 里的 Hello 消息）。</summary>
    Hello = 1001,

    /// <summary>登录请求（LoginRequest.proto 里的 LoginRequest 消息，回包也用同一个消息类型）。</summary>
    LoginRequest = 1002,

    StartBattleRequest = 1003, //开始战斗请求
    StartBattleResponse = 1004, //开始战斗回复
    BattleResultRequest = 1005, //战斗结果请求
    BattleResultResponse = 1006, //战斗结果回复
}