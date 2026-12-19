using System.Collections;
using System.Collections.Generic;
#if CLIENT_LOGIC
using UnityEngine;
#endif

#if CLIENT_LOGIC
public class RenderObject : MonoBehaviour
#else
public class RenderObject
#endif
{
    public LogicObject LogicObject{get;private set;}
    public virtual void SetLogicObject(LogicObject logicObject)
    {
        this.LogicObject = logicObject;
    }

#if CLIENT_LOGIC
    public virtual void Update()
    {
        if(LogicObject == null)
            return;
        gameObject.transform.position = Vector3.Lerp(gameObject.transform.position,LogicObject.LogicPosition.vec3,BattleWorld.datleTime);
    }
#endif

    public virtual void OnRelease()
    {
#if CLIENT_LOGIC
        GameObject.Destroy(gameObject);
#endif
    }
}