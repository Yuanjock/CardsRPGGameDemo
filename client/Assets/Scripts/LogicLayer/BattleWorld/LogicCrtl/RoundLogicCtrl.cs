using System.Collections;
using System.Collections.Generic;
using Google.Protobuf;
using TMPro;
using UnityEngine;

public class RoundLogicCtrl : ILogicBehaviour
{
    public int roundID { get; private set; }
    public int maxRound { get; private set; }
    private Queue<HeroLogic> mHeroQueue = null;
    private HeroLogicCtrl mHeroLogicCtrl;
    public void OnCreate()
    {
        mHeroLogicCtrl = WorldManager.BattleWorld.heroLogicCtrl;
        RenderWorldNodes.Instance.roundWindow.StartRound(roundID);
        LogicTimerManager.Instance.CreateTimer(2000, StartNextRound);
    }

    public void StartNextRound()
    {
        roundID++;
        RenderWorldNodes.Instance.roundWindow.NextRound(roundID);
        //回合开始前调用英雄回合开始接口
        foreach (var item in mHeroLogicCtrl.allHeroList)
        {
            item.BeginRound(roundID);
        }
        mHeroQueue = WorldManager.BattleWorld.GetHeroActionSort();
        StartHeroNextAttack();
    }

    public void StartHeroNextAttack()
    {
        //判断游戏是否结束
        if (CheakBattleIsOver() || WorldManager.BattleWorld.IsBattleEnd)
        {
            return;
        }
        //判断英雄行动是否完成
        if (mHeroQueue.Count == 0)
        {
            RoundEnd();
            StartNextRound();
            return;
        }
        //如果没有完成继续出手
        HeroLogic heroLogic = mHeroQueue.Dequeue();
        heroLogic.OnActionEndCallBack += HeroActionEnd;
        heroLogic.BeginAction();
    }

    public bool CheakBattleIsOver()
    {
        if (mHeroLogicCtrl.IsAllHeroDeath(HeroTeamType.Self))
        {
            Debuger.Log(" you lose!");
            WorldManager.BattleWorld.BattleEnd();
            BattleResultRequest battleResultRequest = new BattleResultRequest();
            battleResultRequest.BattleID = WorldManager.BattleWorld.BattleID;
            NetClient.Instance.Send(MsgId.BattleResultRequest,battleResultRequest.ToByteArray());
            return true;
        }
        if (mHeroLogicCtrl.IsAllHeroDeath(HeroTeamType.Enemy))
        {
            Debuger.Log(" you win!");
            WorldManager.BattleWorld.BattleEnd();
            BattleResultRequest battleResultRequest = new BattleResultRequest();
            battleResultRequest.BattleID = WorldManager.BattleWorld.BattleID;
            NetClient.Instance.Send(MsgId.BattleResultRequest,battleResultRequest.ToByteArray());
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
        string log = "第" + roundID + "回合结束" + "\n";
        foreach (var item in mHeroLogicCtrl.allHeroList)
        {
            log += "heroID" + item.ID + " hero血量:" + item.HP + " 是否被控制" + item.IsBeControl() + "\n";
            item.EndRound();
        }
        Debuger.Log(log);
    }


    public void OnLogicFrameUpdate()
    {

    }

    public void OnBattleResultResponse(NetPacket netPacket)
    {
        BattleResultResponse msg = MsgCodec.Instance.Deserialize<BattleResultResponse>(netPacket.Body);
        RenderWorldNodes.Instance.battleResultWindow.SetResult(msg.IsWin);
    }

    public void OnDestroy()
    {

    }


}