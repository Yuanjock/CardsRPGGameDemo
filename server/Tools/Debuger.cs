using System;
using System.Collections;
using System.Collections.Generic;
#if CLIENT_LOGIC
using UnityEngine;
#endif

public static class Debuger
{
    /// <summary>服务器入口可用 --quiet 关闭日志输出；客户端默认保持开启。</summary>
    public static bool Enabled = true;

    public static void Log(object message)
    {
        if (!Enabled) return;
#if CLIENT_LOGIC
        Debug.Log(message);
#else
        Console.WriteLine(message);
#endif
    }

    public static void LogError(object message)
    {
        if (!Enabled) return;
#if CLIENT_LOGIC
        Debug.LogError(message);
#else
        Console.WriteLine(message);
#endif
    }
}