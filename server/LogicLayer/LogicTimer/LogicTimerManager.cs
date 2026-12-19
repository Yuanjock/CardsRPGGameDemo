using System;
using System.Collections;
using System.Collections.Generic;
#if CLIENT_LOGIC
using UnityEngine;
#endif

public class LogicTimerManager : Singleton<LogicTimerManager>, ILogicBehaviour
{
    private List<LogicTimer> mLogicTimerList = new List<LogicTimer>();
    public void OnCreate()
    {

    }

    public void CreateTimer(VInt daleytime, Action callback, int loop = 1)
    {
        LogicTimer logicTimer = new LogicTimer(daleytime,callback,loop);
        mLogicTimerList.Add(logicTimer);
    }

    public void OnDestroy()
    {
        mLogicTimerList.Clear();
    }

    public void OnLogicFrameUpdate()
    {
        for(int i = 0;i<mLogicTimerList.Count;i++)
        {
            mLogicTimerList[i].OnLogicFrameUpdate();
        }
        //删除定时器
        for(int i = mLogicTimerList.Count -1; i >=0;i--)
        {
            if(mLogicTimerList[i].Finished)
            {
                mLogicTimerList.Remove(mLogicTimerList[i]);
            }
        }
    }
}
