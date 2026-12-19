using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Google.Protobuf;
using UnityEngine;
using UnityEngine.UI;

public class BattleResultWindow : MonoBehaviour
{
    public Text resultText;
    void OnEnable()
    {
        NetEventCenter.Instance.Register(MsgId.StartBattleResponse, StartBattleResponse);
        NetEventCenter.Instance.Register(MsgId.BattleResultResponse, OnBattleResultResponse);
    }
    public void SetResult(bool isWin)
    {
        gameObject.SetActive(true);
        resultText.text = isWin ? "胜利" : "失败";
    }

    public void OnBackPlayButtonClick()
    {
        gameObject.SetActive(false);
        string json = File.ReadAllText(AssetPathConfig.DATAPATH + BattleDataMoudel.key + ".json");
        var dataMoudel = Newtonsoft.Json.JsonConvert.DeserializeObject<BattleDataMoudel>(json);
        WorldManager.CreateWorld(dataMoudel.playerList, dataMoudel.enemyList, dataMoudel.BattleID, dataMoudel.BattleSeed);
    }

    public void ResetPlayButtonClick()
    {
        string json = File.ReadAllText(AssetPathConfig.DATAPATH + BattleDataMoudel.key + ".json");
        var dataMoudel = Newtonsoft.Json.JsonConvert.DeserializeObject<BattleDataMoudel>(json);
        StartBattleRequest startBattleRequest = new StartBattleRequest();
        for (int i = 0; i < dataMoudel.playerList.Count; i++)
        {
            startBattleRequest.SelfHeroIDList.Add(dataMoudel.playerList[i].id);
            startBattleRequest.SeatID.Add(dataMoudel.playerList[i].seatID);
        }

        NetClient.Instance.Send(MsgId.StartBattleRequest, startBattleRequest.ToByteArray());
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
        SetResult(msg.IsWin);
    }


    public void StartBattleResponse(NetPacket netPacket)
    {
        StartBattleRespones msg = MsgCodec.Instance.Deserialize<StartBattleRespones>(netPacket.Body);
        WorldManager.Initialized();
        List<HeroData> playerHeroList = new List<HeroData>();
        List<HeroData> enemyHeroList = new List<HeroData>();
        for (int i = 0; i < msg.SelfHeroList.Count; i++)
        {
            HeroData data = new HeroData();
            data.id = msg.SelfHeroList[i].Id;
            data.seatID = msg.SelfHeroList[i].SeatID;
            data.name = msg.SelfHeroList[i].Name;
            data.type = msg.SelfHeroList[i].Type;
            data.skillidArr = msg.SelfHeroList[i].SkillIDArr.ToArray<int>();
            data.hp = msg.SelfHeroList[i].Hp;
            data.agl = msg.SelfHeroList[i].Agl;
            data.atk = msg.SelfHeroList[i].Atk;
            data.def = msg.SelfHeroList[i].Def;
            data.atkRange = msg.SelfHeroList[i].AtkRannge;
            data.takeDamageRange = msg.SelfHeroList[i].TakeDamageRange;
            data.maxRage = msg.SelfHeroList[i].MaxRage;
            playerHeroList.Add(data);
        }

        for (int i = 0; i < msg.EnemyHeroList.Count; i++)
        {
            HeroData data = new HeroData();
            data.id = msg.EnemyHeroList[i].Id;
            data.seatID = msg.EnemyHeroList[i].SeatID;
            data.name = msg.EnemyHeroList[i].Name;
            data.type = msg.EnemyHeroList[i].Type;
            data.skillidArr = msg.EnemyHeroList[i].SkillIDArr.ToArray<int>();
            data.hp = msg.EnemyHeroList[i].Hp;
            data.agl = msg.EnemyHeroList[i].Agl;
            data.atk = msg.EnemyHeroList[i].Atk;
            data.def = msg.EnemyHeroList[i].Def;
            data.atkRange = msg.EnemyHeroList[i].AtkRannge;
            data.takeDamageRange = msg.EnemyHeroList[i].TakeDamageRange;
            data.maxRage = msg.EnemyHeroList[i].MaxRage;
            enemyHeroList.Add(data);
        }
#if CLIENT_LOGIC
        BattleDataMoudel battleDataMoudel = new BattleDataMoudel() { playerList = playerHeroList, enemyList = enemyHeroList, BattleSeed = msg.BattleSeed, BattleID = msg.BattleID };
        string json = Newtonsoft.Json.JsonConvert.SerializeObject(battleDataMoudel);
        if (!Directory.Exists(AssetPathConfig.DATAPATH))
        {
            Directory.CreateDirectory(AssetPathConfig.DATAPATH);
        }
        File.WriteAllText(AssetPathConfig.DATAPATH + BattleDataMoudel.key + ".json", json);
        Debuger.Log(AssetPathConfig.DATAPATH);
#endif
        WorldManager.CreateWorld(playerHeroList, enemyHeroList, msg.BattleID, msg.BattleSeed);
        gameObject.SetActive(false);
    }



    void OnDisable()
    {
        NetEventCenter.Instance.Unregister(MsgId.StartBattleResponse, StartBattleResponse);
        NetEventCenter.Instance.Unregister(MsgId.BattleResultResponse, OnBattleResultResponse);
    }

}
