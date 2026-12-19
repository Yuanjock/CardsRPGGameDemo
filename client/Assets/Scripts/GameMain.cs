using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Google.Protobuf;
using UnityEditor.PackageManager;
using UnityEngine;

public class GameMain : MonoBehaviour
{

    async void Awake()
    {
        ConnectNet();
        


    }

    void Update()
    {
        WorldManager.OnUpdata();
    }

    public void ConnectNet()
    {
        MsgCenter.Instance.Register(new HelloHandler(MsgId.Hello));
        MsgCenter.Instance.Register(new LoginRequestHandler(MsgId.LoginRequest));
        MsgCenter.Instance.Register(new StartBattleRequestHandler(MsgId.StartBattleRequest));
        MsgCenter.Instance.Register(new StartBattleResponseHandler( MsgId.StartBattleResponse));
        MsgCenter.Instance.Register(new BattleResultRequestHandler( MsgId.BattleResultRequest));
        MsgCenter.Instance.Register(new BattleResultResponseHandler( MsgId.BattleResultResponse));
        NetClient.Instance.Connect("127.0.0.1",8181);
    }
    void OnDestroy()
    {
         MsgCenter.Instance.Clear();
    }

    void OnApplicationQuit()
    {
        WorldManager.DestoryWorld();
        NetClient.Instance.Dispose();
    }
}
