using System;
using System.Collections.Generic;

/// <summary>
/// 消息处理中心（单例）：保存“消息序列号 → 具体消息处理器”的映射。
/// 核心网络模块收到消息后调用 Dispatch，这里根据序列号找到处理器并执行。
/// </summary>
public sealed class MsgCenter : Singleton<MsgCenter>
{
    private readonly object sync = new object();
    private readonly Dictionary<MsgId, HandlerBase> handlers = new Dictionary<MsgId, HandlerBase>();

    /// <summary>已注册的处理器数量。</summary>
    public int Count
    {
        get
        {
            lock (sync)
                return handlers.Count;
        }
    }

    /// <summary>注册一个消息处理器（同一个序列号重复注册会覆盖）。</summary>
    public void Register(HandlerBase handler)
    {
        if (handler == null)
            throw new ArgumentNullException(nameof(handler));

        lock (sync)
        {
            handlers[handler.Id] = handler;
        }
    }

    /// <summary>注销某个序列号的处理器。</summary>
    public bool Unregister(MsgId id)
    {
        lock (sync)
        {
            return handlers.Remove(id);
        }
    }

    /// <summary>
    /// 核心网络模块收到完整消息后调用：按序列号找到处理器，把消息包传给它的 MsgHandler。
    /// </summary>
    public void Dispatch(NetPacket packet)
    {
        if (packet == null)
            return;

        HandlerBase handler;
        lock (sync)
        {
            handlers.TryGetValue(packet.Id, out handler);
        }

        if (handler == null)
        {
            Debuger.LogError("未注册的消息处理器: " + packet.Id);
            return;
        }

        try
        {
            handler.MsgHandler(packet);
        }
        catch (Exception e)
        {
            Debuger.LogError("消息处理异常 " + packet.Id + ": " + e);
        }
    }

    /// <summary>清空所有处理器。</summary>
    public void Clear()
    {
        lock (sync)
            handlers.Clear();
    }
}