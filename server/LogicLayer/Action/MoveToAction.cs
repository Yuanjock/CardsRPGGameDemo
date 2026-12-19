using System;
using System.Collections;
using System.Collections.Generic;
#if CLIENT_LOGIC
using UnityEngine;
#endif

public class MoveToAction : ActionBase
{
    private VInt3 mOriginPos;
    private LogicObject logicObject; //移动的对象
    private VInt3 targetPos; //移动的位置

    private VInt timems; //移动所需的总时间

    private Action OnComplete; // 移动完成的回调

    private VInt FrameLerpTime = 0; //帧间隔时间积累

    public MoveToAction(LogicObject logicObject, VInt3 targetPos, VInt timems, Action OnComplete)
    {
        mOriginPos = logicObject.LogicPosition;
        this.logicObject = logicObject;
        this.targetPos = targetPos;
        this.timems = timems;
        this.OnComplete = OnComplete;
    }

    public override void OnLogicFrameUpdate()
    {
        base.OnLogicFrameUpdate();
        if (timems <= 0)
        {
            logicObject.LogicPosition = targetPos;
            OnComplete?.Invoke();
            actionComplete = true;
            return;
        }
        FrameLerpTime += (VInt)LogicFrameAsyncConfig.logicFrameIntervalms;
        VInt lerpValue = FrameLerpTime / timems;
        logicObject.LogicPosition = VInt3.Lerp(mOriginPos, targetPos, lerpValue.RawFloat);
        //当插值比率大于1 就触发完成回调
        if (lerpValue >= VInt.one)
        {
            OnComplete?.Invoke();
            actionComplete = true;
            logicObject.LogicPosition = targetPos;
            return;
        }
    }
}
