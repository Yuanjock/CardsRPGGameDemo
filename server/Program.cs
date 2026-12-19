using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Google.Protobuf;

namespace CardsRPGGameServer
{
    /// <summary>
    /// 服务器入口：
    ///   1. 加载 Hero / Skill / Buff 三张配置表；
    ///   2. 按参数（或默认 5v5）组装双方阵容并创建 BattleWorld；
    ///   3. 按固定逻辑帧驱动战斗，直到分出胜负、达到最大帧数或被 Ctrl+C 中断；
    ///   4. 输出结果并销毁世界；--repeat 可连续跑多场用于压测。
    /// </summary>
    internal static class Program
    {
        private const int MaxSeatCount = 5;

        private sealed class Options
        {
            public List<int> PlayerIds = new List<int> { 101, 102, 103, 104, 105 };
            public List<int> EnemyIds = new List<int> { 501, 502, 503, 504, 505 };
            public int Seed = 3;
            public int IntervalMs;          // 每逻辑帧真实间隔，0 = 全速跑
            public int MaxFrames = 200000;  // 单场最大逻辑帧数（防死循环）
            public int LogEveryFrames;      // 每 N 帧打印一次战况，0 = 不打印
            public int Repeat = 1;          // 连续跑几场（压测）
            public bool Quiet;
            public bool Trace;              // 输出技能/buff 的帧级时间线
            public bool Battle;             // 跑本地战斗模拟（默认是网络监听模式）
            public int Port = 8181;         // 网络监听端口
        }

        private static int Main(string[] args)
        {
            Options options = new Options();
            try
            {
                if (!ParseArgs(args, options))
                    return 0; // --help
            }
            catch (Exception e)
            {
                Console.WriteLine("参数错误: " + e.Message);
                PrintUsage();
                return 1;
            }

            try
            {
                return options.Battle ? RunBattle(options) : RunServer(options);
            }
            catch (Exception e)
            {
                Console.WriteLine("服务器运行异常: " + e);
                return 1;
            }
        }

