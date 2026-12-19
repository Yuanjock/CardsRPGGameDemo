using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SkillManager : Singleton<SkillManager>, ILogicBehaviour
{
    public void OnCreate()
    {
       
    }
    /// <summary>
    ///  技能释放接口
    /// </summary>
    /// <param name="skillID"></param>
    /// <param name="owner"></param>
    /// <param name="isNormal"></param>
    /// <returns></returns>
    public Skill ReleaseSkill(int skillID,LogicObject owner,bool isNormal)
    {
        //Debuger.Log("skillID: "+skillID);
        Skill skill = new Skill(skillID,owner,isNormal);
        skill.ReleaseSkill();
        return skill;
    }

    public void OnDestroy()
    {
       
    }

    public void OnLogicFrameUpdate()
    {
        
    }
}
