using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
#if CLIENT_LOGIC
using UnityEngine;
#endif

public enum AnimaState
{
    StopAnima,
    RePlayAnima
}


public class HeroLogic : LogicObject
{
    protected VInt hp;
    protected VInt maxhp;
    public VInt atk;
    public VInt def;
    protected VInt agl; //敏捷值
    protected VInt rage; //怒气值

    protected VInt AddDef;//临时增加def
    protected VInt AddAtk; //临时增加的Atk
    public VInt HP { get { return hp; } }
    public VInt MaxHP { get; protected set; }
    public VInt Atk { get { return atk + AddAtk; } }
    public VInt Def { get { return def + AddDef; } }
    public VInt Agl { get { return agl; } }
    public VInt Rage { get { return rage; } }
    public VInt MaxRage { get; protected set; }
    public int ID => HeroData.id;


    public HeroData HeroData { get; private set; }
    public HeroTeamType HeroTeamType { get; private set; }
#if CLIENT_LOGIC
    public HeroRender mHeroRender { get; private set; }
#endif

    public List<BuffLogic> buffLogics = new List<BuffLogic>();
    public HeroLogic(HeroData heroData, HeroTeamType heroTeamType)
    {
        hp = heroData.hp;
        maxhp = heroData.hp;
        MaxHP = heroData.hp;
        atk = heroData.atk;
        agl = heroData.agl;
        def = heroData.def;
        rage = 0;
        MaxRage = heroData.maxRage;
        HeroData = heroData;
        HeroTeamType = heroTeamType;
    }

    public override void OnCreate()
    {
        base.OnCreate();
#if CLIENT_LOGIC
        //Debug.Log("Hero name: "+renderObject.gameObject.name);
        mHeroRender = (HeroRender)renderObject;
#endif
        UpdateAnger(0);
    }

    public override void OnLogicFrameUpdate()
    {
        base.OnLogicFrameUpdate();
    }

    public override void BeginRound(int round)
    {
        base.BeginRound(round);
        for (int i = buffLogics.Count - 1; i >= 0; i--)
        {
            buffLogics[i].BeginRound(round);
        }
    }

    public override void EndRound()
    {
        base.EndRound();
        for (int i = buffLogics.Count - 1; i >= 0; i--)
        {
            buffLogics[i].EndRound();
        }
    }

    /// <summary>
    /// 英雄行动开始
    /// </summary>
    public override void BeginAction()
    {
        base.BeginAction();
        //判断英雄是否已经阵亡 如果死亡就停止行动 如果英雄被控制也跳过回合
        if (this.logicObjectState == LogicObjectState.Death || IsBeControl())
        {
            EndAction();
            return;
        }


        //判断是否该释放技能
        bool isNormal = Rage >= MaxRage;
        if (isNormal)
        {
            rage = 0;
            TryClearAnger();
        }
        else
        {
            UpdateAnger(HeroData.atkRange);
        }
        int skillID = isNormal ? HeroData.skillidArr[1] : HeroData.skillidArr[0];

        SkillManager.Instance.ReleaseSkill(skillID, this, isNormal);
    }

    public override void EndAction()
    {
        base.EndAction();
        //先清空再回调：回调里可能已经给同一个英雄重新订阅了下一轮的回调，
        //如果回调后再置空会把新订阅清掉，导致回合推进卡死。
        System.Action callback = OnActionEndCallBack;
        OnActionEndCallBack = null;
        callback?.Invoke();
    }

    public void UpdateAnger(VInt anger)
    {
        rage += anger;
        if (rage >= MaxRage) //如果怒气值大于最大怒气值就等于最大值
        {
            rage = MaxRage;
        }
#if RENDER_LOGIC
        float rate = rage.RawFloat / MaxRage.RawFloat;
        mHeroRender.UpdateAnger_HUD(rate);
#endif
    }

    public void TryClearAnger()
    {
        if (rage >= MaxRage)
            rage = 0;
#if RENDER_LOGIC
        float rate = rage.RawFloat / MaxRage.RawFloat;
        mHeroRender.UpdateAnger_HUD(rate);
#endif
    }

    public void OnDamage(VInt damage, BuffConfig buffConfig = null)
    {
        if (damage == 0)
        {
#if RENDER_LOGIC
            float RateValue = hp.RawFloat / maxhp.RawFloat;
            mHeroRender.Update_HUD(damage.RawInt, RateValue, buffConfig);
#endif
            return;
        }
        hp -= damage;
        if (hp <= 0)
        {
            hp = 0;
            HeroDeath();
        }
        else
        {
            if (damage > 0)
                PlayeAnima("OnHit");
        }
        Debuger.Log("Hero ID: " + ID + "受到" + damage + "伤害 " + " 剩余" + hp + "血量");

#if RENDER_LOGIC
        float hpRateValue = hp.RawFloat / maxhp.RawFloat;
        mHeroRender.Update_HUD(damage.RawInt, hpRateValue, buffConfig);
#endif

    }

