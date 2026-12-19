using System.Collections;
using System.Collections.Generic;
#if CLIENT_LOGIC
using UnityEngine;
#endif

public class ActionBase : ILogicBehaviour
{
    public bool actionComplete =false;
    public void OnCreate()
    {
        
    }

    public void OnDestroy()
    {
        
    }

    public virtual void OnLogicFrameUpdate()
    {
        
    }
}
