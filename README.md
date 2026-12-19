# CardsRPGGame

Unity 帧同步/确定性卡牌战斗 Demo 单仓库。

## 目录

- `client/` — Unity 2022.3 客户端（战斗逻辑、表现层、网络层、UI）
- `server/` — .NET 5 服务器（TCP 接入、BattleService、战斗结果校验）

## 文档

- 客户端说明：[client/README.md](client/README.md)
- 服务器说明：[server/README.md](server/README.md)
- 架构图：[client/architecture.png](client/architecture.png)

## 快速开始

1. 启动服务器：

   ```bash
   cd server
   dotnet run -- --port 8181
   ```

2. Unity 打开 `client/` 工程，运行 `Assets/Main.unity`。
3. 登录 → 选英雄 → 开始战斗 → 查看结果。

详细流程、战斗系统、Buff 系统、网络系统说明见 `client/README.md`。