using System.Collections;
using System.Collections.Generic;
#if CLIENT_LOGIC
using UnityEngine;
#endif

public class AssetPathConfig
{
    public const string PREFABS = "Prefabs/";
    public const string BUFF = PREFABS+"BuffEffect/";

    public const string SKILL_EFFECT = PREFABS+"SkillEffect/";

    public const string HERO = PREFABS + "Hero/";

    public const string HUD = PREFABS+"HUD/";

    public const string SKILL_CONFIG = "Skill/";

    public const string BUFF_CONFIG = "Buff/";

#if CLIENT_LOGIC
#if CLIENT_LOGIC
    public static string DATAPATH = Application.persistentDataPath +"/Data/";
#else
    public static string DATAPATH = System.AppContext.BaseDirectory + "/Data/";
#endif
#else
    public static string DATAPATH = System.AppContext.BaseDirectory + "/Data/";
#endif
}