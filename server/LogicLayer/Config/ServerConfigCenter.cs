#if !CLIENT_LOGIC
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Newtonsoft.Json;

/// <summary>
/// 服务器端配置加载器：
/// 从 LogicLayer/Config 下读取 Hero.json / skillConfig.json / BuffConfig.json，
/// 按 id 提供查询。只在服务器端编译（未定义 CLIENT_LOGIC 时）。
/// </summary>
public static class ServerConfigCenter
{
    private static Dictionary<int, HeroData> mHeroes;
    private static Dictionary<int, SkillConfig> mSkills;
    private static Dictionary<int, BuffConfig> mBuffs;

    private static readonly object mLock = new object();

    /// <summary>一次性加载全部配置，可重复调用。</summary>
    public static void Initialize()
    {
        EnsureHeroes();
        EnsureSkills();
        EnsureBuffs();
    }

    public static HeroData GetHero(int id)
    {
        EnsureHeroes();
        HeroData value;
        return mHeroes.TryGetValue(id, out value) ? value : null;
    }

    public static SkillConfig GetSkill(int id)
    {
        EnsureSkills();
        SkillConfig value;
        return mSkills.TryGetValue(id, out value) ? value : null;
    }

    public static BuffConfig GetBuff(int id)
    {
        EnsureBuffs();
        BuffConfig value;
        return mBuffs.TryGetValue(id, out value) ? value : null;
    }

    public static List<HeroData> GetAllHeroes()
    {
        EnsureHeroes();
        return new List<HeroData>(mHeroes.Values);
    }

    public static List<SkillConfig> GetAllSkills()
    {
        EnsureSkills();
        return new List<SkillConfig>(mSkills.Values);
    }

    public static List<BuffConfig> GetAllBuffs()
    {
        EnsureBuffs();
        return new List<BuffConfig>(mBuffs.Values);
    }

    // ------------------------------------------------------------------ 内部加载

    private static void EnsureHeroes()
    {
        if (mHeroes != null) return;
        lock (mLock)
        {
            if (mHeroes != null) return;
            var dict = new Dictionary<int, HeroData>();
            foreach (var item in LoadList<HeroData>("Hero.json"))
            {
                if (item == null) continue;
                dict[item.id] = item;
            }
            mHeroes = dict;
            Debuger.Log("ServerConfigCenter: heroes = " + mHeroes.Count);
        }
    }

    private static void EnsureSkills()
    {
        if (mSkills != null) return;
        lock (mLock)
        {
            if (mSkills != null) return;
            var dict = new Dictionary<int, SkillConfig>();
            foreach (var item in LoadList<SkillConfig>("skillConfig.json"))
            {
                if (item == null) continue;
                int id = ResolveId(item.skillID, item.name, "skillConfig.json");
                if (id <= 0) continue;
                item.skillID = id;
                dict[id] = item;
            }
            mSkills = dict;
            Debuger.Log("ServerConfigCenter: skills = " + mSkills.Count);
        }
    }

    private static void EnsureBuffs()
    {
        if (mBuffs != null) return;
        lock (mLock)
        {
            if (mBuffs != null) return;
            var dict = new Dictionary<int, BuffConfig>();
            foreach (var item in LoadList<BuffConfig>("BuffConfig.json"))
            {
                if (item == null) continue;
                int id = ResolveId(item.BuffID, item.name, "BuffConfig.json");
                if (id <= 0) continue;
                item.BuffID = id;
                dict[id] = item;
            }
            mBuffs = dict;
            Debuger.Log("ServerConfigCenter: buffs = " + mBuffs.Count);
        }
    }

    /// <summary>id 缺失（例如导出为 0）时尝试用资产名兜底。</summary>
    private static int ResolveId(int id, string assetName, string fileName)
    {
        if (id > 0) return id;

        int parsed;
        if (!string.IsNullOrEmpty(assetName) && int.TryParse(assetName, out parsed) && parsed > 0)
        {
            Debuger.LogError(fileName + " 中 id 为 0，已按资产名兜底为 " + parsed);
            return parsed;
        }

        Debuger.LogError(fileName + " 中存在无效 id，已跳过: " + assetName);
        return 0;
    }

    private static List<T> LoadList<T>(string fileName)
    {
        string path = ResolvePath(fileName);
        string json = File.ReadAllText(path);
        if (typeof(T) == typeof(HeroData))
            json = NormalizeNumericStrings(json);

        var list = JsonConvert.DeserializeObject<List<T>>(json);
        return list ?? new List<T>();
    }

    /// <summary>
    /// Hero.json 里的数值字段是以字符串形式导出的（"hp": "200000"），
    /// Newtonsoft 不能稳定地把带引号的数字转成 int，这里统一去掉这些字段的引号。
    /// </summary>
    private static string NormalizeNumericStrings(string json)
    {
        return Regex.Replace(
            json,
            "\"(id|type|hp|atk|def|agl|atkRange|takeDamageRange|maxRage|seatID)\"\\s*:\\s*\"(-?\\d+)\"",
            m => "\"" + m.Groups[1].Value + "\":" + m.Groups[2].Value);
    }

    /// <summary>在常见运行目录中查找配置文件夹。</summary>
    private static string ResolvePath(string fileName)
    {
        var roots = new List<string>
        {
            AppContext.BaseDirectory,
            Directory.GetCurrentDirectory(),
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..")
        };

        foreach (var root in roots)
        {
            string p = Path.Combine(root, "LogicLayer", "Config", fileName);
            if (File.Exists(p)) return p;
        }

        // 再从当前目录往上找
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir != null)
        {
            string p = Path.Combine(dir.FullName, "LogicLayer", "Config", fileName);
            if (File.Exists(p)) return p;
            dir = dir.Parent;
        }

        throw new FileNotFoundException("找不到配置文件: LogicLayer/Config/" + fileName);
    }
}
#endif