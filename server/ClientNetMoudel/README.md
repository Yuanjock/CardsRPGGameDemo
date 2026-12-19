# ClientNetMoudel（客户端网络模块）

从服务器工程的 `NetMoudel` 中抽出的**客户端专用**网络模块，整个文件夹可以直接拷进 Unity 工程使用。

## 包含文件

| 文件 | 作用 |
|---|---|
| `MsgId.cs` | 消息序列号枚举（0 保留给心跳） |
| `PacketCodec.cs` | 包头编解码：4 字节序列号 + 4 字节长度 + 包体（小端） |
| `INetConnection.cs` | 连接抽象（`NetClient` 实现它，`NetPacket.Sender` 用它回包） |
| `NetPacket.cs` | 消息包：序列号 + 包体 + 发送方连接，支持泛型反序列化 |
| `MsgCodec.cs` | 单例：泛型 `Serialize<T>` / `Deserialize<T>` |
| `HandlerBase.cs` | 消息处理器基类，具体消息处理器继承它 |
| `MsgCenter.cs` | 单例：序列号 → 处理器，负责分发 |
| `NetEventCenter.cs` | 单例：注册 / 注销 / 触发消息事件（lock 保护） |
| `NetClient.cs` | 客户端 TCP 连接、粘包分包、心跳、发送队列 |

服务端的 `SocketManager.cs` / `ClientSocket.cs` / `MsgHandler.cs` 不在这个文件夹里，客户端不需要。

## 依赖

1. **Google.Protobuf.dll**（netstandard2.0）放到 `Assets/Plugins/`；
2. 工程里已有 `Singleton<T>`（`Assets/Scripts/Tools/Singleton.cs`）；
3. 工程里已有 `Debuger`（`Assets/Scripts/Tools/Debuger.cs`）；
4. `Api Compatibility Level` 用 `.NET Standard 2.1` 或 `.NET Framework`；
5. **WebGL 不支持** `TcpClient`，WebGL 需要改用浏览器 WebSocket（例如 NativeWebSocket）。

## 消息流转

```
NetClient 收到字节流
  → 粘包/分包解析
    → MsgCenter.Dispatch(new NetPacket(...))
      → 对应 HandlerBase.MsgHandler
        → NetEventCenter.Trigger(序列号, packet)
          → 订阅者
            → packet.Deserialize<T>() 或 MsgCodec.Instance.Deserialize<T>()
```

## Unity 使用示例

```csharp
using System.Collections.Concurrent;
using UnityEngine;

public class NetBootstrap : MonoBehaviour
{
    private readonly ConcurrentQueue<System.Action> mainThread = new();
    private NetClient client;

    void Awake()
    {
        client = new NetClient();

        // 1) 注册消息处理器：序列号 → 具体处理器
        MsgCenter.Instance.Register(new HelloHandler());

        // 2) 订阅消息事件
        NetEventCenter.Instance.Register(MsgId.Hello, OnHello);

        client.OnConnected += () => Debug.Log("已连接服务器");
        client.OnDisconnected += () => Debug.Log("已断开服务器");
        client.OnError += e => Debug.LogError(e);

        _ = client.ConnectAsync("127.0.0.1", 8181);
    }

    // 注意：这个回调在网络线程触发，不能直接碰 Unity API
    private void OnHello(NetPacket packet)
    {
        Hello hello = packet.Deserialize<Hello>();
        mainThread.Enqueue(() => Debug.Log("收到 Hello.ID = " + hello.ID));
    }

    void Update()
    {
        while (mainThread.TryDequeue(out var action))
            action();
    }

    void OnDestroy()
    {
        client?.Dispose();
    }
}
```

## 发送

```csharp
// 直接发 protobuf 消息（内部序列化 + 组包）
client.Send(MsgId.Hello, new Hello { ID = 42 });

// 或者发原始包体
client.Send(MsgId.Hello, bodyBytes);
```

## 新增一条消息的步骤

1. 在 `MsgId` 里加序列号；
2. 写 `XxxHandler : HandlerBase`，构造函数传 `MsgId.Xxx`，重写 `MsgHandler` 并调用 `Broadcast(packet)`；
3. 启动时 `MsgCenter.Instance.Register(new XxxHandler());`
4. 业务处 `NetEventCenter.Instance.Register(MsgId.Xxx, OnXxx);`
5. 回调里 `var msg = packet.Deserialize<Xxx>();` 处理；需要回包用 `packet.Sender.Send(MsgId.Xxx, msg)`。

## 注意

- 在 Unity 主线程创建 `NetClient`（Awake/Start 里第一次访问 `NetClient.Instance`）时，收包和连接回调会自动切回主线程；
- 如果在后台线程创建，回调仍在后台线程，需要自己用 `ConcurrentQueue` + `Update` 切回主线程；
- 心跳默认每 10 秒发送协议 0，服务器会原样回发；超过 30 秒没收到任何数据会自动断开；
- 断线后可以重新 `ConnectAsync`（内部会清理旧连接），也可以直接 new 一个新的 `NetClient`。