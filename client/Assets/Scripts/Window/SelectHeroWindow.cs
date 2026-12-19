using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Google.Protobuf;
using UnityEngine;
using UnityEngine.UI;

public class SelectHeroWindow : MonoBehaviour
{
    public Button startButton;
    public GameObject seatObj;
    public Transform[] seatTrans;
    public Camera camera3D;
    public GameObject mSelcetHero;
    public bool isPress;

    void OnEnable()
    {
        NetEventCenter.Instance.Register(MsgId.StartBattleResponse, StartBattleResponse);
    }
    void Start()
    {
        seatObj.SetActive(true);
        for (int i = 0; i < 5; i++)
        {
            GameObject obj = ResourceMgr.Instance.LoadObj(100 + i + 1, seatTrans[i], true, true);
            obj.name = (100 + i + 1).ToString();
        }

        startButton.onClick.AddListener(OnButtonClick);

    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            isPress = true;
            Ray ray = camera3D.ScreenPointToRay(Input.mousePosition);
            RaycastHit raycastHit;
            if (Physics.Raycast(ray, out raycastHit))
            {

                //raycastHit.collider.transform.parent.childCount ==1时直接移动过去 ==2时两个英雄换位
                if (mSelcetHero == null && raycastHit.collider != null && raycastHit.collider.transform.parent.childCount >= 2)
                {
                    mSelcetHero = raycastHit.collider.transform.parent.GetChild(1).gameObject;
                    Debuger.Log("选中英雄" + raycastHit.collider.gameObject.name);
                }
            }
        }
        //如果持续按下就让物体跟随
        if (Input.GetMouseButton(0))
        {
            if (isPress && mSelcetHero != null)
            {
                Vector3 pos = camera3D.ScreenToWorldPoint(Input.mousePosition);
                pos.y = 1;
                pos.z += 12.6f;
                pos.z *= 3;
                mSelcetHero.transform.position = pos;
            }
        }

        if (Input.GetMouseButtonUp(0))
        {
            isPress = false;
            if (mSelcetHero != null)
            {
                for (int i = 0; i < seatTrans.Length; i++)
                {
                    if (Vector3.Distance(mSelcetHero.transform.position, seatTrans[i].position) <= 3)
                    {
                        Transform parent = seatTrans[i];
                        if (parent.childCount >= 2)
                        {
                            Transform gameObject = parent.GetChild(1);
                            gameObject.SetParent(mSelcetHero.transform.parent);
                            gameObject.localPosition = Vector3.zero;
                        }
                        mSelcetHero.transform.SetParent(parent);
                        break;
                    }
                }
                mSelcetHero.transform.localPosition = Vector3.zero;
            }
            mSelcetHero = null;
        }
    }

    void OnDisable()
    {
        NetEventCenter.Instance.Unregister(MsgId.StartBattleResponse, StartBattleResponse);
    }

    public void OnButtonClick()
    {
        StartBattleRequest startBattleRequest = new StartBattleRequest();
        for (int i = 0; i < seatTrans.Length; i++)
        {
            int id = int.Parse(seatTrans[i].GetChild(1).gameObject.name);
            startBattleRequest.SelfHeroIDList.Add(id);
            startBattleRequest.SeatID.Add(i);
        }

        NetClient.Instance.Send(MsgId.StartBattleRequest, startBattleRequest.ToByteArray());
    }

    public void StartBattleResponse(NetPacket netPacket)
    {
        StartBattleRespones msg = MsgCodec.Instance.Deserialize<StartBattleRespones>(netPacket.Body);
        WorldManager.Initialized();
        List<HeroData> playerHeroList = new List<HeroData>();
        List<HeroData> enemyHeroList = new List<HeroData>();
        for(int i = 0;i<msg.SelfHeroList.Count;i++)
        {
            HeroData data = new HeroData();
            data.id = msg.SelfHeroList[i].Id;
            data.seatID = msg.SelfHeroList[i].SeatID;
            data.name = msg.SelfHeroList[i].Name;
            data.type =  msg.SelfHeroList[i].Type;
            data.skillidArr = msg.SelfHeroList[i].SkillIDArr.ToArray<int>();
            data.hp =  msg.SelfHeroList[i].Hp;
            data.agl =  msg.SelfHeroList[i].Agl;
            data.atk =  msg.SelfHeroList[i].Atk;
            data.def =  msg.SelfHeroList[i].Def;
            data.atkRange = msg.SelfHeroList[i].AtkRannge;
            data.takeDamageRange = msg.SelfHeroList[i].TakeDamageRange;
            data.maxRage =  msg.SelfHeroList[i].MaxRage;
            playerHeroList.Add(data);
        }

         for(int i = 0;i<msg.EnemyHeroList.Count;i++)
        {
            HeroData data = new HeroData();
            data.id = msg.EnemyHeroList[i].Id;
            data.seatID = msg.EnemyHeroList[i].SeatID;
            data.name = msg.EnemyHeroList[i].Name;
            data.type =  msg.EnemyHeroList[i].Type;
            data.skillidArr = msg.EnemyHeroList[i].SkillIDArr.ToArray<int>();
            data.hp =  msg.EnemyHeroList[i].Hp;
            data.agl =  msg.EnemyHeroList[i].Agl;
            data.atk =  msg.EnemyHeroList[i].Atk;
            data.def =  msg.EnemyHeroList[i].Def;
            data.atkRange = msg.EnemyHeroList[i].AtkRannge;
            data.takeDamageRange = msg.EnemyHeroList[i].TakeDamageRange;
            data.maxRage =  msg.EnemyHeroList[i].MaxRage;
            enemyHeroList.Add(data);
        }
#if CLIENT_LOGIC
        BattleDataMoudel battleDataMoudel = new BattleDataMoudel() { playerList = playerHeroList, enemyList = enemyHeroList,BattleSeed = msg.BattleSeed,BattleID = msg.BattleID};
        string json = Newtonsoft.Json.JsonConvert.SerializeObject(battleDataMoudel);
        if (!Directory.Exists(AssetPathConfig.DATAPATH))
        {
            Directory.CreateDirectory(AssetPathConfig.DATAPATH);
        }
        File.WriteAllText(AssetPathConfig.DATAPATH + BattleDataMoudel.key + ".json", json);
        Debuger.Log(AssetPathConfig.DATAPATH);
#endif
        WorldManager.CreateWorld(playerHeroList, enemyHeroList,msg.BattleID,msg.BattleSeed);
        seatObj.SetActive(false);
        gameObject.SetActive(false);
    }
}
