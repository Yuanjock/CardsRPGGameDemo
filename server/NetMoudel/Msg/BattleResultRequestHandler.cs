using Google.Protobuf;

/// <summary>
/// 战斗结果请求处理器：
///   - 客户端携带 BattleID 查询结果；
///   - 从 ClientSocket 里取服务器跑完战斗后保存的胜负；
///   - 如果战斗还没跑完，最多等待 10 秒，然后回复 BattleResultResponse。
/// </summary>
public sealed class BattleResultRequestHandler : HandlerBase
{
    private const int WaitResultTimeoutMs = 10000;

    public BattleResultRequestHandler() : base(MsgId.BattleResultRequest)
    {
    }

    public override void MsgHandler(NetPacket packet)
    {
        BattleResultRequest request = packet.Deserialize<BattleResultRequest>();

        ClientSocket client = packet.Sender as ClientSocket;
        if (client == null)
        {
            Debuger.LogError("BattleResultRequest 不是来自 ClientSocket，忽略");
            return;
        }

        bool isWin;
        if (!client.TryGetBattleResult(request.BattleID, WaitResultTimeoutMs, out isWin))
        {
            Debuger.LogError("BattleResultRequest 战斗 id 不匹配或结果未就绪: id=" +
                             request.BattleID + ", client=" + client.Address);
        }

        BattleResultResponse response = new BattleResultResponse
        {
            BattleID = request.BattleID,
            IsWin = isWin
        };

        packet.Sender.Send(MsgId.BattleResultResponse, response.ToByteArray());

        Debuger.Log("战斗结果查询: id=" + request.BattleID +
                    ", isWin=" + isWin +
                    ", 来自 " + client.Address);
    }
}