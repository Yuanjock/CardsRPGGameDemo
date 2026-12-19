# CardsRPGGame — 确定性帧驱动卡牌战斗 Demo

> 客户端工程根目录：`CardsRPGGameClient`；服务器工程根目录：`CardsRPGGameServer`。
> 本文档同时适用于两个仓库，`architecture.png` 与本文档同级。

一个 **Unity 客户端 + .NET 服务器** 的 5v5 卡牌放置/自动战斗 Demo。

战斗逻辑基于**定点数 + 固定逻辑帧**实现，客户端与服务器使用同一套战斗逻辑（各自工程一份拷贝，通过条件编译区分表现层）；服务器使用相同的战斗种子独立演算，并把胜负结果作为权威结果返回给客户端。

![架构图](architecture.png)

---

## 目录

- [1. 项目简介](#1-项目简介)
- [2. 功能特性](#2-功能特性)
- [3. 技术栈](#3-技术栈)
- [4. 快速开始](#4-快速开始)
- [5. 工程结构](#5-工程结构)
- [6. 总体架构](#6-总体架构)
- [7. 战斗系统](#7-战斗系统)
- [8. Buff 系统](#8-buff-系统)
- [9. 网络系统](#9-网络系统)
- [10. 配置与数据](#10-配置与数据)
- [11. 性能与验证](#11-性能与验证)
- [12. 已知限制与后续计划](#12-已知限制与后续计划)
- [13. 关键文件索引](#13-关键文件索引)

---

## 1. 项目简介

- **玩法**：登录 → 选择 5 个英雄并拖拽换位 → 开始战斗 → 自动回合制战斗 → 查询并展示战斗结果。
- **客户端**：Unity 2022.3.62f3c1，负责表现、输入、UI、战斗表现层。
- **服务器**：.NET 5 控制台程序，负责网络接入、战斗演算、结果权威判定。
- **战斗内核**：`VInt`/`VInt3` 定点数、66ms 固定逻辑帧、`LogicRandom` 种子随机、技能/Buff/子弹/动作/定时器全部按逻辑帧推进。
- **网络**：TCP 长连接，自定义 `4 字节协议号 + 4 字节包体长度 + protobuf 包体` 协议，内置心跳与粘包/分包处理。

### 技术亮点

- **确定性战斗**：定点数 + 固定逻辑帧 + 种子随机，同一端相同阵容与种子可复现同一场战斗。
- **双端同源逻辑**：客户端/服务器使用同一套逻辑代码，`#if CLIENT_LOGIC` 区分表现层与配置加载。
- **服务器权威**：服务器独立演算并保存胜负，客户端通过 `BattleID` 查询结果。
- **完整网络链路**：TCP 自定义包头、protobuf、心跳、粘包/分包、主线程消息派发。
- **可观测与压测**：`--trace` 帧级技能/Buff 日志、回合战况日志、`--repeat` 批量跑战斗。

---

## 2. 功能特性

### 客户端

- 登录界面、选英雄界面、战斗界面、结算界面。
- 5 个英雄座位，支持拖拽换位；开始战斗时把「英雄 id 列表 + 座位列表」发给服务器。
- 战斗表现：
  - 英雄模型、待机/攻击/受击/死亡动画；
  - HUD 血条、怒气条、Buff 图标、伤害/治疗飘字、Buff 飘字；
  - 技能前摇/后摇、位移、吟唱、弹道、AOE 特效；
  - 回合提示、逻辑帧显示、战斗加速（x1/x2/x3）、暂停、跳转结算。
- 客户端本地也跑同一套战斗逻辑，用于表现；最终胜负以服务器返回为准。

### 服务器

- TCP 监听、连接管理、心跳检测、粘包/分包。
- 登录校验（Demo 级：`requsetcode == 1` 回 200，否则 400）。
- 开始战斗：
  - 校验英雄 id 与座位列表等长、座位 0~4 不重复；
  - 从 `Hero.json` 复制英雄数据，构建玩家阵容；
  - 构建默认敌方阵容（501~505）；
  - 生成 `BattleID` 和 `1~100` 的 `BattleSeed`；
  - 回复双方英雄、战斗 id、种子；
  - 后台线程跑完战斗，把胜负写入该客户端的 `ClientSocket`。
- 战斗结果查询：按 `BattleID` 返回 `IsWin`，战斗未跑完时最多等待 10 秒。
- 本地战斗模式：不启动网络，直接跑 5v5 模拟，支持 `--repeat` 压测、`--trace` 帧级日志。

---

## 3. 技术栈

| 分类 | 技术 |
|---|---|
| 客户端引擎 | Unity 2022.3.62f3c1（China 版） |
| 客户端语言 | C# |
| 服务器 | .NET 5 Console App |
| 序列化 | Google.Protobuf 3.37.0 |
| 配置 | Newtonsoft.Json 13.x |
| 网络 | `System.Net.Sockets`（TcpListener / TcpClient / Socket） |
| 客户端动画/UI | UGUI、DOTween、Animator |
| 协议生成 | `protoc.exe`（仓库 `Proto/` 下自带） |
| 定点数 | 自研 `VInt`（×1024）、`VInt3`（×1000） |

---

## 4. 快速开始

### 4.1 环境要求

- Unity **2022.3.62f3c1**（或同系列 2022.3 LTS）。
- .NET SDK **5.0** 或更高（服务器目标框架为 `net5.0`）。
- Windows（服务器与客户端默认连接 `127.0.0.1:8181`）。

### 4.2 启动服务器

服务器工程位于独立目录（示例：`E:\C#learning\work\CardsRPGGameServer`）：

```bash
cd E:\C#learning\work\CardsRPGGameServer
dotnet run -- --port 8181
```

看到以下输出即启动成功：

```
ServerConfigCenter: heroes = 10
已注册消息处理器数: 6
服务器已启动，监听端口 8181，Ctrl+C 退出
```

也可以先编译再运行：

```bash
dotnet build
dotnet run --no-build -- --port 8181
```

### 4.3 启动客户端

1. 用 Unity 打开本工程（`CardsRPGGameClient`）。
2. 打开场景 `Assets/Main.unity`。
3. 确认 `Main` 场景中的 `GameMain` 已挂载，连接地址为 `127.0.0.1:8181`（在 `GameMain.ConnectNet()` 中）。
4. 点击 Play。

### 4.4 操作流程

1. 点击登录按钮，收到 `resultcode == 200` 后进入选英雄界面。
2. 选英雄界面会自动加载 101~105 五个英雄到座位上；可用鼠标拖拽英雄换位。
3. 点击开始按钮，客户端发送 `StartBattleRequest`。
4. 服务器回复 `StartBattleResponse`（双方英雄 + `BattleID` + `BattleSeed`），客户端开始战斗。
5. 战斗结束后客户端发送 `BattleResultRequest`，服务器回复 `BattleResultResponse`，弹出胜利/失败。
6. 战斗中可点击加速/暂停；`JumpBattleButtonClick` 可直接查询结果。

> 调试快捷键（仅客户端，`BattleWorld.OnUpdata` 中）：`Q`/`E` 释放 1010/1011，`A`/`S` 释放 1041/1040。

### 4.5 服务器命令行参数

```bash
dotnet run -- --help
```

| 参数 | 说明 | 默认 |
|---|---|---|
| `--port <n>` | 网络监听端口 | `8181` |
| `--battle` | 本地战斗模拟模式（不监听网络） | 关闭 |
| `--player 101,102,...` | 玩家阵容英雄 id | `101~105` |
| `--enemy 501,502,...` | 敌方阵容英雄 id | `501~505` |
| `--seed <n>` | 本地模拟随机种子 | `3` |
| `--interval <ms>` | 每个逻辑帧的真实间隔（0 = 全速） | `0` |
| `--max-frames <n>` | 单场最大逻辑帧数（防死循环） | `200000` |
| `--log-every <n>` | 每 N 帧打印战况 | `0` |
| `--repeat <n>` | 连续跑 N 场（压测） | `1` |
| `--quiet` | 关闭 Debuger 日志 | 关闭 |
| `--trace` | 输出技能/Buff 帧级时间线 | 关闭 |

本地战斗示例：

```bash
dotnet run -- --battle --repeat 200 --quiet
dotnet run -- --battle --trace --max-frames 5000
```

### 4.6 重新生成 protobuf 代码

```bash
cd Proto
protoc.exe -I proto --csharp_out=csharp ^
  Hello.proto LoginRequest.proto HeroDataPB.proto ^
  StartBattleRequest.proto StartBattleResponse.proto ^
  BattleResultRequest.proto BattleResultResponse.proto
```

生成后把 `Proto/csharp/*.cs` 同步到：

- 客户端：`Assets/Scripts/NetMoudel/Msg/`
- 服务器：`NetMoudel/Msg/`

---

## 5. 工程结构

```
CardsRPGGameClient/
├─ Assets/
│  ├─ Main.unity                       # 唯一场景：登录 → 选人 → 战斗
│  ├─ Scripts/
│  │  ├─ GameMain.cs                   # 入口：注册网络 Handler、连接、驱动 WorldManager
│  │  ├─ LogicLayer/                   # 纯逻辑层（客户端/服务器共用）
│  │  │  ├─ FixInt/                    # VInt、VInt3、VFactor、查表、数学
│  │  │  ├─ BattleWorld/               # WorldManager、BattleWorld、HeroLogic、RoundLogicCtrl
│  │  │  ├─ SkillSystem/               # Skill、Buff、Bullet
│  │  │  ├─ Action/                    # MoveToAction、ActionManager
│  │  │  ├─ LogicTimer/                # 基于逻辑帧的定时器
│  │  │  ├─ Calculate/                 # BattleRule 伤害/目标选择
│  │  │  ├─ Config/                    # ConfigCenter、LogicRandom、LogicFrameAsyncConfig
│  │  │  └─ Base/                      # LogicBehaviour、LogicObject、RenderObject
│  │  ├─ RenderLayer/                  # 表现层
│  │  │  ├─ Hero/                      # HeroRender、RenderHDComponent
│  │  │  ├─ SkillSystem/               # BuffTextItem、BuffIconItem、SkillEffect、BulletRender
│  │  │  └─ World/                     # RenderWorldNodes（场景节点引用）
│  │  ├─ NetMoudel/                    # 网络层
│  │  │  ├─ ClientNetModel/            # NetClient、MsgCenter、NetEventCenter、PacketCodec、Handler
│  │  │  └─ Msg/                       # protobuf 生成的消息类
│  │  ├─ Window/                       # Start/SelectHero/Round/Skill/BattleResult 窗口
│  │  ├─ Manager/                      # ResourceMgr
│  │  └─ Tools/                        # Singleton、SingletonMono、Debuger
│  ├─ Resources/
│  │  ├─ Config/Hero.json              # 客户端英雄配置
│  │  ├─ Skill/*.asset                 # 技能 ScriptableObject
│  │  ├─ Buff/*.asset                  # Buff ScriptableObject
│  │  ├─ Prefabs/Hero/                 # 英雄预制体
│  │  ├─ Prefabs/HUD/                  # 血条、飘字、Buff 图标
│  │  └─ Prefabs/SkillEffect/          # 技能/子弹特效
│  ├─ FineArts/                        # 美术资源
│  └─ Plugins/                         # Protobuf、Excel、Newtonsoft 等 DLL
├─ Proto/
│  ├─ proto/                           # .proto 源文件
│  ├─ csharp/                          # protoc 生成结果
│  └─ protoc.exe
├─ architecture.png                    # 架构图
├─ README.md
└─ ProjectSettings/

CardsRPGGameServer/                    # 服务器工程（独立目录）
├─ Program.cs                          # 入口：网络模式 / --battle 本地模拟
├─ NetMoudel/
│  ├─ SocketManager.cs                 # 监听、Accept、心跳、广播
│  ├─ ClientSocket.cs                  # 单连接：接收/发送/战斗结果存储
│  ├─ MsgHandler.cs                    # 粘包/分包
│  ├─ MsgCenter.cs / NetEventCenter.cs # 消息路由 / 事件中心
│  ├─ PacketCodec.cs / MsgCodec.cs     # 包头 / protobuf
│  ├─ MsgId.cs
│  └─ Msg/                             # protobuf 消息类 + Handler + BattleService
├─ LogicLayer/                         # 与客户端共用的战斗逻辑（条件编译）
│  └─ Config/                          # Hero.json、skillConfig.json、BuffConfig.json
└─ CardsRPGGameServer.csproj
```

---

## 6. 总体架构

![架构图](architecture.png)

### 6.1 三层划分

| 层 | 客户端 | 服务器 | 职责 |
|---|---|---|---|
| **表现层** | `Window` + `RenderLayer` | 无 | UI、动画、特效、HUD、输入 |
| **逻辑层** | `LogicLayer` | `LogicLayer` | 战斗推进、技能/Buff、伤害、胜负 |
| **网络层** | `NetMoudel` | `NetMoudel` | 连接、编解码、消息分发 |

### 6.2 客户端 / 服务器共用逻辑（双端拷贝）

战斗逻辑在客户端和服务器各有一份代码拷贝，通过条件编译区分两端：

```csharp
#if CLIENT_LOGIC
using UnityEngine;
#endif
```

- 客户端定义 `CLIENT_LOGIC` 与 `RENDER_LOGIC`，逻辑层可以创建 `HeroRender`、播放动画、生成特效。
- 服务器不定义 `CLIENT_LOGIC`，同一份逻辑代码不依赖 Unity，可直接在 .NET 控制台运行。
- 客户端和服务器都通过 `WorldManager.CreateWorld(...)` 创建 `BattleWorld`，用相同的英雄数据与 `BattleSeed` 初始化 `LogicRandom`，因此同一场战斗的逻辑演进一致。

> 注意：两份逻辑层拷贝需要手动同步；修改战斗规则、Buff、技能时，请同时更新客户端与服务器对应文件。

### 6.3 一次战斗的完整时序

```
客户端                                服务器
  │  StartBattleRequest(1003)          │
  │  { SelfHeroIDList[], SeatID[] }    │
  │ ─────────────────────────────────► │
  │                                    │ 校验阵容、复制 HeroData
  │                                    │ 生成 BattleID / BattleSeed(1~100)
  │  StartBattleResponse(1004)         │
  │  { SelfHeroList, EnemyHeroList,    │
  │    BattleID, BattleSeed }          │
  │ ◄───────────────────────────────── │
  │                                    │
  │ 本地 BattleWorld（同 seed）         │ 后台线程 BattleService.RunBattle
  │ 回合/技能/Buff/结算                 │ 同一套逻辑推进到结束
  │                                    │ 胜负写入 ClientSocket
  │  BattleResultRequest(1005)         │
  │  { BattleID }                      │
  │ ─────────────────────────────────► │
  │                                    │ 等待战斗结束（最多 10s）
  │  BattleResultResponse(1006)        │
  │  { BattleID, IsWin }               │
  │ ◄───────────────────────────────── │
  │ 弹出胜利/失败                       │
```

---

## 7. 战斗系统

### 7.1 帧驱动

客户端由 `GameMain.Update()` 每帧调用：

```csharp
WorldManager.OnUpdata();
  └─ BattleWorld.OnUpdata()
       └─ while (logicFrameRuntime > nextLogicFrameTime)
            OnLogicFrameUpdate();
```

- 逻辑帧间隔：`LogicFrameAsyncConfig.logicFrameInterval = 0.066f`（约 15 帧/秒）。
- 客户端用 `Time.deltaTime` 累加，保证逻辑帧与渲染帧解耦；渲染层用 `BattleWorld.datleTime` 做位置插值。
- 服务器循环每次调用 `WorldManager.OnUpdata()` 直接推进一帧（无 `Time.deltaTime`）。

每逻辑帧依次更新：

```
HeroLogicCtrl → RoundLogicCtrl → ActionManager → LogicTimerManager → BulletManager → BuffManager
```

### 7.2 定点数与确定性

- `VInt`：`FIX_MULTIPLE = 1024`，内部用 `long` 保存放大后的整数，提供 `+ - * /`、比较、`Lerp` 等运算。
- `VInt3`：`Precision = 1000`，用于逻辑位置、移动、子弹飞行。
- 战斗逻辑中不使用 `float` 参与判定（渲染层才转 `RawFloat`/`vec3`）。
- 随机数统一走 `LogicRandom`：

```csharp
LogicRandom.Instance.Initialize(BattleSeed);
LogicRandom.Instance.Random(min, max);
```

- 服务器生成的 `BattleSeed` 范围为 **1~100**，客户端从 `StartBattleResponse` 中拿到同一个种子。

> 说明：当前 Demo 的战斗是**自动演算**（玩家只在开局选英雄），因此没有输入帧广播、帧哈希和回放；定位是「确定性战斗内核 + 服务器结果校验」，不是完整的 lockstep 帧同步。

### 7.3 回合与行动

`RoundLogicCtrl`：

1. `OnCreate`：创建 2000ms 定时器，进入第一回合。
2. `StartNextRound`：
   - `roundID++`，通知 `RoundWindow`；
   - 所有英雄 `BeginRound(roundID)`（Buff 回合开始处理）；
   - `BattleWorld.GetHeroActionSort()` 按 `Agl`（敏捷）从高到低生成行动队列；
   - `StartHeroNextAttack()`。
3. `StartHeroNextAttack`：
   - 检查双方是否全灭；
   - 队列为空 → `RoundEnd()` → 下一回合；
   - 否则出队一个英雄，订阅 `OnActionEndCallBack += HeroActionEnd`，调用 `BeginAction()`。
4. `HeroActionEnd` → 继续下一个英雄。
5. `RoundEnd`：英雄 `EndRound()`（Buff 回合结束、持续时间递减），打印战况。

### 7.4 英雄行动与技能选择

`HeroLogic.BeginAction()`：

- 死亡或被控制（`IsBeControl()`）→ 直接 `EndAction()`。
- 判断怒气：
  - `Rage >= MaxRage`：清空怒气，释放**大招**（`skillidArr[1]`，`isNormal = true`）；
  - 否则：增加 `atkRange` 怒气，释放**普攻**（`skillidArr[0]`，`isNormal = false`）。
- `SkillManager.ReleaseSkill(skillID, owner, isNormal)`。

`Skill` 生命周期：

```
ReleaseSkill
  ├─ SkillShakeBefore（前摇）
  ├─ PlaySkillAnima（动画；普攻额外显示 SkillWindow）
  ├─ 按 SkillType 分支：
  │    MoveToAttack / MoveToEnemyCenter / MoveToCenter → MoveToAction → SkillTriggle
  │    Chant → LogicTimer(skillShakeAfterTimems) → SkillTriggle
  │    Buttlistic → LogicTimer(skillShakeBeforeTimems) → CreateBullet → 命中后 SkillTriggle
  ├─ SkillTriggle
  │    ├─ CasuseDamage()：按 SkillAttcakType 选目标，BattleRule 算伤害
  │    ├─ CreateSkillEffect()：客户端生成命中/技能特效
  │    ├─ AdditionBuff()：给目标添加 Buff
  │    ├─ SkillShakeAfter（后摇）
  │    └─ MoveToSeat()（位移/吟唱/弹道结束后回座位）
  └─ SkillEnd → HeroLogic.EndAction
```

### 7.5 技能配置

`SkillConfig`（客户端 ScriptableObject / 服务器 JSON）关键字段：

| 字段 | 说明 |
|---|---|
| `skillID` / `skillName` | 技能 id / 名称 |
| `needRageValue` | 释放所需怒气（预留） |
| `skillShakeBeforeTimems` | 前摇毫秒 |
| `skillDurationTimems` | 技能持续时间 |
| `skillShakeAfterTimems` | 后摇毫秒 |
| `skillType` | `MoveToAttack` / `MoveToEnemyCenter` / `MoveToCenter` / `Chant` / `Buttlistic` |
| `targetType` | `None` / `Teamate`（友方） / `Enemy`（敌方） |
| `skillAttcakType` | `Singleton` / `AllHero` / `BackRowHero` / `FrontRowHero` / `SamColumHero` |
| `damageType` | `None` / `NormalAtk` / `RealAtk` / `AttackPrecentAtk` / `HPPrecentAtk` |
| `damagePrecent` | 伤害百分比 |
| `addBuffs` | 命中后添加的 Buff id 数组 |
| `buttle` / `skillAnim` / `skillEffect` / `skillHitEffect` | 表现资源 |

### 7.6 伤害与目标选择

`BattleRule.CalculateDamageByDamageType`：

| 伤害类型 | 公式 |
|---|---|
| `NormalAtk` | `real = Atk - Atk * (Def / (Atk + Def))` |
| `RealAtk` | `real = Atk`（真实伤害） |
| `AttackPrecentAtk` | `total = Atk * pct%`；`real = total - total * Def/(Atk+Def)` |
| `HPPrecentAtk` | `total = MaxHP * pct%`；`real = total - total * Def/(Atk+Def)` |

Buff 伤害使用 `CalculateDamageByBuffDamageType`，规则相同，只是倍率来自 `BuffConfig.damgePrecentage`。

目标选择：

- `GetNormalAttackTarget`：优先攻击前排 0 号位，再按座位顺序找存活目标。
- `GetHeroListBySkillAttackType`：单体、全体、后排、前排、同列；后排/前排全灭时自动切换另一排。
- 座位映射通过 `GetAttackSeatArr(seatID)` 完成。

### 7.7 胜负判定与服务器校验

客户端：

- `RoundLogicCtrl.CheakBattleIsOver()` 检测 `Self`/`Enemy` 是否全灭；
- 全灭时 `BattleWorld.BattleEnd()`，并发送 `BattleResultRequest`（携带 `BattleID`）；
- `RoundWindow.OnBattleResultResponse` 收到 `IsWin` 后设置 `IsBattleEnd = true`，`BattleResultWindow.SetResult(isWin)`。

服务器：

- `BattleService.RunBattle` 循环 `WorldManager.OnUpdata()` 直到 `IsBattleEnd` 或达到 `MaxBattleFrames`；
- `selfAllDead` / `enemyAllDead` → `isWin = enemyAllDead && !selfAllDead`；
- 结果写入 `ClientSocket`，等待 `BattleResultRequest` 查询。

### 7.8 调试与观战

- `BattleWorld.ChangeGameQuickenMultiple()`：x1/x2/x3 切换。
- `BattleWorld.GamePuase()`：`Time.timeScale = 0` 暂停。
- `RoundWindow` 实时显示逻辑帧号与回合数。
- 服务器 `--trace` 输出 `[SKILL] frame=...` / `[BUFF] frame=...` 时间线；`BattleLogger` 在每回合结束打印双方 HP/存活/Buff，便于和客户端日志逐行对比。

---

## 8. Buff 系统

Buff 由 `BuffConfig` 配置驱动，`BuffLogic` 负责生命周期与触发，`BuffManager` 负责统一帧更新与销毁，`HeroLogic` 保存 Buff 列表并提供叠层/控制/属性加成接口。

### 8.1 配置（BuffConfig）

| 字段 | 说明 |
|---|---|
| `BuffID` / `BuffName` | Buff id / 名称 |
| `BuffIcon` | 图标（客户端 Sprite，JSON 忽略） |
| `maxStackingNum` | 最大叠层数；0 表示不限制/不叠层（按逻辑分支） |
| `buffDurationTimeMS` | 持续时间（毫秒，实时型） |
| `buffDurationRound` | 持续回合数 |
| `buffTriggleIntervalMS` | 触发间隔（毫秒） |
| `buffTriggleProbability` | 触发概率（0~100） |
| `buffType` | `DamageBuff` / `Buff` / `Debuff` / `Control` |
| `buffState` | `PercentageReduceDamage` / `DamageDeeping` / `HPRecoveryIncrease` / `HPRecoveryReduce` / `Durn` / `Purify` / `Forzen` / `AtkAdd` / `DefAdd` |
| `buffTriggleType` | `OneDamage_RealTime` / `MultisegmentDamage_RealTime` / `Damage_RoundStart` / `Damage_RoundEnd` |
| `buffDamageType` | `None` / `NormalAtk` / `RealAtk` / `AttackPrecentAtk` / `HPPrecentAtk` |
| `damgePrecentage` | 伤害百分比 |
| `buffEffect` | 特效预制体名 |
| `buffDes` | 描述 |

> 当前完整实现的是**实时伤害**（一次性/多段）与**回合结束伤害**；`Damage_RoundStart` 在枚举和配置中保留，触发逻辑目前为空，后续可补。

### 8.2 生命周期

```
BuffManager.CreateBuff(buffID, owner, attacker)
  └─ new BuffLogic(...)
       └─ OnCreate()
            ├─ 读取 BuffConfig
            └─ 回合开始/结束型 → AddBuffAndEffect()
                 ├─ 触发概率判定（LogicRandom）
                 ├─ 创建/复用特效（BuffRender）
                 ├─ 已存在同 ID → RefreshBuffDurationRound()
                 ├─ Control 型 → StopAnima
                 └─ HeroLogic.AddBuff(this)
                      ├─ 叠层检查（maxStackingNum）
                      ├─ AtkAdd / DefAdd → 增加 AddAtk / AddDef
                      └─ 加入 buffLogics + 添加 Buff 图标

BuffManager.OnLogicFrameUpdate()
  ├─ 每个 Buff.OnLogicFrameUpdate()
  │    ├─ 实时型：累计 buffDaleyTime / buffRealTime
  │    │    ├─ 到间隔 → BuffTriggle()（伤害/触发）
  │    │    └─ 到持续时间 → Death
  │    └─ 回合型：等待 BeginRound/EndRound
  └─ 收集 Death → BuffLogic.OnDestroy()
       └─ BuffManager.DestroyBuff()
            └─ HeroLogic.RemoverBuff()
                 ├─ 扣除 AddAtk / AddDef
                 ├─ 移除 Buff 图标
                 └─ 从 buffLogics 移除

HeroLogic.BeginRound / EndRound
  ├─ BeginRound：每个 Buff.BeginRound()
  └─ EndRound：每个 Buff.EndRound()
       ├─ Damage_RoundEnd → BuffTriggle()
       └─ 持续回合数递减，到期 → Death
```

### 8.3 触发方式

| 触发类型 | 实现位置 | 说明 |
|---|---|---|
| `OneDamage_RealTime` | `BuffLogic.OnLogicFrameUpdate` | 一次性伤害；无延迟/间隔时立即触发，否则按 `buffTriggleIntervalMS` 触发 |
| `MultisegmentDamage_RealTime` | `BuffLogic.OnLogicFrameUpdate` | 按间隔多段伤害，持续时间到后移除 |
| `Damage_RoundStart` | 预留 | 配置和枚举已支持，触发逻辑待补 |
| `Damage_RoundEnd` | `BuffLogic.EndRound` | 回合结束时触发一次伤害 |

### 8.4 叠层、刷新与控制

- **叠层**：`HeroLogic.AddBuff` 统计同 ID 数量，超过 `maxStackingNum` 时拒绝；`GetBuffCountByID` 用于查询。
- **刷新**：`RefreshBuffDurationRound` 把存活回合计数清零，用于重复施加同 ID Buff。
- **属性加成**：`AtkAdd` / `DefAdd` 通过 `BattleRule.CalculateAddAtk/AddDef` 按百分比修改 `AddAtk`/`AddDef`，移除时反向扣除。
- **控制**：`HeroLogic.IsBeControl()` 检查是否存在 `buffType == Control` 的 Buff；被控制英雄跳过本次行动。
- **死亡清理**：`HeroLogic.HeroDeath()` 调用 `ClearBuff()`，把所有 Buff 标记为 Death，由 `BuffManager` 统一销毁。

### 8.5 表现层

- **Buff 图标**：`RenderHDComponent.AddBuffIcon` / `RemoverBuffIcon`，挂在血条旁。
- **Buff 飘字**：`HeroRender.Update_HUD` 在受击/受治疗时生成 `BuffTextItem`，调用 `PlayBuffTextItemAnim`。
- **Buff 特效**：`BuffLogic.AddBuffAndEffect` 通过 `buffEffect` 加载 `BuffRender` 并绑定到施法者。
- **控制动画**：`SetAnimState(StopAnima/RePlayAnima)` 暂停/恢复 Animator。

---

## 9. 网络系统

### 9.1 包格式

所有消息统一为：

```
+----------------+----------------+----------------------+
| MsgId (4 byte) | Length (4 byte)| Body (Length byte)   |
+----------------+----------------+----------------------+
```

- 整数统一 **Little-Endian**。
- `Body` 为 protobuf 序列化后的字节。
- 心跳 `MsgId = 0`，包体为空，服务器原样回发。
- 单包体上限 `8 MB`，非法长度直接断开。

### 9.2 协议表

| MsgId | 消息 | 方向 | 字段 |
|---|---|---|---|
| `0` | Heartbeat | 双向 | 空包体 |
| `1001` | `Hello` | 双向 | `int ID` |
| `1002` | `LoginRequest` | C→S / S→C | `int requsetcode`、`int resultcode`（沿用同一消息类型） |
| `1003` | `StartBattleRequest` | C→S | `repeated int32 SelfHeroIDList`、`repeated int32 SeatID`（等长） |
| `1004` | `StartBattleResponse`（类名 `StartBattleRespones`） | S→C | `repeated HeroDataPB SelfHeroList`、`EnemyHeroList`、`int BattleID`、`int BattleSeed` |
| `1005` | `BattleResultRequest` | C→S | `int BattleID` |
| `1006` | `BattleResultResponse` | S→C | `int BattleID`、`bool IsWin` |

`HeroDataPB` 字段：

```
int id, int SeatID, string name, int type,
repeated int32 SkillIDArr,
int hp, int atk, int def, int agl,
int atkRannge, int takeDamageRange, int maxRage
```

> 注：`requsetcode`、`StartBattleRespones`、`AtkRannge` 为 proto 中的历史拼写，生成类名与字段名保持一致。

### 9.3 客户端链路

```
GameMain.ConnectNet()
  └─ NetClient.Connect(host, port)
       ├─ ReceiveLoopAsync
       │    └─ AppendAndParse（粘包/分包）
       │         └─ SynchronizationContext.Post（切回 Unity 主线程）
       │              └─ MsgCenter.Dispatch(packet)
       │                   └─ Handler.MsgHandler
       │                        └─ NetEventCenter.Trigger
       │                             └─ Window / RoundLogicCtrl 回调
       ├─ SendLoopAsync（ConcurrentQueue + 单发送循环）
       ├─ HeartbeatLoopAsync（10s 发一次 0 号包）
       └─ HeartbeatWatchAsync（30s 未收包断开，1s 检查一次）
```

特点：

- `NetClient` 在构造时捕获 `SynchronizationContext`，网络回调自动切回 Unity 主线程，业务层可直接操作 `gameObject`/UI。
- 发送线程安全：任意线程 `Send` 只入队，由单一发送循环按顺序写 socket。
- 断线/异常会触发 `OnDisconnected`/`OnError`。

### 9.4 服务器链路

```
SocketManager.Initialize(port)
  ├─ AcceptLoopAsync
  │    └─ new ClientSocket(socket)
  │         ├─ clients[address] = client
  │         ├─ ClientConnected 事件
  │         └─ ReceiveLoopAsync
  │              └─ MsgHandler.OnReceive（粘包/分包）
  │                   └─ SocketManager.Dispatch(client, id, body)
  │                        ├─ id == 0 → 心跳回发 + MarkReceive
  │                        └─ MsgCenter.Dispatch(new NetPacket(...))
  │                             └─ HandlerBase.MsgHandler
  │                                  └─ NetEventCenter.Trigger / 业务处理
  └─ HeartbeatLoopAsync（每秒扫描，30s 空闲断开）
```

- `SocketManager.Clients` 使用 `ConcurrentDictionary<string, ClientSocket>`，key 为 `IP:Port`。
- `HandleClientClosed` 使用 `TryRemove(KeyValuePair)`，避免旧连接误删新连接。
- `ClientSocket.Send` 通过 `SemaphoreSlim` 串行化，避免多线程写包交错。

### 9.5 线程模型

| 位置 | 线程 |
|---|---|
| 客户端接收/发送/心跳 | 线程池（`Task`） |
| 客户端业务回调 | Unity 主线程（`SynchronizationContext.Post`） |
| 服务器 Accept/Receive | 线程池 |
| 服务器消息分发/Handler | 接收线程 |
| 服务器战斗演算 | `ClientSocket.BeginBattle` 内部 `Task.Run` 后台线程 |
| 多场战斗 | `BattleService` 静态锁串行化（当前只支持单场同时演算） |

### 9.6 心跳与异常

- 心跳协议号 `0`，服务器收到后刷新活跃时间并原样回发。
- 服务器：`HeartbeatTimeoutMs = 30000`，`HeartbeatCheckIntervalMs = 1000`。
- 客户端：`HeartbeatIntervalMs = 10000`，`HeartbeatTimeoutMs = 30000`。
- 服务器对每条消息做 try/catch；客户端 `MsgCenter`/`NetEventCenter` 也会捕获回调异常，避免单条坏消息打断循环。

### 9.7 协议生成

- 源文件：`Proto/proto/*.proto`
- 生成命令见 [4.6](#46-重新生成-protobuf-代码)
- 生成结果：`Proto/csharp/*.cs`
- 同步到客户端 `Assets/Scripts/NetMoudel/Msg/` 与服务器 `NetMoudel/Msg/`

---

## 10. 配置与数据

### 10.1 英雄配置（HeroData）

`HeroData` 字段：

| 字段 | 说明 |
|---|---|
| `id` | 英雄 id |
| `seatID` | 座位 0~4 |
| `name` | 名称 |
| `type` | 类型（配置用） |
| `skillidArr` | 技能 id 数组 `[普攻, 大招]` |
| `hp` / `atk` / `def` / `agl` | 生命/攻击/防御/敏捷 |
| `atkRange` | 每次行动获得的怒气 |
| `takeDamageRange` | 受击获得的怒气 |
| `maxRage` | 最大怒气 |

客户端：`Assets/Resources/Config/Hero.json`。
服务器：`LogicLayer/Config/Hero.json`（启动时加载并做数值字符串归一化）。

### 10.2 技能/Buff 配置

- 客户端：`Resources/Skill/<skillID>.asset`、`Resources/Buff/<buffID>.asset`（ScriptableObject，可在 Inspector 编辑）。
- 服务器：`LogicLayer/Config/skillConfig.json`、`BuffConfig.json`（由 Unity 侧导出）。
- 两端通过 `SkillConfigContent.GetSkillConfig/GetBuffConfig` 读取，内部用 `#if CLIENT_LOGIC` 区分资源加载方式。

### 10.3 战斗数据快照

`SelectHeroWindow` 收到 `StartBattleResponse` 后，会把双方阵容、`BattleID`、`BattleSeed` 写入：

```
Application.persistentDataPath/Data/BattleDataMoudelKey.json
```

用于重开/回放扩展（当前 `BattleResultWindow` 只做了读取示例）。

---

## 11. 性能与验证

测试环境：Windows / .NET 5 / Unity Editor。

| 指标 | 数值（参考） |
|---|---|
| 阵容 | 5v5 |
| 英雄/技能/Buff 配置 | 10 英雄 / 20 技能 / 7 Buff |
| 单场逻辑帧数 | 约 1600 帧（视阵容/随机浮动） |
| 单场本地模拟耗时 | 约 10ms（`--battle`，全速） |
| 协议冒烟测试 | `StartBattleRequest` → 1004（5+5 英雄，BattleID/Seed）→ 1005 → 1006（`IsWin`） |

服务器压测命令：

```bash
dotnet run -- --battle --repeat 200 --quiet
```

输出包含：总场次、未结束场次、总帧数、平均帧数、总耗时、平均每场/每帧耗时、吞吐、GC 分配。

---

## 12. 已知限制与后续计划

### 当前限制

- **不是完整的网络帧同步**：战斗为自动演算，没有输入帧广播、帧哈希校验、回放、断线重连/追帧；定位是「确定性战斗内核 + 服务器结果校验」。
- **单场战斗**：`WorldManager` / `LogicRandom` 为全局单例，`BattleService` 用锁串行化，同一时间只跑一场；没有房间/匹配。
- **敌方阵容固定**：服务器默认使用 `501~505`，暂不支持 PvP/自定义敌方阵容。
- **无账号与持久化**：登录为 Demo 级校验，没有 Token、数据库、排行榜。
- **WebGL 不可用**：客户端使用 `TcpClient/NetworkStream`，WebGL 需改用 WebSocket。
- **双端逻辑拷贝**：客户端/服务器逻辑层是两份代码，修改时需要手动同步两端。
- **协议命名**：部分 proto 字段为历史拼写（`requsetcode`、`StartBattleRespones`、`AtkRannge`），生成类名与之保持一致。

### 后续可以补

1. 输入帧采集与广播（即使自动战斗，也可支持手动技能/道具）。
2. 帧哈希对比与不同步日志、战斗 replay。
3. 房间管理器 + 多场并发战斗。
4. 断线重连、战斗状态恢复。
5. 账号/Token、战斗记录持久化。
6. 客户端 WebGL/移动端适配与资源热更。

---

## 13. 关键文件索引

| 功能 | 客户端 | 服务器 |
|---|---|---|
| 入口 | `Assets/Scripts/GameMain.cs` | `Program.cs` |
| 战斗世界 | `LogicLayer/BattleWorld/World/BattleWorld.cs` | `LogicLayer/BattleWorld/World/BattleWorld.cs` |
| 世界管理 | `LogicLayer/BattleWorld/World/WorldManager.cs` | 同左 |
| 英雄 | `LogicLayer/BattleWorld/Hero/HeroLogic.cs` | 同左 |
| 回合 | `LogicLayer/BattleWorld/LogicCrtl/RoundLogicCtrl.cs` | 同左 |
| 技能 | `LogicLayer/SkillSystem/Skill/Skill.cs` | 同左 |
| Buff | `LogicLayer/SkillSystem/Buff/BuffLogic.cs` | 同左 |
| 伤害规则 | `LogicLayer/Calculate/BattleRule.cs` | 同左 |
| 定点数 | `LogicLayer/FixInt/VInt.cs`、`VInt3.cs` | 同左 |
| 网络客户端 | `NetMoudel/ClientNetModel/NetClient.cs` | — |
| 网络服务器 | — | `NetMoudel/SocketManager.cs`、`ClientSocket.cs` |
| 开始战斗 | `Window/SelectHeroWindow.cs` | `NetMoudel/Msg/StartBattleRequestHandler.cs`、`BattleService.cs` |
| 战斗结果 | `Window/RoundWindow.cs`、`BattleResultWindow.cs` | `NetMoudel/Msg/BattleResultRequestHandler.cs` |
| 配置 | `ConfigCenter.cs`、`Resources/Config/Hero.json` | `ServerConfigCenter.cs`、`LogicLayer/Config/*.json` |
| 架构图 | `architecture.png` | — |

---

## 说明

- 本项目用于学习与求职演示；美术、音效等第三方资源版权归原作者所有。
- 如果用于商业项目，请替换为自有资源，并补齐账号、房间、反作弊、持久化等生产能力。
