using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SkillConfigContent
{
    public static SkillConfig GetSkillConfig(int skillID)
    {
        SkillConfig skillConfig = ResourceMgr.Instance.LoadAssets<SkillConfig>(AssetPathConfig.SKILL_CONFIG+skillID);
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
        BuffConfig buffConfig = ResourceMgr.Instance.LoadAssets<BuffConfig>(AssetPathConfig.BUFF_CONFIG+buffID);
        if(buffConfig == null)
        {
            Debuger.LogError("技能加载报错 buffID:"+buffID);
        }
        return buffConfig;
    }
}