        private static int RunBattle(Options options)
        {
            if (options.Quiet)
                Debuger.Enabled = false;

            // 批量跑时只输出汇总，避免回合日志影响计时
            if (options.Repeat > 1)
                BattleLogger.Enabled = false;

            BattleLogger.TraceEnabled = options.Trace;

            // 1) 加载配置
            WorldManager.Initialized();

            if (ConfigCenter.heroDatas == null || ConfigCenter.heroDatas.Count == 0)
            {
                Console.WriteLine("配置加载失败：Hero.json 里没有英雄数据");
                return 1;
            }

            Console.WriteLine(string.Format(
                "配置加载完成: heroes={0}, skills={1}, buffs={2}",
                ConfigCenter.heroDatas.Count,
                ServerConfigCenter.GetAllSkills().Count,
                ServerConfigCenter.GetAllBuffs().Count));

            // 2) 组装阵容
            string error;
            List<HeroData> players = BuildHeroList(options.PlayerIds, "玩家", out error);
            if (players == null)
            {
                Console.WriteLine(error);
                return 1;
            }

            List<HeroData> enemies = BuildHeroList(options.EnemyIds, "敌方", out error);
            if (enemies == null)
            {
                Console.WriteLine(error);
                return 1;
            }

            Console.WriteLine("阵容: 玩家 [" + string.Join(",", options.PlayerIds) +
                              "] vs 敌方 [" + string.Join(",", options.EnemyIds) + "]");

            // 3) 连续跑 N 场
            bool canceled = false;
            ConsoleCancelEventHandler cancelHandler = (sender, e) =>
            {
                e.Cancel = true;
                canceled = true;
                Console.WriteLine("收到 Ctrl+C，准备退出...");
            };
            Console.CancelKeyPress += cancelHandler;

            int totalFrames = 0;
            double totalMs = 0;
            int battleCount = 0;
            int notEnded = 0;
            string lastResult = null;
            long allocStart = GC.GetAllocatedBytesForCurrentThread();

            try
            {
                for (int battle = 0; battle < options.Repeat && !canceled; battle++)
                {
                    WorldManager.BattleID = 0;
                    WorldManager.BattleSeed = options.Seed;
                    WorldManager.CreateWorld(players, enemies);
                    BattleWorld world = WorldManager.BattleWorld;
                    if (world == null)
                    {
                        Console.WriteLine("世界创建失败");
                        return 1;
                    }

                    Stopwatch stopwatch = Stopwatch.StartNew();
                    int frames = 0;

                    while (!world.IsBattleEnd && frames < options.MaxFrames && !canceled)
                    {
                        WorldManager.OnUpdata();
                        frames++;

                        if (options.LogEveryFrames > 0 && frames % options.LogEveryFrames == 0)
                        {
                            Console.WriteLine(string.Format(
                                "[frame {0}] round={1} alive(self={2}, enemy={3})",
                                frames,
                                world.roundLogicCtrl != null ? world.roundLogicCtrl.roundID : -1,
                                CountAlive(world.heroLogicCtrl.selfHeroLogicList),
                                CountAlive(world.heroLogicCtrl.enemyHeroLogicList)));
                        }

                        if (options.IntervalMs > 0)
                            Thread.Sleep(options.IntervalMs);
                    }

                    stopwatch.Stop();
                    totalFrames += frames;
                    totalMs += stopwatch.Elapsed.TotalMilliseconds;
                    battleCount++;

                    string result;
                    if (world.IsBattleEnd)
                    {
                        bool selfAllDead = world.heroLogicCtrl.IsAllHeroDeath(HeroTeamType.Self);
                        bool enemyAllDead = world.heroLogicCtrl.IsAllHeroDeath(HeroTeamType.Enemy);

                        if (enemyAllDead && !selfAllDead)
                            result = "玩家胜利";
                        else if (selfAllDead && !enemyAllDead)
                            result = "玩家失败";
                        else
                            result = "双方全灭/平局";
                    }
                    else
                    {
                        result = canceled ? "战斗被中断" : "战斗未结束（达到最大帧数）";
                        notEnded++;
                    }

                    lastResult = result;

                    if (options.Repeat == 1)
                    {
                        Console.WriteLine("----------------------------------------");
                        Console.WriteLine("战斗结束: " + result);
                        Console.WriteLine(string.Format(
                            "统计: frames={0}, rounds={1}, 耗时={2}ms",
                            frames,
                            world.roundLogicCtrl != null ? world.roundLogicCtrl.roundID : 0,
                            stopwatch.ElapsedMilliseconds));
                    }

                    WorldManager.DestoryWorld();
                }
            }
            finally
            {
                Console.CancelKeyPress -= cancelHandler;
            }

            if (options.Repeat > 1)
            {
                long allocBytes = GC.GetAllocatedBytesForCurrentThread() - allocStart;
                Console.WriteLine("----------------------------------------");
                Console.WriteLine(string.Format(
                    "批量: battles={0}, 未结束={1}, 总帧数={2}, 平均帧数={3:0.#}",
                    battleCount,
                    notEnded,
                    totalFrames,
                    battleCount > 0 ? (double)totalFrames / battleCount : 0));
                Console.WriteLine(string.Format(
                    "耗时: 总耗时={0:0.###}ms, 平均每场={1:0.###}ms, 平均每帧={2:0.##}µs",
                    totalMs,
                    battleCount > 0 ? totalMs / battleCount : 0,
                    totalFrames > 0 ? totalMs * 1000.0 / totalFrames : 0));
                Console.WriteLine(string.Format(
                    "吞吐: {0:0} 场/秒, {1:0} 万帧/秒",
                    totalMs > 0 ? battleCount / (totalMs / 1000.0) : 0,
                    totalMs > 0 ? totalFrames / (totalMs * 10.0) : 0));
                Console.WriteLine(string.Format(
                    "分配: 总分配={0:0.#}MB, 平均每场={1:0.#}KB",
                    allocBytes / 1024.0 / 1024.0,
                    battleCount > 0 ? allocBytes / 1024.0 / battleCount : 0));
                Console.WriteLine("最后一场结果: " + lastResult);
            }

            return notEnded == 0 ? 0 : 2;
        }

