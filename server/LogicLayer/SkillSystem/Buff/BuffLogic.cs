using System;
using System.Collections;
using System.Collections.Generic;
#if CLIENT_LOGIC
using UnityEngine;
#endif

public class BuffLogic : LogicObject
{
    public int BUFFID { get; private set; }
    public BuffConfig BuffConfig { get; private set; }
    public LogicObject mOwner;
    public LogicObject mAttackTarget;
    public HeroLogic mHeroLogic;
    public HeroLogic mHeroLogicAtker;

    //buff 真正持续时间
    private int buffRealTime;
    //buff延迟时间
    private int buffDaleyTime;

    private int mCurAliveRoundCount; //buff存活回合数
    public BuffLogic(int buffID, LogicObject owner, LogicObject attacker)
    {
        this.BUFFID = buffID;
        mOwner = owner;
        mAttackTarget = attacker;
        mHeroLogic = owner as HeroLogic;
        mHeroLogicAtker = attacker as HeroLogic;
    }

    public override void OnCreate()
    {
        base.OnCreate();
        logicObjectState = LogicObjectState.Survival;
        //加载BuffConfig
        BuffConfig = SkillConfigContent.GetBuffConfig(BUFFID);
        if (BuffConfig == null)
        {
            Debuger.LogError("BuffLogic.OnCreate: 找不到 buff 配置，buffID=" + BUFFID);
            logicObjectState = LogicObjectState.Death;
            return;
        }
#if !CLIENT_LOGIC
        BattleLogger.TraceBuff("create id=" + BUFFID +
            " triggleType=" + BuffConfig.buffTriggleType +
            " damageType=" + BuffConfig.buffDamageType +
            " target=" + (mAttackTarget is HeroLogic ? ((HeroLogic)mAttackTarget).ID : -1) +
            " durationMS=" + BuffConfig.buffDurationTimeMS +
            " intervalMS=" + BuffConfig.buffTriggleIntervalMS +
            " durationRound=" + BuffConfig.buffDurationRound +
            " probability=" + BuffConfig.buffTriggleProbability);
#endif
        if(BuffConfig.buffTriggleType == BuffTriggleType.Damage_RoundStart||BuffConfig.buffTriggleType == BuffTriggleType.Damage_RoundEnd)
            AddBuffAndEffect();
    }

    public override void OnLogicFrameUpdate()
    {
        base.OnLogicFrameUpdate();
        if (BuffConfig == null)
            return;
        if (logicObjectState == LogicObjectState.Survival)
        {
            switch (BuffConfig.buffTriggleType)
            {
                case BuffTriggleType.OneDamage_RealTime:
                    //如果不是延迟型 一次性伤害
                    if (BuffConfig.buffDurationTimeMS == 0 && BuffConfig.buffTriggleIntervalMS == 0)
                    {
                        BuffTriggle();
                        AddBuffAndEffect();
                        if (BuffConfig.buffDurationRound == 0) //如果buff持续回合为零就设置为死亡 
                            logicObjectState = LogicObjectState.Death;
                        else //如果是多回合伤害就设置为存活等待 等着下次触发
                            logicObjectState = LogicObjectState.SurvivalWiteing;
                    }
                    else
                    {
                        buffDaleyTime += LogicFrameAsyncConfig.logicFrameIntervalms;
                        //如果延迟时间到达buff触发间隔时间，就出发buff
                        if (buffDaleyTime >= BuffConfig.buffTriggleIntervalMS)
                        {
                            BuffTriggle();
                            AddBuffAndEffect();
                            buffDaleyTime -= BuffConfig.buffTriggleIntervalMS;
                        }
                        //如果buff真正存在时间超过buff就把buff清除
                        buffRealTime += LogicFrameAsyncConfig.logicFrameIntervalms;
                        if (buffRealTime >= BuffConfig.buffDurationTimeMS)
                        {
                            logicObjectState = LogicObjectState.Death;
                            break;
                        }
                    }
                    break;
                case BuffTriggleType.MultisegmentDamage_RealTime:
                    buffDaleyTime += LogicFrameAsyncConfig.logicFrameIntervalms;
                    //如果延迟时间到达buff触发间隔时间，就出发buff
                    if (buffDaleyTime >= BuffConfig.buffTriggleIntervalMS)
                    {
                        BuffTriggle();
                        AddBuffAndEffect();
                        buffDaleyTime -= BuffConfig.buffTriggleIntervalMS;
                    }
                    //如果buff真正存在时间超过buff就把buff清除
                    buffRealTime += LogicFrameAsyncConfig.logicFrameIntervalms;
                    if (buffRealTime >= BuffConfig.buffDurationTimeMS)
                    {
                        logicObjectState = LogicObjectState.Death;
                        break;
                    }
                    break;
                case BuffTriggleType.Damage_RoundStart:
                    //  AddBuffAndEffect();
                    break;
                case BuffTriggleType.Damage_RoundEnd:
                    // AddBuffAndEffect();
                    break;
            }
        }
    }

