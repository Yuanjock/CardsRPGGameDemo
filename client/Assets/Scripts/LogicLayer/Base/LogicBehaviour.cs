using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 只负责基础的属性和方法的声明不负责实现
/// </summary>
public class LogicBehaviour
{
    public RenderObject renderObject{get;protected set;}//渲染对象

    public VInt3 LogicPosition {get;set;} //逻辑位置

    //行动结束回调
    public Action OnActionEndCallBack{get;set;}

    public virtual void OnCreate(){}

    public virtual void OnLogicFrameUpdate(){}

    public virtual void OnDestroy(){}

    /// <summary>
    /// 回合开始时调用
    /// </summary>
    /// <param name="round"></param>
    public virtual void BeginRound(int round){}
    /// <summary>
    /// 回合结束时调用
    /// </summary>
    public virtual void EndRound(){}
    /// <summary>
    /// 行动开始时调用
    /// </summary>
    public virtual void BeginAction(){}

    /// <summary>
    /// 行动结束时调用
    /// </summary>
    public virtual void EndAction(){}
}
