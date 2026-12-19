using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BulletLogic : BulletBase
{
    public BulletLogic(LogicObject attack, LogicObject tarage, VInt flightTime, Action onComplete) : base(attack, tarage, flightTime, onComplete) { }
    public override void OnCreate()
    {
        base.OnCreate();
        logicObjectState = LogicObjectState.Survival;
        MoveToAction moveToAction = new MoveToAction(this, mTarage.LogicPosition, FlightTime, MoveOnComplete);
        ActionManager.Instance.RunAction(moveToAction);
    }

    public void MoveOnComplete()
    {
        OnComplete?.Invoke();
        logicObjectState = LogicObjectState.Death;
    }

    public override void OnDestroy()
    {
        base.OnDestroy();
#if RENDER_LOGIC
        renderObject?.OnRelease();
#endif
    }
}