    public void PlayeAnima(string animaName)
    {
#if CLIENT_LOGIC
        mHeroRender.PlayAnim(animaName);
#endif
    }

    public void SetAnimState(AnimaState state)
    {
#if CLIENT_LOGIC
        mHeroRender.SetAnimaState(state);
#endif
    }

    public void HeroDeath()
    {
        logicObjectState = LogicObjectState.Death;
#if RENDER_LOGIC
        mHeroRender.HeroDeath();
        mHeroRender.SetAnimaState(AnimaState.RePlayAnima);
#endif
        ClearBuff();
    }
    /// <summary>
    /// buff 造成伤害
    /// </summary>
    /// <param name="damage"></param>
    /// <param name="buffConfig"></param>
    public void OnBuffDamage(VInt damage, BuffConfig buffConfig)
    {
        Debuger.Log("buff 造成伤害 buffID:" + buffConfig.BuffID);
        OnDamage(damage, buffConfig);
    }

    public void AddBuff(BuffLogic buff)
    {
        if (buff == null || buff.BuffConfig == null)
            return;
        //多段/延迟伤害每触发一段都会调用 AddBuff，同一实例只保留一份
        if (buffLogics.Contains(buff))
            return;

        if (buff.BuffConfig.maxStackingNum >= 1)
        {
            int count = GetBuffCountByID(buff.BuffConfig.BuffID);
            if (count > buff.BuffConfig.maxStackingNum)
            {
                Debuger.LogError("BuffID:" + buff.BuffConfig.BuffID + " name:" + buff.BuffConfig.BuffName + "达到上限");
                return;
            }
            //处理增减益buff
            if (buff.BuffConfig.buffState == BuffState.DefAdd)
            {

                AddDef += BattleRule.CalculateAddDef(buff.BuffConfig.damgePrecentage, this);
                //Debuger.LogError("heroID:"+ID+" add def "+ AddDef);
            }
            else if (buff.BuffConfig.buffState == BuffState.AtkAdd)
            {
                AddAtk += BattleRule.CalculateAddAtk(buff.BuffConfig.damgePrecentage, this);
                //Debuger.LogError("heroID:"+ID+" add atk "+ AddAtk);
            }
            buffLogics.Add(buff);
        }
        else
            buffLogics.Add(buff);
        //添加bufficon
#if RENDER_LOGIC
        if (buff.BuffConfig.BuffIcon != null)
        {
            mHeroRender.AddBuffIcon(buff.BuffConfig);
        }
#endif
    }

    public void RemoverBuff(BuffLogic buff)
    {
        if (buffLogics.Contains(buff))
        {
            if (buff.BuffConfig.buffState == BuffState.DefAdd)
            {
                AddDef -= BattleRule.CalculateAddDef(buff.BuffConfig.damgePrecentage, this);
                // Debuger.LogError("heroID:"+ID+" remove def "+ AddDef);
            }
            else if (buff.BuffConfig.buffState == BuffState.AtkAdd)
            {
                AddAtk -= BattleRule.CalculateAddAtk(buff.BuffConfig.damgePrecentage, this);
                //Debuger.LogError("heroID:"+ID+" remove atk "+ AddAtk);
            }
#if RENDER_LOGIC
            if (buff.BuffConfig.BuffIcon != null)
            {
                mHeroRender.RemoverBuffIcon(buff.BuffConfig);
            }
#endif
            buffLogics.Remove(buff);
        }
    }
    /// <summary>
    /// 判断是否被控制
    /// </summary>
    /// <returns></returns>
    public bool IsBeControl()
    {
        foreach (var buff in buffLogics)
        {
            if (buff.BuffConfig.buffType == BuffType.Control)
                return true;
        }
        return false;
    }

    public void ClearBuff()
    {
        for (int i = buffLogics.Count - 1; i >= 0; i--)
        {
            buffLogics[i].logicObjectState = LogicObjectState.Death;
        }
    }

    public int GetBuffCountByID(int buffID)
    {
        int count = 0;
        for (int i = buffLogics.Count - 1; i >= 0; i--)
        {
            if (buffLogics[i].BUFFID == buffID)
                count++;
        }
        return count;
    }

    public void RefreshBuffDurationRound(int buffID)
    {
        for (int i = buffLogics.Count - 1; i >= 0; i--)
        {
            if (buffLogics[i].BUFFID == buffID)
                buffLogics[i].RefreshBuffDurationRound();
        }
    }
    public override void OnDestroy()
    {
        OnActionEndCallBack = null;
        base.OnDestroy();
    }
}
