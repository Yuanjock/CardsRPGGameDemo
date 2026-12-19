using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class RenderHDComponent : MonoBehaviour
{
    private HeroRender mHeroRender;
    public Slider damageHPAnimaSlider;
    public Slider HPSlider;

    public Slider angerSlider;

    public Transform buffParent;

    private List<BuffIconItem> buffIcons = new List<BuffIconItem>();

    public void init(HeroRender heroRender)
    {
        mHeroRender = heroRender;
    }

    public void UpdateHP(float value)
    {
        HPSlider.value = value;
        damageHPAnimaSlider.DOValue(value,0.5f).SetDelay(0.4f);
        if(HPSlider.value <= 0)
            gameObject.SetActive(false);
    }

    public void UpdateAnger(float value)
    {
        angerSlider.value = value;
        angerSlider.gameObject.SetActive(value != 0);
    }

    public void AddBuffIcon(BuffConfig buffConfig)
    {
        BuffIconItem buffIconItem = ResourceMgr.Instance.LoadObj<BuffIconItem>(AssetPathConfig.HUD+"BuffIconItem",buffParent);
        buffIconItem.SetIcon(buffConfig.BuffIcon);
        buffIconItem.transform.localScale = Vector3.one;
        buffIcons.Add(buffIconItem);

    }

    public void RemoverBuffIcon(BuffConfig buffConfig)
    {
        for(int i = buffIcons.Count -1;i>=0;i--)
        {
            if(buffIcons[i].image.sprite==buffConfig.BuffIcon)
            {
                Destroy(buffIcons[i].gameObject);
                buffIcons.Remove(buffIcons[i]);
                break;
            }
        }
    }


}
