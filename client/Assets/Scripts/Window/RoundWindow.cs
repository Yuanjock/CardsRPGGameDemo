using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Google.Protobuf;
using UnityEngine;
using UnityEngine.UI;

public class RoundWindow : MonoBehaviour
{
    public GameObject roundObj;
    public Text roundText;
    public Text logicFrameText;
    public Text quickenMultipleText;
    public int maxRoundCount = 15;

    void OnEnable()
    {
        NetEventCenter.Instance.Register(MsgId.BattleResultResponse, OnBattleResultResponse);
    }
    public void StartRound(int roundID)
    {
        gameObject.SetActive(true);
        roundObj.SetActive(true);
        roundObj.transform.DOScale(1, 0.4f).SetEase(Ease.InOutQuad).OnComplete(() =>
        {
            roundObj.transform.DOScale(0,0f).SetDelay(0.6f);
        });
        roundText.text = roundID +"/" +maxRoundCount;
    }

    public void NextRound(int roundID)
    {
        roundText.text = roundID +"/" +maxRoundCount;
    }

    public void UpdateLogicFrameID()
    {
        logicFrameText.text ="logicFrame:"+ LogicFrameAsyncConfig.logicFrameID;
    }

    /// <summary>
    /// Update is called every frame, if the MonoBehaviour is enabled.
    /// </summary>
    void Update()
    {
        UpdateLogicFrameID();
    }

    public void OnGameQuickenButtonClick()
    {
        WorldManager.BattleWorld.ChangeGameQuickenMultiple();
        quickenMultipleText.text = "x"+ WorldManager.BattleWorld.quickenMultiple;
    }

    public void OnGamePuase()
    {
        WorldManager.BattleWorld.GamePuase(); 
    }

    
    public void JumpBattleButtonClick()
    {
        BattleResultRequest battleResultRequest = new BattleResultRequest();
        battleResultRequest.BattleID = WorldManager.BattleID;
        NetClient.Instance.Send(MsgId.BattleResultRequest, battleResultRequest.ToByteArray());
    }

    public void OnBattleResultResponse(NetPacket netPacket)
    {
        BattleResultResponse msg = MsgCodec.Instance.Deserialize<BattleResultResponse>(netPacket.Body);
        WorldManager.BattleWorld.IsBattleEnd = true;
        RenderWorldNodes.Instance.battleResultWindow.SetResult(msg.IsWin);
    }
    void OnDisable()
    {
        
        NetEventCenter.Instance.Unregister(MsgId.BattleResultResponse, OnBattleResultResponse);
    }
}
