using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

public class ConfigCenter
{
    public static List<HeroData> heroDatas{get;private set;}
    public static void Initialize()
    {
        GetHeroConfig();
    }

    public static void GetHeroConfig()
    {
        TextAsset textAsset = ResourceMgr.Instance.LoadAssets<TextAsset>("Config/Hero");
        heroDatas = JsonConvert.DeserializeObject<List<HeroData>>(textAsset.text);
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
