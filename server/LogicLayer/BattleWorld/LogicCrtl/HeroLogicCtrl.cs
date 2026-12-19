using System;
using System.Collections;
using System.Collections.Generic;
#if CLIENT_LOGIC
using UnityEngine;
#endif

public enum HeroTeamType
{
    None,
    Self, //己方
    Enemy,//敌方
}

public class HeroLogicCtrl : ILogicBehaviour
{
    public List<HeroLogic> allHeroList = new List<HeroLogic>();
    public List<HeroLogic> selfHeroLogicList = new List<HeroLogic>();
    public List<HeroLogic> enemyHeroLogicList = new List<HeroLogic>();
    public void OnCreate()
    {

    }

    public void OnCreate(List<HeroData> playerHeroList, List<HeroData> enemyHeroList)
    {
#if CLIENT_LOGIC
        CreatePlayerHeroByList(playerHeroList, selfHeroLogicList, RenderWorldNodes.Instance.playerHero, HeroTeamType.Self);
        CreatePlayerHeroByList(enemyHeroList, enemyHeroLogicList, RenderWorldNodes.Instance.enemyHero, HeroTeamType.Enemy);
#else
        CreatePlayerHeroByList(playerHeroList,selfHeroLogicList,null, HeroTeamType.Self);
        CreatePlayerHeroByList(enemyHeroList,enemyHeroLogicList,null, HeroTeamType.Enemy);
#endif
    }
    /// <summary>
    /// 根据英雄列表创建英雄
    /// </summary>
#if CLIENT_LOGIC
    private void CreatePlayerHeroByList(List<HeroData> HeroList, List<HeroLogic> logicList, List<Transform> parent, HeroTeamType type)
#else
    private void CreatePlayerHeroByList(List<HeroData> HeroList, List<HeroLogic> logicList, object parent, HeroTeamType type)
#endif
    {
        foreach (var item in HeroList)
        {
            HeroLogic heroLogic = new HeroLogic(item, type);
#if CLIENT_LOGIC
            GameObject obj = ResourceMgr.Instance.LoadObj(item.id, parent[item.seatID], true, false, false);
            HeroRender heroRender = obj.GetComponent<HeroRender>();
            heroLogic.SetRenderObj(heroRender);
            heroRender.SetHeroData(item, type);
            heroRender.SetLogicObject(heroLogic);
#endif
            heroLogic.OnCreate();
            logicList.Add(heroLogic);
            allHeroList.Add(heroLogic);

        }
    }

    public bool IsAllHeroDeath(HeroTeamType type)
    {
        List<HeroLogic> list = type == HeroTeamType.Self ? selfHeroLogicList : enemyHeroLogicList;
        foreach(var item in list)
        {
            if(item.logicObjectState == LogicObjectState.Survival)
            {
                return false;
            }
                
        }
        return true;
    }

    public void OnDestroy()
    {
        foreach(var hero in allHeroList)
        {
            hero.OnDestroy();
        }
    }

    public void OnLogicFrameUpdate()
    {
        
    }
}