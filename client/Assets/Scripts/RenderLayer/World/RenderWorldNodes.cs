using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RenderWorldNodes : SingletonMono<RenderWorldNodes>
{
    public List<Transform> playerHero;

    public List<Transform> enemyHero;

    public RectTransform HUDCanvas;

    public Camera camera3D;
    public Camera cameraUI;

    public RoundWindow roundWindow;

    public BattleResultWindow battleResultWindow;

    public Transform centerTrans;
    public Transform selfCenterTrans;
    public Transform enemyCenterTrans;

    public SkillWindow skillWindow;

    public Transform startWindow;
    public Transform selectWindow;
}
