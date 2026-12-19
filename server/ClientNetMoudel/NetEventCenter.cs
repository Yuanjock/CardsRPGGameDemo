using System;
using System.Collections.Generic;

/// <summary>
/// 网络消息事件中心（单例）：按消息序列号保存回调，供业务层订阅。
/// 三个方法（注册/注销/触发）内部都通过 lock 保证线程安全。
/// </summary>
public sealed class NetEventCenter : Singleton<NetEventCenter>
{
    private readonly object sync = new object();
    private readonly Dictionary<MsgId, Action<NetPacket>> callbacks =
        new Dictionary<MsgId, Action<NetPacket>>();

    /// <summary>
    /// 注册某个消息序列号的回调（同一个序列号可以注册多个，触发时按注册顺序调用）。
    /// </summary>
    public void Register(MsgId id, Action<NetPacket> callback)
    {
        if (callback == null)
            throw new ArgumentNullException(nameof(callback));

        lock (sync)
        {
            Action<NetPacket> existing;
            callbacks.TryGetValue(id, out existing);
            callbacks[id] = existing + callback;
        }
    }

    /// <summary>注销某个消息序列号的回调。</summary>
    public void Unregister(MsgId id, Action<NetPacket> callback)
    {
        if (callback == null)
            return;

        lock (sync)
        {
            Action<NetPacket> existing;
            if (!callbacks.TryGetValue(id, out existing))
                return;

            existing -= callback;
            if (existing == null)
                callbacks.Remove(id);
            else
                callbacks[id] = existing;
        }
    }

    /// <summary>
    /// 触发某个消息序列号的所有回调。
    /// 在锁内取回调快照，锁外执行，避免回调里再注册/注销造成死锁。
    /// </summary>
    public void Trigger(MsgId id, NetPacket packet)
    {
        Action<NetPacket> snapshot;
        lock (sync)
        {
            if (!callbacks.TryGetValue(id, out snapshot))
                return;
        }

        if (snapshot == null)
            return;

        try
        {
            snapshot(packet);
        }
        catch (Exception e)
        {
            Debuger.LogError("消息事件回调异常 " + id + ": " + e);
        }
    }

    /// <summary>清空所有订阅。</summary>
    public void Clear()
    {
        lock (sync)
            callbacks.Clear();
    }
}