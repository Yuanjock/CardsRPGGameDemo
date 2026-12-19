using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WorldManager : MonoBehaviour
{
    public static BattleWorld BattleWorld{get;private set;}

    /// <summary>当前战斗 id（服务器下发，用于战斗结果查询）。</summary>
    public static int BattleID;

    /// <summary>当前战斗随机种子（服务器在 1~100 内生成）。</summary>
    public static int BattleSeed;

    public static void Initialized()
    {
        ConfigCenter.Initialize();
    }

    public static void CreateWorld(List<HeroData>playerHeroList,List<HeroData>enemyHeroList,int battleID,int battleSeed)
    {
        BattleID = battleID;
        BattleSeed = battleSeed;

        BattleWorld?.OnDestory();
        BattleWorld = new BattleWorld();
        BattleWorld.OnCreate(playerHeroList,enemyHeroList,battleID,battleSeed);
    }
    
    public static void OnUpdata()
    {
         if(BattleWorld != null)
            BattleWorld.OnUpdata();
    }

    public static void DestoryWorld()
    {
        BattleWorld?.OnDestory();
        BattleWorld = null;
    }
}