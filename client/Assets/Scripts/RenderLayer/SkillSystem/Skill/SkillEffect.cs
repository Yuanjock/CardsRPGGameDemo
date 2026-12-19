using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SkillEffect : MonoBehaviour
{
    void Awake()
    {
        //Debuger.Log("SkillEffect Create: "+ gameObject.name);
    }
    public void SetEffectPos(VInt3 vInt3)
    {
        gameObject.transform.localPosition = vInt3.vec3;
        Destroy(gameObject,3);
    }

    void OnDestroy()
    {
        //Debuger.Log("SkillEffect OnDestroy: "+ gameObject.name);
    }

}
