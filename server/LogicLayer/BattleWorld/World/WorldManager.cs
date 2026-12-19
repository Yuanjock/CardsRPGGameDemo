using System.Collections;
using System.Collections.Generic;
#if CLIENT_LOGIC
using UnityEngine;
#endif

#if CLIENT_LOGIC
public class WorldManager : MonoBehaviour
#else
public class WorldManager
#endif
{
    public static BattleWorld BattleWorld{get;private set;}

    /// <summary>当前战斗 id（网络战斗由服务器生成）。</summary>
    public static int BattleID;

    /// <summary>当前战斗随机种子（网络战斗由服务器在 1~100 内随机生成）。</summary>
    public static int BattleSeed;

    public static void Initialized()
    {
        ConfigCenter.Initialize();
    }

    public static void CreateWorld(List<HeroData>playerHeroList,List<HeroData>enemyHeroList)
    {
        CreateWorld(playerHeroList, enemyHeroList, BattleID, BattleSeed);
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