    public override void BeginRound(int round)
    {
        base.BeginRound(round);
       
    }

    public override void EndRound()
    {
        base.EndRound();
        if(logicObjectState == LogicObjectState.Survival)
        {
            if(BuffConfig.buffTriggleType == BuffTriggleType.Damage_RoundEnd)
            {
#if !CLIENT_LOGIC
                BattleLogger.TraceBuff("roundEnd id=" + BUFFID + " aliveRound=" + mCurAliveRoundCount + " durationRound=" + BuffConfig.buffDurationRound);
#endif
                BuffTriggle();
            }
        }

        mCurAliveRoundCount++;
        if(logicObjectState == LogicObjectState.Survival|| logicObjectState == LogicObjectState.SurvivalWiteing)
        {
            if(BuffConfig.buffDurationRound>0&&mCurAliveRoundCount >= BuffConfig.buffDurationRound)
            {
                mHeroLogicAtker.SetAnimState( AnimaState.RePlayAnima );
                logicObjectState = LogicObjectState.Death;
            }
        }
    }

    /// <summary>
    /// 触发buff
    /// </summary>
    public void BuffTriggle()
    {
        HeroLogic target = (HeroLogic)mAttackTarget;
        //如果buff伤害类型不是无类型就造成伤害
        if (BuffConfig.buffDamageType != BuffDamageType.None)
        {
            VInt damage = BattleRule.CalculateDamageByBuffDamageType(BuffConfig, (HeroLogic)mOwner, target);
#if !CLIENT_LOGIC
            BattleLogger.TraceBuff("triggle id=" + BUFFID +
                " triggleType=" + BuffConfig.buffTriggleType +
                " damageType=" + BuffConfig.buffDamageType +
                " target=" + target.ID +
                " damage=" + damage.RawInt +
                " hpBefore=" + target.HP.RawInt);
#endif
            target.OnBuffDamage(damage, BuffConfig);
        }
        else
        {
#if !CLIENT_LOGIC
            BattleLogger.TraceBuff("triggle id=" + BUFFID +
                " triggleType=" + BuffConfig.buffTriggleType +
                " damageType=None target=" + target.ID +
                " hpBefore=" + target.HP.RawInt);
#endif
            target.OnBuffDamage(0, BuffConfig);
        }
    }
    /// <summary>
    /// 添加buff和特效
    /// </summary>
    public void AddBuffAndEffect()
    {
        bool isTriggle = BuffConfig.buffTriggleProbability == 100; //触发概率为100的直接触发
        if (BuffConfig.buffTriggleProbability > 0 && BuffConfig.buffTriggleProbability < 100)
        {
            int random = LogicRandom.Instance.Random(0, 100);
            if (random <= BuffConfig.buffTriggleProbability)
                isTriggle = true;
        }
        if (isTriggle)
        {
            int buffcount = mHeroLogicAtker.GetBuffCountByID(BuffConfig.BuffID);
#if CLIENT_LOGIC
            //判断是否存在特效和是否已经生成过特效了如果生成过了就不再生成
            if (!String.IsNullOrEmpty(BuffConfig.buffEffect) && buffcount == 0)
            {
                renderObject = ResourceMgr.Instance.LoadObj<RenderObject>(AssetPathConfig.BUFF + BuffConfig.buffEffect);
                SetRenderObj(renderObject);
                renderObject.SetLogicObject(mHeroLogicAtker);

                Debuger.Log("创建bufftEffect " + BuffConfig.buffEffect);
            }
#endif
            
            if(buffcount > 0)
                mHeroLogicAtker.RefreshBuffDurationRound(BuffConfig.BuffID);

            if(BuffConfig.buffType == BuffType.Control)
                mHeroLogicAtker.SetAnimState(AnimaState.StopAnima);
            mHeroLogicAtker.AddBuff(this);
        }

    }

    public void RefreshBuffDurationRound()
    {
        mCurAliveRoundCount = 0;
    }

    public override void OnDestroy()
    {
#if !CLIENT_LOGIC
        BattleLogger.TraceBuff("destroy id=" + BUFFID);
#endif
        Debuger.Log("buff OnDestroy buffID:" + BUFFID);
        logicObjectState = LogicObjectState.Death;
        renderObject?.OnRelease();
        BuffManager.Instance.DestroyBuff(this);
    }
}
