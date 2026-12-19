using System;
using System.Collections;
using System.Collections.Generic;
#if CLIENT_LOGIC
using UnityEngine;
#endif

/// <summary>
/// 技能状态
/// </summary>
public enum SkillState
{
    None,
    ShakeBefor,//技能前摇
    ShakeAfter//技能后摇
}


public class Skill
{
    public int skillID;
    public HeroLogic mSkillOwner;
    public bool isNormal;
    public SkillConfig skillConfig { get; private set; }
    public SkillState mSkillState { get; private set; }
    public HeroLogic Target { get; private set; }
    /// <summary>
    /// 初始化技能
    /// </summary>
    /// <param name="skillID"></param>
    /// <param name="owner"></param>
    /// <param name="isNormal"></param>
    public Skill(int skillID, LogicObject owner, bool isNormal)
    {
        this.skillID = skillID;
        this.mSkillOwner = (HeroLogic)owner;
        this.isNormal = isNormal;
        mSkillState = SkillState.None;
        skillConfig = SkillConfigContent.GetSkillConfig(skillID);
    }
    /// <summary>
    /// 释放技能
    /// </summary>
    public void ReleaseSkill()
    {
#if !CLIENT_LOGIC
        BattleLogger.TraceSkill("release skillID=" + skillID + " owner=" + mSkillOwner.ID + " isNormal=" + isNormal +
            " type=" + (skillConfig != null ? skillConfig.skillType.ToString() : "NULL"));
#endif
        if (skillConfig == null)
        {
            SkillEnd();
            return;
        }
        SkillShakeBefore();
        PlaySkillAnima();
        if (skillConfig.skillType == SkillType.MoveToAttack || skillConfig.skillType == SkillType.MoveToEnemyCenter || skillConfig.skillType == SkillType.MoveToCenter)
            MoveToTarget(SkillTriggle);
        else if (skillConfig.skillType == SkillType.Chant)
        {
            SkillChant(SkillTriggle);
        }
        else if (skillConfig.skillType == SkillType.Buttlistic)
        {
            //技能前摇结束触发
            LogicTimerManager.Instance.CreateTimer((VInt)skillConfig.skillShakeBeforeTimems, CreateBullet);
        }
    }
    /// <summary>
    /// 技能前摇
    /// </summary>
    public void SkillShakeBefore()
    {
        mSkillState = SkillState.ShakeBefor;
    }
    /// <summary>
    /// 播放技能动画
    /// </summary>
    public void PlaySkillAnima()
    {
        if (skillConfig == null)
        {
#if CLIENT_LOGIC
            Debuger.Log(mSkillOwner.renderObject.name + "skillConfig为空");
#endif
        }
        //Debuger.Log(mSkillOwner.renderObject.name + "释放技能 skillID:" + skillConfig.skillID);
        mSkillOwner.PlayeAnima(skillConfig.skillAnim);
        if (isNormal)
        {
#if RENDER_LOGIC
            RenderWorldNodes.Instance.skillWindow.PlayAnim(skillConfig,mSkillOwner.ID);
#endif
        }
    }
    /// <summary>
    /// 吟唱型技能
    /// </summary>
    /// <param name="chantCallBack"></param>
    public void SkillChant(Action chantCallBack)
    {
        LogicTimerManager.Instance.CreateTimer((VInt)skillConfig.skillShakeAfterTimems, chantCallBack);
    }

    /// <summary>
    ///  弹道型技能创建子弹
    /// </summary>
    /// <param name="callBack"></param>
    public void CreateBullet()
    {
        Target = BattleRule.GetNormalAttackTarget(WorldManager.BattleWorld.GetHeroLogicByTeam(mSkillOwner, (HeroTeamType)skillConfig.targetType), mSkillOwner.HeroData.seatID);
        if (Target == null)
        {
            //没有目标（对方已全灭）时直接结束，避免子弹用空目标创建移动动作
#if !CLIENT_LOGIC
            BattleLogger.TraceSkill("bullet no target skillID=" + skillID + " owner=" + mSkillOwner.ID);
#endif
            SkillEnd();
            return;
        }
        BulletManager.Instance.CreateBullet(skillConfig.buttle, mSkillOwner, Target, (VInt)skillConfig.skillDurationTimems, SkillTriggle);
    }