        /// <summary>服务器模式：注册协议、开始监听，Ctrl+C 退出。</summary>
        private static int RunServer(Options options)
        {
            if (options.Quiet)
                Debuger.Enabled = false;

            // 1) 加载配置（后续客户端请求进战斗时会用到）
            WorldManager.Initialized();

            // 2) 注册消息处理器（消息序列号 → 具体处理器）
            MsgCenter.Instance.Register(new HelloHandler());
            MsgCenter.Instance.Register(new LoginRequestHandler());
            MsgCenter.Instance.Register(new StartBattleRequestHandler());
            MsgCenter.Instance.Register(new StartBattleResponseHandler());
            MsgCenter.Instance.Register(new BattleResultRequestHandler());
            MsgCenter.Instance.Register(new BattleResultResponseHandler());
            Console.WriteLine("已注册消息处理器数: " + MsgCenter.Instance.Count);

            // 3) 订阅消息事件（具体处理器广播后由这里处理）
            NetEventCenter.Instance.Register(MsgId.Hello, OnHelloPacket);
            NetEventCenter.Instance.Register(MsgId.LoginRequest, OnLoginRequest);

            // 4) 开始监听
            bool canceled = false;
            ConsoleCancelEventHandler cancelHandler = (sender, e) =>
            {
                e.Cancel = true;
                canceled = true;
                Console.WriteLine("收到 Ctrl+C，准备退出...");
            };
            Console.CancelKeyPress += cancelHandler;

            try
            {
                SocketManager.Instance.Initialize(options.Port);
                Console.WriteLine("服务器已启动，监听端口 " + options.Port + "，Ctrl+C 退出");

                while (!canceled)
                    Thread.Sleep(200);
            }
            finally
            {
                SocketManager.Instance.Stop();
                Console.CancelKeyPress -= cancelHandler;
            }

            return 0;
        }

        /// <summary>Hello 消息订阅者：把消息包反序列化成 Hello 并原样回发。</summary>
        private static void OnHelloPacket(NetPacket packet)
        {
            Hello hello = packet.Deserialize<Hello>();
            string from = packet.Sender != null ? packet.Sender.Address : "unknown";
            Console.WriteLine("收到 Hello: ID=" + hello.ID + "，来自 " + from);

            Hello response = new Hello { ID = hello.ID };
            packet.Sender?.Send(MsgId.Hello, response.ToByteArray());
        }

        /// <summary>
        /// LoginRequest 订阅者：检查 requsetcode，不等于 1 回 400，等于 1 回 200。
        /// 回包沿用 LoginRequest 消息类型，用 resultcode 字段携带状态码。
        /// </summary>
        private static void OnLoginRequest(NetPacket packet)
        {
            LoginRequest request = packet.Deserialize<LoginRequest>();

            int resultCode = request.Requsetcode == 1 ? 200 : 400;
            LoginRequest response = new LoginRequest { Resultcode = resultCode };

            string from = packet.Sender != null ? packet.Sender.Address : "unknown";
            Console.WriteLine("收到 LoginRequest: requsetcode=" + request.Requsetcode +
                              "，来自 " + from + "，回复 resultcode=" + resultCode);

            packet.Sender?.Send(MsgId.LoginRequest, response.ToByteArray());
        }

        private static List<HeroData> BuildHeroList(List<int> ids, string roleName, out string error)
        {
            error = null;

            if (ids == null || ids.Count == 0)
            {
                error = roleName + "阵容为空";
                return null;
            }

            if (ids.Count > MaxSeatCount)
            {
                error = roleName + "阵容最多 " + MaxSeatCount + " 个英雄";
                return null;
            }

            List<HeroData> list = new List<HeroData>();
            for (int i = 0; i < ids.Count; i++)
            {
                HeroData data = ConfigCenter.GetHeroData(ids[i]);
                if (data == null)
                {
                    error = roleName + "阵容里找不到英雄 id=" + ids[i];
                    return null;
                }

                data.seatID = i;
                list.Add(data);
            }

            return list;
        }

