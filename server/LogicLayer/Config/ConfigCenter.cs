using System.Collections;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
#if CLIENT_LOGIC
using UnityEngine;
#endif

public class ConfigCenter
{
    public static List<HeroData> heroDatas{get;private set;}

    public static void Initialize()
    {
        GetHeroConfig();
    }

    public static void GetHeroConfig()
    {
#if CLIENT_LOGIC
        TextAsset textAsset = ResourceMgr.Instance.LoadAssets<TextAsset>("Config/Hero");
        heroDatas = JsonConvert.DeserializeObject<List<HeroData>>(textAsset.text);
#else
        ServerConfigCenter.Initialize();
        heroDatas = ServerConfigCenter.GetAllHeroes();
#endif
        Debuger.Log("heroDatas.Count:"+heroDatas.Count);
    }

    public static HeroData GetHeroData(int id)
    {
        foreach(var item in heroDatas)
        {
            if(item.id == id)
                return item;
        }
        return null;
    }
}