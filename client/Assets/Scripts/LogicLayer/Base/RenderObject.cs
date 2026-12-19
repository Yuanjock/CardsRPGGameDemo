using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RenderObject : MonoBehaviour
{
    public LogicObject LogicObject{get;private set;}
    public virtual void SetLogicObject(LogicObject logicObject)
    {
        this.LogicObject = logicObject;
    }

    public virtual void Update()
    {
        if(LogicObject == null)
            return;
        gameObject.transform.position = Vector3.Lerp(gameObject.transform.position,LogicObject.LogicPosition.vec3,BattleWorld.datleTime);
    }

    public virtual void OnRelease()
    {
        GameObject.Destroy(gameObject);
    }
}
