using System.Collections.Generic;
using Google.Protobuf;

/// <summary>
/// 开始战斗请求处理器：
///   1. 校验客户端上报的英雄 id 列表与座位列表（必须等长、座位不重复）；
///   2. 从 Hero.json 复制出玩家阵容和默认敌方阵容（501~505）；
///   3. 生成唯一的 BattleID 和 1~100 的 BattleSeed；
///   4. 立即回复 StartBattleResponse（双方英雄 + id + 种子）；
///   5. 把战斗放到后台线程执行，结束后把胜负写入该客户端的 ClientSocket。
/// </summary>
public sealed class StartBattleRequestHandler : HandlerBase
{
    public StartBattleRequestHandler() : base(MsgId.StartBattleRequest)
    {
    }

    public override void MsgHandler(NetPacket packet)
    {
        ClientSocket client = packet.Sender as ClientSocket;
        if (client == null)
        {
            Debuger.LogError("StartBattleRequest 不是来自 ClientSocket，忽略");
            return;
        }

        if (ConfigCenter.heroDatas == null || ConfigCenter.heroDatas.Count == 0)
        {
            Debuger.LogError("StartBattleRequest：Hero.json 还未加载");
            return;
        }

        StartBattleRequest request = packet.Deserialize<StartBattleRequest>();

        string error;
        List<HeroData> players = BattleService.BuildPlayerTeam(
            request.SelfHeroIDList, request.SeatID, out error);
        if (players == null)
        {
            Debuger.LogError("StartBattleRequest 玩家阵容非法: " + error);
            return;
        }

        List<HeroData> enemies = BattleService.BuildDefaultEnemyTeam(out error);
        if (enemies == null)
        {
            Debuger.LogError("StartBattleRequest 敌方阵容非法: " + error);
            return;
        }

        int battleId = BattleService.NextBattleId();
        int battleSeed = BattleService.NextBattleSeed();

        // 先回包，客户端拿到双方英雄后立刻开始渲染
        StartBattleRespones response = new StartBattleRespones
        {
            BattleID = battleId,
            BattleSeed = battleSeed
        };

        for (int i = 0; i < players.Count; i++)
            response.SelfHeroList.Add(BattleService.ToProto(players[i]));

        for (int i = 0; i < enemies.Count; i++)
            response.EnemyHeroList.Add(BattleService.ToProto(enemies[i]));

        packet.Sender.Send(MsgId.StartBattleResponse, response.ToByteArray());

        Debuger.Log("开始战斗: id=" + battleId +
                    ", seed=" + battleSeed +
                    ", players=" + players.Count +
                    ", enemies=" + enemies.Count +
                    ", 来自 " + client.Address);

        // 网络接收线程只负责回包，战斗放到后台线程，避免阻塞后续 BattleResultRequest
        client.BeginBattle(battleId, () => BattleService.RunBattle(players, enemies, battleId, battleSeed));
    }
}