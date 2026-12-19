using System;
using System.Collections;
using System.Collections.Generic;
#if CLIENT_LOGIC
using UnityEngine;
#endif

public class BattleWorld
{
    public bool IsBattleEnd;
    public HeroLogicCtrl heroLogicCtrl;
    public RoundLogicCtrl roundLogicCtrl;

    public int quickenMultiple = 1; //战斗加速倍率
    private int MaxQuickenMultiple = 3;

    public bool gamePuase = false;

    /// <summary>本场战斗 id（网络战斗由服务器生成）。</summary>
    public int BattleID;

    /// <summary>本场战斗随机种子（网络战斗由服务器生成，范围 1~100）。</summary>
    public int BattleSeed;

    private float logicFrameRuntime;
    private float nextLogicFrameTime;

    public static float datleTime;

    private bool IsDispose = false;
    public void OnCreate(List<HeroData>playerHeroList,List<HeroData>enemyHeroList,int battleID,int battleSeed)
    {
        heroLogicCtrl = new HeroLogicCtrl();
        roundLogicCtrl = new RoundLogicCtrl();
        heroLogicCtrl.OnCreate(playerHeroList,enemyHeroList);
        roundLogicCtrl.OnCreate();
        IsBattleEnd = false;
        this.BattleID = battleID;
        this.BattleSeed = battleSeed;
        LogicFrameAsyncConfig.logicFrameID = 0;
        LogicRandom.Instance.Initialize(this.BattleSeed);
    }

    public void OnUpdata()
    {
#if CLIENT_LOGIC
        logicFrameRuntime += Time.deltaTime;
        while (logicFrameRuntime > nextLogicFrameTime&& IsBattleEnd != true)
        {

            OnLogicFrameUpdate();
            nextLogicFrameTime += LogicFrameAsyncConfig.logicFrameInterval;
            LogicFrameAsyncConfig.logicFrameID++;
            // Debug.Log("logicFrameID: " + LogicFrameAsyncConfig.logicFrameID);
        }
        //计算缓动比率
        datleTime = (logicFrameRuntime + LogicFrameAsyncConfig.logicFrameInterval - nextLogicFrameTime) / LogicFrameAsyncConfig.logicFrameInterval;
#else
        LogicFrameAsyncConfig.logicFrameID++;
        OnLogicFrameUpdate();
#endif
    }

    public void OnLogicFrameUpdate()
    {
        heroLogicCtrl?.OnLogicFrameUpdate();
        roundLogicCtrl?.OnLogicFrameUpdate();
        ActionManager.Instance?.OnLogicFrameUpdate();
        LogicTimerManager.Instance?.OnLogicFrameUpdate();
        BulletManager.Instance?.OnLogicFrameUpdate();
        BuffManager.Instance?.OnLogicFrameUpdate();
    }

/// <summary>
/// 获取英雄行动顺序
/// </summary>
/// <returns></returns>
    public  Queue<HeroLogic> GetHeroActionSort()
    {
        Queue<HeroLogic> heroQueue = new Queue<HeroLogic>();
        heroLogicCtrl.allHeroList.Sort((x,y)=>{return y.Agl.CompareTo(x.Agl);});
        foreach(var item in heroLogicCtrl.allHeroList)
        {
            heroQueue.Enqueue(item);
        }
        return heroQueue;
    }

    public List<HeroLogic> GetHeroLogicByTeam(HeroLogic attacker,HeroTeamType attackTeam)
    {
        //根据skill攻击的队伍类型返回对应的herolist
        switch(attacker.HeroTeamType)
        {
            case HeroTeamType.Self: 
                return attackTeam ==  HeroTeamType.Self ? heroLogicCtrl.selfHeroLogicList : heroLogicCtrl.enemyHeroLogicList;
            case HeroTeamType.Enemy:
                return attackTeam == HeroTeamType.Self ?  heroLogicCtrl.enemyHeroLogicList: heroLogicCtrl.selfHeroLogicList;
        }
        return null;
    }

    public void ChangeGameQuickenMultiple()
    {
        quickenMultiple++;
        if(quickenMultiple > MaxQuickenMultiple)
            quickenMultiple = 1;
#if CLIENT_LOGIC
        Time.timeScale = quickenMultiple;
#endif
    }

    public void GamePuase()
    {
        gamePuase = !gamePuase;
#if CLIENT_LOGIC
        Time.timeScale = gamePuase? 0 : quickenMultiple;
#endif
    }

    public void BattleEnd()
    {
        IsBattleEnd = true;
#if !CLIENT_LOGIC
        // 服务器：战斗结束时打印最终英雄状态
        BattleLogger.LogBattleEnd(this);
#endif
    }
    public void OnDestory()
    {
        if(IsDispose == true)
            return;
        heroLogicCtrl?.OnDestroy();
        roundLogicCtrl?.OnDestroy();
        ActionManager.Instance?.OnDestroy();
        LogicTimerManager.Instance?.OnDestroy();
        BulletManager.Instance?.OnDispose();
        BuffManager.Instance?.OnDestroy();
        IsDispose = true;
    }
}
