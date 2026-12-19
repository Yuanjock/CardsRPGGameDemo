using System.Collections;
using System.Collections.Generic;
#if CLIENT_LOGIC
using UnityEngine;
#endif

public class LogicFrameAsyncConfig
{
    public static long logicFrameID;
    public static float logicFrameInterval = 0.066f; //一秒15帧

    public static int logicFrameIntervalms = 66;
}