    /// <summary>
    /// 移动到目标位置
    /// </summary>
    public void MoveToTarget(Action callback)
    {
        VInt3 vInt3 = VInt3.zero;
        if (skillConfig.skillType == SkillType.MoveToAttack)
        {
            Target = BattleRule.GetNormalAttackTarget(WorldManager.BattleWorld.GetHeroLogicByTeam(mSkillOwner, (HeroTeamType)skillConfig.targetType), mSkillOwner.HeroData.seatID);
            if (Target == null)
            {
                //没有可攻击目标时原地释放，避免空引用
                vInt3 = new VInt3(mSkillOwner.LogicPosition.x, mSkillOwner.LogicPosition.y, mSkillOwner.LogicPosition.z);
            }
            else
            {
                vInt3 = new VInt3(Target.LogicPosition.x, Target.LogicPosition.y, Target.LogicPosition.z);
                VInt z = mSkillOwner.HeroTeamType == HeroTeamType.Enemy ? new VInt(-3).Int : new VInt(3).Int;
                vInt3.z -= z.RawInt;
            }
        }
        else if (skillConfig.skillType == SkillType.MoveToCenter)
        {
#if CLIENT_LOGIC
            vInt3 = new VInt3(RenderWorldNodes.Instance.centerTrans.position);
#else
            vInt3 = mSkillOwner.LogicPosition;
#endif
        }
        else if (skillConfig.skillType == SkillType.MoveToEnemyCenter)
        {
#if CLIENT_LOGIC
            vInt3 = new VInt3(mSkillOwner.HeroTeamType == HeroTeamType.Enemy ? RenderWorldNodes.Instance.selfCenterTrans.position :
            RenderWorldNodes.Instance.enemyCenterTrans.position);
#else
            vInt3 = mSkillOwner.LogicPosition;
#endif
        }
        MoveToAction moveToAction = new MoveToAction(mSkillOwner, vInt3, skillConfig.skillShakeBeforeTimems, callback);
        ActionManager.Instance.RunAction(moveToAction);
    }
    /// <summary>
    /// 技能触发
    /// </summary>
    public void SkillTriggle()
    {
#if !CLIENT_LOGIC
        BattleLogger.TraceSkill("triggle skillID=" + skillID + " owner=" + mSkillOwner.ID);
#endif
        List<HeroLogic> attackHero = CasuseDamage();
        CreateSkillEffect(attackHero);
        AdditionBuff(attackHero);
        SkillShakeAfter();
        if (skillConfig.skillDurationTimems > 0) //如果技能持续时间不为零 就延迟触发
        {
            LogicTimerManager.Instance.CreateTimer((VInt)skillConfig.skillDurationTimems, () => { MoveToSeat(SkillEnd); });
        }
        else
            MoveToSeat(SkillEnd);

    }
    /// <summary>
    /// 创建技能特效
    /// </summary>
    public void CreateSkillEffect(List<HeroLogic> attackHero)
    {
#if RENDER_LOGIC
        //普通攻击特效
        if (!String.IsNullOrEmpty(skillConfig.skillHitEffect))
        {
            for (int i = 0; i < attackHero.Count; i++)
            {
                SkillEffect effect = ResourceMgr.Instance.LoadObj<SkillEffect>(AssetPathConfig.SKILL_EFFECT + skillConfig.skillHitEffect);
                effect.SetEffectPos(attackHero[i].LogicPosition);
            }
        }
        //技能特效
        if (!String.IsNullOrEmpty(skillConfig.skillEffect))
        {
            SkillEffect effect = ResourceMgr.Instance.LoadObj<SkillEffect>(AssetPathConfig.SKILL_EFFECT + skillConfig.skillEffect);
            if (mSkillOwner.HeroTeamType == HeroTeamType.Enemy) //如果敌方队伍技能特效需要旋转180
            {
                Vector3 angle = effect.transform.eulerAngles;
                angle.y = 180;
                effect.transform.eulerAngles = angle;
            }
            //如果攻击所有英雄 那就生成一个放到屏幕中间
            if (skillConfig.skillAttcakType == SkillAttcakType.AllHero)
            {
                effect.SetEffectPos(VInt3.zero);
            }
            else
            {
                effect.SetEffectPos(mSkillOwner.LogicPosition);
            }
        }
#endif
    }
    /// <summary>
    /// 计算技能伤害
    /// </summary>
    public List<HeroLogic> CasuseDamage()
    {
        List<HeroLogic> list = WorldManager.BattleWorld.GetHeroLogicByTeam(mSkillOwner, (HeroTeamType)skillConfig.targetType);
        //计算需要搜到攻击的英雄
        List<HeroLogic> attackHero = BattleRule.GetHeroListBySkillAttackType(skillConfig.skillAttcakType, list, mSkillOwner.HeroData.seatID);

        foreach (var item in attackHero)
        {
            VInt damage = BattleRule.CalculateDamageByDamageType(skillConfig, mSkillOwner, item);
            item.UpdateAnger(item.HeroData.takeDamageRange);
            if (damage != 0)
            {
                if (skillConfig.targetType == TargetType.Teamate)
                    item.OnDamage(-damage);
                else
                    item.OnDamage(damage);
                Debuger.Log("Damge:" + damage.RawInt);
            }
        }

        return attackHero;
    }
    /// <summary>
    /// 添加buff
    /// </summary>
    public void AdditionBuff(List<HeroLogic> attackHeroList)
    {
        if (skillConfig.addBuffs != null && skillConfig.addBuffs.Length > 0)
        {
#if !CLIENT_LOGIC
            BattleLogger.TraceSkill("addBuffs skillID=" + skillID + " targets=" + attackHeroList.Count +
                " buffs=" + string.Join(",", skillConfig.addBuffs));
#endif
            //遍历所有需要被攻击的对象 为他们添加buff
            foreach (var hero in attackHeroList)
            {
                for (int i = 0; i < skillConfig.addBuffs.Length; i++)
                {
                    BuffManager.Instance.CreateBuff(skillConfig.addBuffs[i], mSkillOwner, hero);
                }
            }
        }
    }
    /// <summary>
    /// 技能后摇
    /// </summary>
    public void SkillShakeAfter()
    {
        mSkillState = SkillState.ShakeAfter;
    }
    /// <summary>
    /// 移动回原始位置
    /// </summary>
    public void MoveToSeat(Action callBack)
    {
        if (skillConfig.skillType == SkillType.Chant || skillConfig.skillType == SkillType.Buttlistic)
        {
            LogicTimerManager.Instance.CreateTimer((VInt)skillConfig.skillShakeAfterTimems, callBack);
        }
        else
        {
#if CLIENT_LOGIC
            List<Transform> seatList = mSkillOwner.HeroTeamType == HeroTeamType.Self ? RenderWorldNodes.Instance.playerHero : RenderWorldNodes.Instance.enemyHero;
            VInt3 Pos = new VInt3(seatList[mSkillOwner.HeroData.seatID].position);
            //Debuger.Log("hero:"+mSkillOwner.renderObject.name+"移动到座位:"+Pos.vec3);
#else
            VInt3 Pos = mSkillOwner.LogicPosition;
#endif
            MoveToAction moveToAction = new MoveToAction(mSkillOwner, Pos, (VInt)skillConfig.skillShakeAfterTimems, callBack);
            ActionManager.Instance.RunAction(moveToAction);
        }

    }
    /// <summary>
    /// 技能结束
    /// </summary>
    public void SkillEnd()
    {
#if !CLIENT_LOGIC
        BattleLogger.TraceSkill("end skillID=" + skillID + " owner=" + mSkillOwner.ID);
#endif
        mSkillState = SkillState.None;
        mSkillOwner.EndAction();
        //Debuger.Log("SkillEnd  id "+skillID);
    }
}
