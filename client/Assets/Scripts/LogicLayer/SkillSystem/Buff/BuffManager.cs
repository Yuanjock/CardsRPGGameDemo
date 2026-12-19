using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BuffManager : Singleton<BuffManager>, ILogicBehaviour
{
    public List<BuffLogic> buffList = new List<BuffLogic>();
    public void OnCreate()
    {
       
    }

    public BuffLogic CreateBuff(int buffID,LogicObject owner,LogicObject attacker)
    {
        Debuger.Log("添加一个buff buffID:"+buffID);
        BuffLogic buff = new BuffLogic(buffID,owner,attacker);
        buff.OnCreate();
        buffList.Add(buff);
        return buff;
    }
    public void OnLogicFrameUpdate()
    {
        foreach(var buff in buffList)
        {
            buff.OnLogicFrameUpdate();
        }

        for(int i = buffList.Count -1; i>=0;i--)
        {
            BuffLogic buff  = buffList[i];
            if(buff.logicObjectState == LogicObjectState.Death)
            {
                buff.OnDestroy();
                buffList.Remove(buff);
            }
        }
    }

    public void RemoveBuff(BuffLogic buff)
    {
        if(buffList.Contains(buff))
        {
            buffList.Remove(buff);
        }
    }

    public void DestroyBuff(BuffLogic buff)
    {
        buff.mHeroLogicAtker.RemoverBuff(buff);
    }

    public void OnDestroy()
    {
        for(int i = buffList.Count -1; i>=0;i--)
        {
            buffList[i].OnDestroy();
        }
        buffList.Clear();
    }

   
}