        private static int CountAlive(List<HeroLogic> list)
        {
            int alive = 0;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].logicObjectState != LogicObjectState.Death)
                    alive++;
            }
            return alive;
        }

        // ------------------------------------------------------------------ 参数

        private static bool ParseArgs(string[] args, Options options)
        {
            for (int i = 0; i < args.Length; i++)
            {
                string key = args[i];
                switch (key)
                {
                    case "--help":
                    case "-h":
                        PrintUsage();
                        return false;
                    case "--player":
                        options.PlayerIds = ParseIdList(NextValue(args, ref i, key));
                        break;
                    case "--enemy":
                        options.EnemyIds = ParseIdList(NextValue(args, ref i, key));
                        break;
                    case "--seed":
                        options.Seed = ParseInt(NextValue(args, ref i, key), key);
                        break;
                    case "--interval":
                        options.IntervalMs = ParseInt(NextValue(args, ref i, key), key);
                        break;
                    case "--max-frames":
                        options.MaxFrames = ParseInt(NextValue(args, ref i, key), key);
                        break;
                    case "--log-every":
                        options.LogEveryFrames = ParseInt(NextValue(args, ref i, key), key);
                        break;
                    case "--repeat":
                        options.Repeat = ParseInt(NextValue(args, ref i, key), key);
                        if (options.Repeat < 1)
                            throw new ArgumentException("--repeat 至少为 1");
                        break;
                    case "--quiet":
                        options.Quiet = true;
                        break;
                    case "--trace":
                        options.Trace = true;
                        break;
                    case "--battle":
                        options.Battle = true;
                        break;
                    case "--port":
                        options.Port = ParseInt(NextValue(args, ref i, key), key);
                        if (options.Port <= 0 || options.Port > 65535)
                            throw new ArgumentException("--port 必须在 1~65535 之间");
                        break;
                    default:
                        throw new ArgumentException("未知参数: " + key);
                }
            }

            return true;
        }

        private static string NextValue(string[] args, ref int i, string key)
        {
            if (i + 1 >= args.Length)
                throw new ArgumentException(key + " 缺少参数值");

            i++;
            return args[i];
        }

        private static List<int> ParseIdList(string text)
        {
            List<int> list = new List<int>();
            string[] parts = text.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i].Trim();
                if (part.Length == 0)
                    continue;

                int id;
                if (!int.TryParse(part, out id))
                    throw new ArgumentException("无效的英雄 id: " + part);

                list.Add(id);
            }

            if (list.Count == 0)
                throw new ArgumentException("英雄 id 列表为空");

            return list;
        }

        private static int ParseInt(string text, string key)
        {
            int value;
            if (!int.TryParse(text, out value))
                throw new ArgumentException(key + " 需要整数，收到: " + text);

            if (value < 0)
                throw new ArgumentException(key + " 不能为负数");

            return value;
        }

        private static void PrintUsage()
        {
            Console.WriteLine("用法: CardsRPGGameServer [选项]");
            Console.WriteLine("  --player 101,102,103,104,105   玩家阵容（最多 5 个）");
            Console.WriteLine("  --enemy  501,502,503,504,505   敌方阵容（最多 5 个）");
            Console.WriteLine("  --seed 3                       随机种子");
            Console.WriteLine("  --interval 66                  每逻辑帧真实间隔毫秒（0 = 全速）");
            Console.WriteLine("  --max-frames 200000            单场最大逻辑帧数（防死循环）");
            Console.WriteLine("  --log-every 0                  每 N 帧打印一次战况（0 = 不打印）");
            Console.WriteLine("  --repeat 1                     连续跑几场（压测用，>1 时只输出汇总）");
            Console.WriteLine("  --quiet                        关闭 Debuger 日志");
            Console.WriteLine("  --trace                        输出技能/buff 的帧级时间线");
            Console.WriteLine("  --port 8181                    网络监听端口（默认 8181）");
            Console.WriteLine("  --battle                       跑本地战斗模拟（默认是网络监听模式）");
            Console.WriteLine("  --help                         显示帮助");
        }
    }
}
