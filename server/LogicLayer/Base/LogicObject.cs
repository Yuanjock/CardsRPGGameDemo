using System.Collections;
using System.Collections.Generic;
#if CLIENT_LOGIC
using UnityEngine;
#endif

public enum LogicObjectState
{
    Survival,//存活状态
    Death, // 死亡状态
    SurvivalWiteing //存货等待状态
}


public class LogicObject : LogicBehaviour
{
    public LogicObjectState logicObjectState = LogicObjectState.Survival;
    public void SetRenderObj(RenderObject renderObject)
    {
        this.renderObject = renderObject;
#if CLIENT_LOGIC
        LogicPosition = new VInt3(renderObject.gameObject.transform.position);
#endif
        logicObjectState = LogicObjectState.Survival;
    }


    public override void OnDestroy()
    {
        renderObject?.OnRelease();
        base.OnDestroy();
    }
}
