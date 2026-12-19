using System.Collections;
using System.Collections.Generic;
#if CLIENT_LOGIC
using UnityEngine;
#endif

public class RoundLogicCtrl : ILogicBehaviour
{
    public int roundID{get;private set;}
    public int maxRound{get;private set;}
    private Queue<HeroLogic> mHeroQueue = null;
    private HeroLogicCtrl mHeroLogicCtrl; 
    public void OnCreate()
    {
        mHeroLogicCtrl = WorldManager.BattleWorld.heroLogicCtrl;
#if CLIENT_LOGIC
        RenderWorldNodes.Instance.roundWindow.StartRound(roundID);
#endif
        LogicTimerManager.Instance.CreateTimer(2000,StartNextRound);
    }

    public void StartNextRound()
    {
        roundID++;
#if CLIENT_LOGIC
        RenderWorldNodes.Instance.roundWindow.NextRound(roundID);
#endif
        //回合开始前调用英雄回合开始接口
        foreach(var item in mHeroLogicCtrl.allHeroList)
        {
            item.BeginRound(roundID);
        }
        mHeroQueue = WorldManager.BattleWorld.GetHeroActionSort();
        StartHeroNextAttack();
    }

    public void StartHeroNextAttack()
    {   
        //判断游戏是否结束
        if(CheakBattleIsOver()||WorldManager.BattleWorld.IsBattleEnd)
        {
            return;
        }
        //判断英雄行动是否完成
        if(mHeroQueue.Count == 0)
        {
            RoundEnd();
            StartNextRound();
            return;
        }
        //如果没有完成继续出手
        HeroLogic heroLogic = mHeroQueue.Dequeue();
        heroLogic.OnActionEndCallBack = HeroActionEnd;
        heroLogic.BeginAction();
    }

    public bool CheakBattleIsOver()
    {
        if(mHeroLogicCtrl.IsAllHeroDeath( HeroTeamType.Self ))
        {
            Debuger.Log(" you lose!");
            WorldManager.BattleWorld.BattleEnd();
#if CLIENT_LOGIC
            RenderWorldNodes.Instance.battleResultWindow.SetResult(false);
#endif
            return true;
        }
        if(mHeroLogicCtrl.IsAllHeroDeath( HeroTeamType.Enemy))
        {
            Debuger.Log(" you win!");
            WorldManager.BattleWorld.BattleEnd();
#if CLIENT_LOGIC
            RenderWorldNodes.Instance.battleResultWindow.SetResult(true);
#endif
            return true;
        }
        return false;
    }

    public void HeroActionEnd()
    {
        StartHeroNextAttack();
    }

    public void RoundEnd()
    {
        foreach(var item in mHeroLogicCtrl.allHeroList)
        {
            item.EndRound();
        }
#if !CLIENT_LOGIC
        // 服务器：每回合结束打印双方英雄状态，便于和客户端逐行对比
        BattleLogger.LogRoundEnd(roundID, mHeroLogicCtrl);
#endif
    }


    public void OnLogicFrameUpdate()
    {
        
    }

    public void OnDestroy()
    {
        
    }

    
}