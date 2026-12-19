using System;
using System.Collections;
using System.Collections.Generic;
#if CLIENT_LOGIC
using UnityEngine;
#endif

public class BulletBase : LogicObject
{
    protected LogicObject mAttacker; // 攻击者
    protected LogicObject mTarage; //被攻击者
    protected VInt FlightTime; //飞行时间
    protected Action OnComplete; //飞行完成回调

    public BulletBase(LogicObject attack,LogicObject tarage,VInt flightTime,Action onComplete)
    {
        mAttacker = attack;
        mTarage = tarage;
        FlightTime = flightTime;
        OnComplete = onComplete;
    }
}
