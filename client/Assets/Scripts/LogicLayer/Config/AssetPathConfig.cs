using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AssetPathConfig
{
    public const string PREFABS = "Prefabs/";
    public const string BUFF = PREFABS+"BuffEffect/";

    public const string SKILL_EFFECT = PREFABS+"SkillEffect/";

    public const string HERO = PREFABS + "Hero/";

    public const string HUD = PREFABS+"HUD/";

    public const string SKILL_CONFIG = "Skill/";

    public const string BUFF_CONFIG = "Buff/";

    public static string DATAPATH = Application.persistentDataPath +"/Data/";
}