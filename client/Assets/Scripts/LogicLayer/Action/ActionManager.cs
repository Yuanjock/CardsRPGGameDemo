using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ActionManager : Singleton<ActionManager>, ILogicBehaviour
{
    private List<ActionBase> actionBases = new List<ActionBase>();
    public void OnCreate()
    {

    }

    public void OnDestroy()
    {
        for (int i = actionBases.Count - 1; i >= 0; i--)
        {
            actionBases.Remove(actionBases[i]); 
        }
    }

    public void RunAction(ActionBase actionBase)
    {
#if CLIENT_LOGIC
        actionBases.Add(actionBase);
#else
        OnLogicFrameUpdate();
#endif
    }

    public void OnLogicFrameUpdate()
    {
        for (int i = 0; i < actionBases.Count; i++)
        {
            actionBases[i].OnLogicFrameUpdate();
        }
        //如果动作已经完成就删除动作
        for (int i = actionBases.Count - 1; i >= 0; i--)
        {
            if (actionBases[i].actionComplete == true)
                actionBases.Remove(actionBases[i]);
        }
    }
}
