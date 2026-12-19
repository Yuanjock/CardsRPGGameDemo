using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BulletManager : Singleton<BulletManager>
{
    private List<BulletLogic> bulletLogics = new List<BulletLogic>();

    public void CreateBullet(string preName, LogicObject attack, LogicObject target, VInt flightTime, Action callBack)
    {
        BulletLogic bullet = new BulletLogic(attack, target, flightTime, callBack);
        //加载预制体 关联对象
        BulletRender bulletRender = ResourceMgr.Instance.LoadObj<BulletRender>(AssetPathConfig.SKILL_EFFECT + preName);
        bulletRender.SetLogicObject(bullet);
        bullet.SetRenderObj(bulletRender);
        bullet.OnCreate();
        bulletLogics.Add(bullet);
    }

    public void OnLogicFrameUpdate()
    {
        for (int i = bulletLogics.Count - 1; i >= 0; i--)
        {
            bulletLogics[i].OnLogicFrameUpdate();
        }

        for (int i = bulletLogics.Count - 1; i >= 0; i--)
        {
            if (bulletLogics[i].logicObjectState == LogicObjectState.Death)
            {
                RemoveBullet(bulletLogics[i]);
            }
        }
    }

    public void RemoveBullet(BulletLogic bulletLogic)
    {
        bulletLogic.OnDestroy();
        bulletLogics.Remove(bulletLogic);
    }

    public void OnDispose()
    {
        if (bulletLogics.Count != 0)
        {
            for (int i = bulletLogics.Count - 1; i >= 0; i--)
            {
                bulletLogics[i].OnDestroy();
                bulletLogics.Remove(bulletLogics[i]);
            }
        }
        bulletLogics.Clear();
    }
}
