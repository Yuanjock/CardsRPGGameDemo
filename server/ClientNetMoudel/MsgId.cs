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

    /// <summary>开始战斗请求（StartBattleRequest.proto：英雄 id 列表 + 座位列表）。</summary>
    StartBattleRequest = 1003,

    /// <summary>开始战斗回复（StartBattleReSponse.proto：双方英雄 + 战斗 id + 随机种子）。</summary>
    StartBattleResponse = 1004,

    /// <summary>战斗结果请求（BattleResultRequest.proto：携带战斗 id）。</summary>
    BattleResultRequest = 1005,

    /// <summary>战斗结果回复（BattleResultResponse.proto：战斗 id + 是否胜利）。</summary>
    BattleResultResponse = 1006,
}