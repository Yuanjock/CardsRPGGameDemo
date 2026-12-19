using System;
using System.Collections;
using System.Collections.Generic;
using Google.Protobuf;
using UnityEngine;

public class BattleWorld
{
    public bool IsBattleEnd;
    public HeroLogicCtrl heroLogicCtrl;
    public RoundLogicCtrl roundLogicCtrl;

    public int quickenMultiple = 1; //战斗加速倍率
    private int MaxQuickenMultiple = 3;

    public bool gamePuase = false;

    private float logicFrameRuntime;
    private float nextLogicFrameTime;

    public static float datleTime;

    private bool IsDispose = false;
    public int BattleID;
    public int BattleSeed;
    public void OnCreate(List<HeroData>playerHeroList,List<HeroData>enemyHeroList,int battleID,int BattleSeed)
    {
        heroLogicCtrl = new HeroLogicCtrl();
        roundLogicCtrl = new RoundLogicCtrl();
        heroLogicCtrl.OnCreate(playerHeroList,enemyHeroList);
        roundLogicCtrl.OnCreate();
        IsBattleEnd = false;
        this.BattleID = battleID;
        this.BattleSeed = BattleSeed;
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
        OnLogicFrameUpdate();
#endif
        if(Input.GetKeyDown(KeyCode.Q))
        {
            SkillManager.Instance.ReleaseSkill(1010,heroLogicCtrl.selfHeroLogicList[0],true);
        }
        if(Input.GetKeyDown(KeyCode.E))
        {
            SkillManager.Instance.ReleaseSkill(1011,heroLogicCtrl.selfHeroLogicList[0],false);
        }

        if(Input.GetKeyDown(KeyCode.A))
        {
            SkillManager.Instance.ReleaseSkill(1041,heroLogicCtrl.selfHeroLogicList[3],false);
        }
        if(Input.GetKeyDown(KeyCode.S))
        {
            SkillManager.Instance.ReleaseSkill(1040,heroLogicCtrl.selfHeroLogicList[3],true);
        }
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
        Time.timeScale = quickenMultiple;
    }

    public void GamePuase()
    {
        gamePuase = !gamePuase;
        Time.timeScale = gamePuase? 0 : quickenMultiple;
    }

    public void BattleEnd()
    {
        IsBattleEnd = true;
        string log = "战斗结束\n";
        foreach(var hero in heroLogicCtrl.allHeroList)
        {
            log+= "heroID"+hero.ID+" hero血量:"+hero.HP+" 是否被控制"+hero.IsBeControl()+"\n";
        }
        Debuger.Log(log);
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
