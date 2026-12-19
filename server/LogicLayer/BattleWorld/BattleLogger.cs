#if !CLIENT_LOGIC
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

/// <summary>
/// 服务器战斗日志：
/// 每个回合结束、战斗结束时输出双方所有英雄的血量、存活、是否被控制以及身上的 buff，
/// 方便和客户端日志逐行对比。只在服务器端编译。
/// </summary>
public static class BattleLogger
{
    /// <summary>总开关（批量压测时可关闭，避免日志影响计时）。</summary>
    public static bool Enabled = true;

    /// <summary>--trace 打开后输出技能/buff 的详细时间线（frame 为逻辑帧号）。</summary>
    public static bool TraceEnabled;

    public static void TraceSkill(string message)
    {
        if (!TraceEnabled) return;
        Console.WriteLine("[SKILL] frame=" + LogicFrameAsyncConfig.logicFrameID + " " + message);
    }

    public static void TraceBuff(string message)
    {
        if (!TraceEnabled) return;
        Console.WriteLine("[BUFF] frame=" + LogicFrameAsyncConfig.logicFrameID + " " + message);
    }

    /// <summary>回合结束日志（在 RoundLogicCtrl.RoundEnd 里调用）。</summary>
    public static void LogRoundEnd(int roundID, HeroLogicCtrl heroLogicCtrl)
    {
        if (!Enabled) return;

        PrintHeader("回合 " + roundID + " 结束");
        LogHeroes(
            heroLogicCtrl != null ? heroLogicCtrl.selfHeroLogicList : null,
            heroLogicCtrl != null ? heroLogicCtrl.enemyHeroLogicList : null);
    }

    /// <summary>战斗结束日志（在 BattleWorld.BattleEnd 里调用）。</summary>
    public static void LogBattleEnd(BattleWorld world)
    {
        if (!Enabled) return;

        PrintHeader("战斗结束");
        LogHeroes(
            world != null && world.heroLogicCtrl != null ? world.heroLogicCtrl.selfHeroLogicList : null,
            world != null && world.heroLogicCtrl != null ? world.heroLogicCtrl.enemyHeroLogicList : null);
    }

    /// <summary>随时输出一次当前状态快照（例如超时/中断）。</summary>
    public static void LogSnapshot(BattleWorld world, string title)
    {
        if (!Enabled) return;

        PrintHeader(title);
        LogHeroes(
            world != null && world.heroLogicCtrl != null ? world.heroLogicCtrl.selfHeroLogicList : null,
            world != null && world.heroLogicCtrl != null ? world.heroLogicCtrl.enemyHeroLogicList : null);
    }

    private static void PrintHeader(string title)
    {
        Console.WriteLine();
        Console.WriteLine("================ " + title + " ================");
    }

    private static void LogHeroes(List<HeroLogic> selfHeroes, List<HeroLogic> enemyHeroes)
    {
        LogTeam("Self", selfHeroes);
        LogTeam("Enemy", enemyHeroes);
    }

    private static void LogTeam(string teamName, List<HeroLogic> heroes)
    {
        if (heroes == null)
            return;

        Console.WriteLine("[" + teamName + "]");
        for (int i = 0; i < heroes.Count; i++)
        {
            HeroLogic hero = heroes[i];
            if (hero == null)
                continue;

            float hp = hero.HP.RawFloat;
            float maxHp = hero.MaxHP.RawFloat;
            float rate = maxHp > 0.001f ? hp / maxHp * 100f : 0f;

            Console.WriteLine(string.Format(
                CultureInfo.InvariantCulture,
                "  heroID={0} seat={1} HP={2:0.##}/{3:0.##} ({4:0.##}%) alive={5} controlled={6} buffs={7}",
                hero.ID,
                hero.HeroData != null ? hero.HeroData.seatID : -1,
                hp,
                maxHp,
                rate,
                hero.logicObjectState != LogicObjectState.Death,
                hero.IsBeControl(),
                FormatBuffs(hero)));
        }
    }

    private static string FormatBuffs(HeroLogic hero)
    {
        if (hero.buffLogics == null || hero.buffLogics.Count == 0)
            return "-";

        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < hero.buffLogics.Count; i++)
        {
            if (i > 0)
                sb.Append(',');

            sb.Append(hero.buffLogics[i].BUFFID);
        }

        return sb.ToString();
    }
}
#endif