using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.PlayerLoop;
using UnityEngine.UI;

public class HeroRender : RenderObject
{
    public HeroData HeroData { get; private set; }
    public HeroTeamType HeroTeamType { get; private set; }
    private Animator mAnimtor;

    private RenderHDComponent renderHDComponent;

    private Transform HUDParent;

    private float buffTextAnimLast;
    public void SetHeroData(HeroData heroData, HeroTeamType heroTeamType)
    {
        HeroData = heroData;
        HeroTeamType = heroTeamType;
        Initialize();
    }
    public override void OnRelease()
    {
        if (renderHDComponent != null)
        {
            Destroy(renderHDComponent.gameObject);
        }
        base.OnRelease();
    }

    public void PlayAnim(string animName)
    {
        mAnimtor.SetTrigger(animName);
    }

    public void SetAnimaState(AnimaState animaState)
    {
        mAnimtor.speed = animaState == AnimaState.StopAnima ? 0 : 1;
    }

    public void Update_HUD(int damage, float hpRateValue, BuffConfig buffConfig = null)
    {
        GameObject objText = ResourceMgr.Instance.LoadGameObject(AssetPathConfig.HUD + (damage > 0 ? "DamageText" : "RestoreHPText"),
        RenderWorldNodes.Instance.HUDCanvas, reScale: true);

        Vector2 pos = World3D2CanvasPos(gameObject.transform.position);
        objText.transform.localPosition = new Vector3(pos.x, pos.y + 40f, 0f);

        objText.GetComponent<Text>().text = (damage > 0 ? "-" : "+") + Mathf.Abs(damage);

        objText.transform.DOLocalMoveY(objText.transform.localPosition.y + 100f, 1f);
        objText.GetComponent<CanvasGroup>().DOFade(0, 0.5f).SetDelay(1.2f);
        Destroy(objText.gameObject, 3f);
        renderHDComponent.UpdateHP(hpRateValue);
        if (buffConfig != null)
        {
            BuffTextItem buffTextItem = ResourceMgr.Instance.LoadObj<BuffTextItem>(AssetPathConfig.HUD + "BuffItemText", RenderWorldNodes.Instance.HUDCanvas);
            buffTextItem.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
            buffTextItem.transform.localScale = Vector3.one;
            if (buffTextAnimLast == 0 || Time.realtimeSinceStartup - buffTextAnimLast >= 0.2f)
            {
                buffTextItem.PlayBuffTextItemAnim(buffConfig);
            }
            else
            {
                LogicTimerManager.Instance.CreateTimer(300, () =>
                {
                    buffTextItem.PlayBuffTextItemAnim(buffConfig);
                });
            }
            buffTextAnimLast = Time.realtimeSinceStartup;
        }
    }

    public void UpdateAnger_HUD(float rate)
    {
        renderHDComponent.UpdateAnger(rate);
    }

    public Vector3 World3D2CanvasPos(Vector3 target)
    {
        Vector2 hpLocalPos;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(RenderWorldNodes.Instance.camera3D, target);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(RenderWorldNodes.Instance.HUDCanvas,
        screen, RenderWorldNodes.Instance.cameraUI, out hpLocalPos);
        return hpLocalPos;
    }

    private void Initialize()
    {
        mAnimtor = gameObject.transform.GetChild(0).GetChild(0).GetComponent<Animator>();
        HUDParent = transform.Find("HUDParent").transform;
        renderHDComponent = ResourceMgr.Instance.LoadObj<RenderHDComponent>(AssetPathConfig.HUD + "HPObject" + HeroTeamType.ToString(), RenderWorldNodes.Instance.HUDCanvas);
        renderHDComponent.init(this);
    }

    public void HeroDeath()
    {
        PlayAnim("Death");
        renderHDComponent.gameObject.SetActive(false);
    }
    /// <summary>
    /// 添加bufficon
    /// </summary>
    /// <param name="buffConfig"></param>
    public void AddBuffIcon(BuffConfig buffConfig)
    {
        if (renderHDComponent != null)
        {
            renderHDComponent.AddBuffIcon(buffConfig);
        }
    }

    /// <summary>
    /// 移除bufficon 
    /// </summary>
    /// <param name="buffConfig"></param>

    public void RemoverBuffIcon(BuffConfig buffConfig)
    {
        if (renderHDComponent != null)
        {
            renderHDComponent.RemoverBuffIcon(buffConfig);
        }
    }

    public override void Update()
    {
        base.Update();
        if (renderHDComponent != null && LogicObject != null && HUDParent != null)
        {
            renderHDComponent.transform.localPosition = World3D2CanvasPos(HUDParent.position);
        }
    }
}
