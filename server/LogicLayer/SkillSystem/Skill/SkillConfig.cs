using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
//using UnityEngine;
using Newtonsoft.Json;
#if CLIENT_LOGIC
[CreateAssetMenu(fileName = "SkillConfig", menuName = "SkillConfig", order = 0)]
public class SkillConfig : ScriptableObject
#else 
public class SkillConfig
#endif
{
#if !CLIENT_LOGIC
    /// <summary>Unity 导出 json 时带出的资产名；技能表里 id 为 0 时用它兜底。</summary>
    public string name;
#endif
#if CLIENT_LOGIC
    [JsonIgnore]
    public Sprite skillIcon; //技能图标
#endif
    public int skillID;  //技能id
    public string skillName; //技能名字
    public int needRageValue = 100; //释放技能所需的怒气值
    public int skillShakeBeforeTimems; //技能前摇
    public int skillDurationTimems; //技能释放所需时间
    public int skillShakeAfterTimems; //技能后摇
    public SkillType skillType; //技能类型
    public TargetType targetType; //技能目标
    public SkillAttcakType skillAttcakType; //技能攻击类型
    public DamageType damageType; //伤害类型
    public int damagePrecent; //伤害比率

    //渲染层
    public string buttle; //子弹预制体
    public string skillAnim; //技能动画
#if CLIENT_LOGIC
    [JsonIgnore]
    public AudioClip audioClip; //技能音效
#endif
    public string skillEffect; //技能特效
    public string skillHitEffect; //技能命中特效
    public int[] addBuffs; //技能携带buff
#if CLIENT_LOGIC
    [TextArea(4, 6)]
#endif
    public string skillDes; //技能描述



}
/// <summary>
/// 技能类型
/// </summary>
public enum SkillType
{
    MoveToAttack,//普通攻击类型
    MoveToEnemyCenter, //移动到怪物中间攻击
    MoveToCenter, //移动到屏幕中间攻击
    Chant, //吟唱形
    Buttlistic //弹道类型

}

/// <summary>
/// 技能目标
/// </summary>
public enum TargetType 
{
    None,
    Teamate, //队友
    Enemy //敌人
}

/// <summary>
/// 技能攻击类型
/// </summary>
public enum SkillAttcakType
{
    Singleton, //单体攻击
    AllHero, //AOE伤害
    BackRowHero, //后排攻击
    FrontRowHero, //前排攻击
    SamColumHero //同一列攻击
}
/// <summary>
/// 伤害类型
/// </summary>
public enum DamageType
{
    None,
    NormalAtk, //普通攻击类型
    RealAtk, //真实伤害类型
    AttackPrecentAtk, //攻击力百分比类型
    HPPrecentAtk //血量百分比类型
}
