using System.Collections;
using System.Collections.Generic;
using Google.Protobuf;
using UnityEngine;
using UnityEngine.UI;

public class StartWindow : MonoBehaviour
{
    public Button button;

    void OnEnable()
    {
        NetEventCenter.Instance.Register(MsgId.LoginRequest,OnLoginRequest);
    }
    void Start()
    {
        button.onClick.AddListener(OnButtonClick);
    }

    public void OnButtonClick()
    {
        LoginRequest loginRequest = new LoginRequest();
        loginRequest.Requsetcode = 1;
        NetClient.Instance.Send(MsgId.LoginRequest,loginRequest.ToByteArray());
    }
    

    public void OnLoginRequest(NetPacket netPacket)
    {
        LoginRequest msg = MsgCodec.Instance.Deserialize<LoginRequest>(netPacket.Body);
        if(msg.Resultcode != 200)
        {
            Debuger.LogError("登入失败"+msg.Resultcode);
            return;
        }
        gameObject.SetActive(false);
        RenderWorldNodes.Instance.selectWindow.gameObject.SetActive(true);
    }

    void OnDisable()
    {
         NetEventCenter.Instance.Unregister(MsgId.LoginRequest,OnLoginRequest);
    }
}
