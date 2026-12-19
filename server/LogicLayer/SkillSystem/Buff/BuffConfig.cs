using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;
#if CLIENT_LOGIC
using UnityEngine;
#endif

#if CLIENT_LOGIC
[CreateAssetMenu(fileName = "BuffConfig", menuName = "BuffConfig", order = 0)]
public class BuffConfig : ScriptableObject
#else
public class BuffConfig
#endif
{
#if !CLIENT_LOGIC
    /// <summary>Unity 导出 json 时带出的资产名；BuffID 为 0 时用它兜底。</summary>
    public string name;
#endif
#if CLIENT_LOGIC
    [JsonIgnore]
    public Sprite BuffIcon; //buff图标
#endif
    public int BuffID; //buff id
    public string BuffName; //buff 名字

    public int maxStackingNum; //buff最大层数

    public int buffDurationTimeMS; //buff持续时间

    public int buffDurationRound; //buff持续回合数

    public int buffTriggleIntervalMS;//buff 触发间隔

    public int buffTriggleProbability;// buff触发概率

    public BuffType buffType;
    public BuffState buffState;

    public BuffTriggleType buffTriggleType;
    public BuffDamageType buffDamageType;

    public int damgePrecentage; //伤害百分比
#if CLIENT_LOGIC
    [JsonIgnore]
    public AudioClip buffAudio; //buff音效
#endif

    public string buffEffect;//buff特效
#if CLIENT_LOGIC
    [TextArea(4, 6)]
#endif
    public string buffDes; //buff描述
}
/// <summary>
/// buff 类型
/// </summary>
public enum BuffType
{
    DamageBuff, //伤害型buff
    Buff, //增益buff
    Debuff, //减益buff
    Control, //控制型buff
}

/// <summary>
/// buff 状态
/// </summary>
public enum BuffState
{
    None,
    PercentageReduceDamage,//百分比减伤
    DamageDeeping,//伤害加深
    HPRecoveryIncrease,//血量恢复增加
    HPRecoveryReduce,//血量恢复减少
    Durn,//燃烧
    Purify,//净化
    Forzen, //冰冻
    AtkAdd,
    DefAdd,
}
/// <summary>
/// buff 触发类型
/// </summary>
public enum BuffTriggleType
{
    OneDamage_RealTime,//即时触发 一次性伤害
    MultisegmentDamage_RealTime, //即时触发，多端伤害
    Damage_RoundStart,//回合开始时触发
    Damage_RoundEnd,//回合结束后触发
}
/// <summary>
/// buff伤害类型
/// </summary>
public enum BuffDamageType
{
    None,
    NormalAtk, //普通攻击类型
    RealAtk, //真实伤害类型
    AttackPrecentAtk, //攻击力百分比类型
    HPPrecentAtk //血量百分比类型
}