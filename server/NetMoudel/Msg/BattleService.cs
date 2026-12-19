using System;
using System.Collections.Generic;
using System.Threading;

/// <summary>
/// 战斗服务：负责把客户端上报的「英雄 id + 座位」变成服务器战斗数据，
/// 创建 BattleWorld 并按固定逻辑帧推进到结束，最后给出胜负。
///
/// 注意：
///   - WorldManager / LogicRandom 都是全局单例，同一时间只能跑一场战斗，
///     所以 RunBattle 内部用静态锁把所有战斗串行化；
///   - 配置里的 HeroData 是共享对象，这里必须复制一份再改 seatID，
///     否则多个玩家的座位会互相覆盖。
/// </summary>
public static class BattleService
{
    public const int MaxSeatCount = 5;
    public const int MaxBattleFrames = 200000;

    /// <summary>默认敌方阵容起始 id（501~505）。</summary>
    public const int DefaultEnemyStartId = 501;

    private static readonly object battleLock = new object();
    private static readonly object seedLock = new object();
    private static readonly Random seedRandom = new Random();
    private static int nextBattleId;

    /// <summary>生成一个进程内唯一的战斗 id。</summary>
    public static int NextBattleId()
    {
        return Interlocked.Increment(ref nextBattleId);
    }

    /// <summary>生成 1~100 的战斗随机种子。</summary>
    public static int NextBattleSeed()
    {
        lock (seedLock)
        {
            return seedRandom.Next(1, 101);
        }
    }

    /// <summary>从配置复制一份英雄数据，避免修改 ConfigCenter 里的共享对象。</summary>
    public static HeroData CreateHero(HeroData config, int seatID)
    {
        if (config == null)
            return null;

        return new HeroData
        {
            id = config.id,
            seatID = seatID,
            name = config.name,
            type = config.type,
            skillidArr = config.skillidArr == null ? new int[0] : (int[])config.skillidArr.Clone(),
            hp = config.hp,
            atk = config.atk,
            def = config.def,
            agl = config.agl,
            atkRange = config.atkRange,
            takeDamageRange = config.takeDamageRange,
            maxRage = config.maxRage
        };
    }

    /// <summary>
    /// 根据客户端上报的英雄 id 列表和座位列表构建玩家阵容。
    /// 两个列表必须等长；失败时返回 null，并通过 error 输出原因。
    /// </summary>
    public static List<HeroData> BuildPlayerTeam(IList<int> heroIds, IList<int> seats, out string error)
    {
        error = null;

        if (heroIds == null || seats == null)
        {
            error = "英雄列表或座位列表为空";
            return null;
        }

        if (heroIds.Count != seats.Count)
        {
            error = "英雄列表和座位列表长度不一致: " + heroIds.Count + " != " + seats.Count;
            return null;
        }

        if (heroIds.Count == 0 || heroIds.Count > MaxSeatCount)
        {
            error = "英雄数量必须在 1~" + MaxSeatCount + " 之间，当前: " + heroIds.Count;
            return null;
        }

        List<HeroData> list = new List<HeroData>(heroIds.Count);
        HashSet<int> usedSeats = new HashSet<int>();

        for (int i = 0; i < heroIds.Count; i++)
        {
            int seat = seats[i];
            if (seat < 0 || seat >= MaxSeatCount)
            {
                error = "座位号越界: " + seat;
                return null;
            }

            if (!usedSeats.Add(seat))
            {
                error = "座位号重复: " + seat;
                return null;
            }

            HeroData config = ConfigCenter.GetHeroData(heroIds[i]);
            if (config == null)
            {
                error = "找不到英雄配置: " + heroIds[i];
                return null;
            }

            list.Add(CreateHero(config, seat));
        }

        return list;
    }

    /// <summary>构建默认敌方阵容（501~505，座位 0~4）。</summary>
    public static List<HeroData> BuildDefaultEnemyTeam(out string error)
    {
        error = null;
        List<HeroData> list = new List<HeroData>(MaxSeatCount);

        for (int i = 0; i < MaxSeatCount; i++)
        {
            int id = DefaultEnemyStartId + i;
            HeroData config = ConfigCenter.GetHeroData(id);
            if (config == null)
            {
                error = "找不到敌方英雄配置: " + id;
                return null;
            }

            list.Add(CreateHero(config, i));
        }

        return list;
    }

    /// <summary>
    /// 同步跑完一场战斗，返回玩家（Self 方）是否胜利。
    /// 会阻塞调用线程，网络层应放到后台线程执行。
    /// </summary>
    public static bool RunBattle(List<HeroData> players, List<HeroData> enemies, int battleId, int battleSeed)
    {
        lock (battleLock)
        {
            WorldManager.BattleID = battleId;
            WorldManager.BattleSeed = battleSeed;
            WorldManager.CreateWorld(players, enemies);

            BattleWorld world = WorldManager.BattleWorld;
            if (world == null)
            {
                Debuger.LogError("战斗 " + battleId + " 创建 BattleWorld 失败");
                return false;
            }

            try
            {
                int frames = 0;
                while (!world.IsBattleEnd && frames < MaxBattleFrames)
                {
                    WorldManager.OnUpdata();
                    frames++;
                }

                if (!world.IsBattleEnd)
                {
                    Debuger.LogError("战斗 " + battleId + " 达到最大帧数仍未结束: " + frames);
                    return false;
                }

                bool selfAllDead = world.heroLogicCtrl.IsAllHeroDeath(HeroTeamType.Self);
                bool enemyAllDead = world.heroLogicCtrl.IsAllHeroDeath(HeroTeamType.Enemy);
                bool isWin = enemyAllDead && !selfAllDead;

                Debuger.Log("战斗结束: id=" + battleId +
                            ", seed=" + battleSeed +
                            ", frames=" + frames +
                            ", selfAllDead=" + selfAllDead +
                            ", enemyAllDead=" + enemyAllDead +
                            ", isWin=" + isWin);

                return isWin;
            }
            catch (Exception e)
            {
                Debuger.LogError("战斗 " + battleId + " 执行异常: " + e);
                return false;
            }
            finally
            {
                WorldManager.DestoryWorld();
            }
        }
    }

    /// <summary>HeroData → HeroDataPB（StartBattleResponse 回包用）。</summary>
    public static HeroDataPB ToProto(HeroData data)
    {
        HeroDataPB pb = new HeroDataPB
        {
            Id = data.id,
            SeatID = data.seatID,
            Name = data.name ?? string.Empty,
            Type = data.type,
            Hp = data.hp,
            Atk = data.atk,
            Def = data.def,
            Agl = data.agl,
            AtkRannge = data.atkRange,
            TakeDamageRange = data.takeDamageRange,
            MaxRage = data.maxRage
        };

        if (data.skillidArr != null)
            pb.SkillIDArr.AddRange(data.skillidArr);

        return pb;
    }
}