using System.Collections;
using System.Collections.Generic;
#if CLIENT_LOGIC
using UnityEngine;
#endif

public class SkillConfigContent
{
    public static SkillConfig GetSkillConfig(int skillID)
    {
#if CLIENT_LOGIC
        SkillConfig skillConfig = ResourceMgr.Instance.LoadAssets<SkillConfig>(AssetPathConfig.SKILL_CONFIG+skillID);
#else
        SkillConfig skillConfig = ServerConfigCenter.GetSkill(skillID);
#endif
        if(skillConfig == null)
        {
            Debuger.LogError("技能加载报错 skillID"+skillID);
        }
        return skillConfig;
    }
    /// <summary>
    /// 加载buff
    /// </summary>
    /// <param name="buffID"></param>
    /// <returns></returns>
    public static BuffConfig GetBuffConfig(int buffID)
    {
#if CLIENT_LOGIC
        BuffConfig buffConfig = ResourceMgr.Instance.LoadAssets<BuffConfig>(AssetPathConfig.BUFF_CONFIG+buffID);
#else
        BuffConfig buffConfig = ServerConfigCenter.GetBuff(buffID);
#endif
        if(buffConfig == null)
        {
            Debuger.LogError("技能加载报错 buffID:"+buffID);
        }
        return buffConfig;
    }
}