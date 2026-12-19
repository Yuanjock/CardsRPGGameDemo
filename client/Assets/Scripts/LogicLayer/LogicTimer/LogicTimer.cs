using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LogicTimer : ILogicBehaviour
{
    public Action OnComplete;
    public VInt daleyTime;
    public int loopCount;
    private VInt mCurTime;//当前时间积累
    public bool Finished = false;
    public LogicTimer(VInt daleytime, Action callback, int loop = 1)
    {
        OnComplete =callback;
        daleyTime = daleytime;
        loopCount = loop;
    }
    public void OnCreate()
    {
        
    }

    public void OnDestroy()
    {
        
    }

    public void OnLogicFrameUpdate()
    {
        mCurTime+=(VInt)LogicFrameAsyncConfig.logicFrameIntervalms;
        if(mCurTime>= daleyTime)
        {
            OnComplete?.Invoke();
            mCurTime = 0;
            loopCount--;
            if(loopCount==0)
                Finished = true;
        }
    }
}
