using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class SkillWindow : MonoBehaviour
{
    public Transform SkillTips;
    public Image icon;
    public Text text;

    public void PlayAnim(SkillConfig skillConfig,int heroID)
    {
        text.text = skillConfig.skillName;
        icon.sprite = ResourceMgr.Instance.LoadAssets<Sprite>("Texture/"+heroID);
        SkillTips.localPosition = new Vector3(340,0,0);
        SkillTips.localScale = Vector3.one;
        //从屏幕外移动到屏中心
        SkillTips.DOLocalMoveX(0, 0.1f).OnComplete(() =>
        {
            SkillTips.DOLocalMoveY(10,0.5f).SetLoops(-1,LoopType.Yoyo);
        });
        //移动回去 
        SkillTips.DOLocalMoveX(340, 0.1f).SetDelay(1.5f);
    }
}
