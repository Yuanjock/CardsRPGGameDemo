using System.Collections;
using System.Collections.Generic;
#if CLIENT_LOGIC
using UnityEngine;
#endif

public interface ILogicBehaviour 
{
    void OnCreate();
    void OnLogicFrameUpdate();
    void OnDestroy();
}
