using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

public class BattleRule
{
    public static VInt CalculateAddDef(int value, HeroLogic target)
    {
        VInt rate = value / new VInt(100);
        VInt realAddDef = target.def * rate;
        return realAddDef.RawInt;
    }
    public static VInt CalculateAddAtk(int value, HeroLogic target)
    {
        VInt rate = value / new VInt(100);
        VInt realAddAtk = target.atk * rate;
        return realAddAtk.RawInt;
    }

    public static VInt CalculateDamageByDamageType(SkillConfig skillConfig, HeroLogic attacker, HeroLogic target)
    {
        VInt realDamage = new VInt(0);
        VInt dmageRate = new VInt(0);//减伤比率 = 目标防御力 / （对方攻击力 + 目标防御力)
        VInt totalDamge = new VInt(0);
        VInt AtkRate = new VInt(0); //伤害倍率
        switch (skillConfig.damageType)
        {
            case DamageType.NormalAtk://普通攻击 真实伤害 = 攻击力 - （攻击力 * 减伤比率）
                dmageRate = target.Def / (attacker.Atk + target.Def);
                realDamage = attacker.Atk - (attacker.Atk * dmageRate);
                break;
            case DamageType.RealAtk:
                realDamage = attacker.Atk;
                break;
            case DamageType.AttackPrecentAtk:
                dmageRate = target.Def / (attacker.Atk + target.Def);
                AtkRate = skillConfig.damagePrecent / new VInt(100);
                totalDamge = attacker.Atk * AtkRate;
                realDamage = totalDamge - (totalDamge * dmageRate);
                break;
            case DamageType.HPPrecentAtk:
                dmageRate = target.Def / (attacker.Atk + target.Def);
                AtkRate = skillConfig.damagePrecent / new VInt(100);
                totalDamge = attacker.MaxHP * AtkRate;
                realDamage = totalDamge - (totalDamge * dmageRate);
                break;
        }

        return realDamage;
    }


    public static VInt CalculateDamageByBuffDamageType(BuffConfig buffConfig, HeroLogic attacker, HeroLogic target)
    {
        VInt realDamage = new VInt(0);
        VInt dmageRate = new VInt(0);//减伤比率 = 目标防御力 / （对方攻击力 + 目标防御力)
        VInt totalDamge = new VInt(0);
        VInt AtkRate = new VInt(0); //伤害倍率
        switch (buffConfig.buffDamageType)
        {
            case BuffDamageType.NormalAtk://普通攻击 真实伤害 = 攻击力 - （攻击力 * 减伤比率）
                dmageRate = target.Def / (attacker.Atk + target.Def);
                realDamage = attacker.Atk - (attacker.Atk * dmageRate);
                break;
            case BuffDamageType.RealAtk:
                realDamage = attacker.Atk;
                break;
            case BuffDamageType.AttackPrecentAtk:
                dmageRate = target.Def / (attacker.Atk + target.Def);
                AtkRate = buffConfig.damgePrecentage / new VInt(100);
                totalDamge = attacker.Atk * AtkRate;
                realDamage = totalDamge - (totalDamge * dmageRate);
                break;
            case BuffDamageType.HPPrecentAtk:
                dmageRate = target.Def / (attacker.Atk + target.Def);
                AtkRate = buffConfig.damgePrecentage / new VInt(100);
                totalDamge = attacker.MaxHP * AtkRate;
                realDamage = totalDamge - (totalDamge * dmageRate);
                break;
        }

        return realDamage;
    }


    public static List<HeroLogic> GetHeroListBySkillAttackType(SkillAttcakType type, List<HeroLogic> heroList, int seatID)
    {
        List<HeroLogic> targets = new List<HeroLogic>();
        switch (type)
        {
            case SkillAttcakType.Singleton:
                targets.Add(GetNormalAttackTarget(heroList, seatID));
                break;
            case SkillAttcakType.AllHero:
                targets = GetSurvivalList(heroList);
                break;
            case SkillAttcakType.BackRowHero:
                targets = GetBackRowList(heroList);
                targets = GetSurvivalList(targets);
                if (targets.Count == 0) //如果后排全部死亡就获取前排
                {
                    targets = GetFrontRowList(heroList);
                    targets = GetSurvivalList(targets);
                }
                break;
            case SkillAttcakType.FrontRowHero:
                targets = GetFrontRowList(heroList);
                targets = GetSurvivalList(targets);
                if (targets.Count == 0) //如果前排的都死亡就获取后排的
                {
                    targets = GetBackRowList(heroList);
                    targets = GetSurvivalList(targets);
                }
                break;
            case SkillAttcakType.SamColumHero:
                int[] seatArr = GetAttackSeatArr(seatID);
                //先获取对应座位前面的两个
                targets.Add(heroList[seatArr[0]]);
                targets.Add(heroList[seatArr[1]]);
                targets = GetSurvivalList(targets);
                //如果前面对应的两个已经死亡就获取旁边对应那一列
                if (targets.Count == 0)
                {
                    targets.Add(heroList[seatArr[2]]);
                    targets.Add(heroList[seatArr[3]]);
                    targets = GetSurvivalList(targets);
                    //如果还是全部死亡就把中间的获取
                    if (targets.Count == 0)
                        targets.Add(heroList[seatArr[4]]);
                }
                break;
        }
        return targets;
    }

    private static List<HeroLogic> GetSurvivalList(List<HeroLogic> list)
    {
        List<HeroLogic> targets = new List<HeroLogic>();
        foreach (var item in list)
        {
            if (item.logicObjectState == LogicObjectState.Survival)
                targets.Add(item);
        }
        return targets;
    }

    private static List<HeroLogic> GetBackRowList(List<HeroLogic> list)
    {
        List<HeroLogic> targets = new List<HeroLogic>();
        targets.Add(list[list.Count - 1]);
        targets.Add(list[list.Count - 2]);
        return targets;
    }

    private static List<HeroLogic> GetFrontRowList(List<HeroLogic> list)
    {
        List<HeroLogic> targets = new List<HeroLogic>();
        targets.Add(list[0]);
        targets.Add(list[1]);
        targets.Add(list[2]);
        return targets;
    }


    /// <summary>
    /// 获取普通攻击对象
    /// </summary>
    /// <param name="herolist"></param>
    /// <param name="seatID"></param>
    /// <returns></returns>
    public static HeroLogic GetNormalAttackTarget(List<HeroLogic> herolist, int seatID)
    {
        //如果最前排的还活着就先攻击最前排
        if (herolist[0].logicObjectState == LogicObjectState.Survival)
            return herolist[0];
        //选择其他的攻击对象
        int[] atkOtherArr = GetAttackSeatArr(seatID);
        //遍历一下对象座位数组 找到座位中存活的对象
        for (int i = 0; i < atkOtherArr.Length; i++)
        {
            int index = atkOtherArr[i];
            if (herolist[index].logicObjectState == LogicObjectState.Survival)
                return herolist[index];
        }
        return null;
    }

    private static int[] GetAttackSeatArr(int seatID)
    {
        if (seatID == 0)
            return new int[] { 0, 1, 2, 3, 4 };
        else if (seatID == 1 || seatID == 4)
            return new int[] { 1, 2, 4, 3, 0 };
        else if (seatID == 2 || seatID == 3)
            return new int[] { 2, 1, 3, 4, 0 };
        return null;
    }
}
