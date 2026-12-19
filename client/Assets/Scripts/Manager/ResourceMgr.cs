using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ResourceMgr : Singleton<ResourceMgr>
{
    /// <summary>
    /// 加载物体
    /// </summary>
    /// <param name="id"></param>
    /// <param name="parent"></param>
    /// <param name="rePosition"></param>
    /// <param name="reScale"></param>
    /// <param name="reRotation"></param>
    /// <returns></returns>
   public GameObject LoadObj(int id,Transform parent = null,bool rePosition =false,bool reScale =false,bool reRotation = false)
    {
        GameObject obj =  GameObject.Instantiate<GameObject>(Resources.Load<GameObject>("Prefabs/Hero/"+id),parent);
        if(rePosition)
        {
            obj.transform.localPosition = Vector3.zero;
        }

        if(reScale)
        {
            obj.transform.localScale = Vector3.one;
        }

        if(reRotation)
        {
            obj.transform.localRotation = Quaternion.identity;
        }
        return obj;
    }
    /// <summary>
    /// 加载物体并获取身上的组件
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="id"></param>
    /// <param name="parent"></param>
    /// <returns></returns> <summary>
    /// 
    /// </summary>
    /// <param name="id"></param>
    /// <param name="parent"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public T LoadObj<T>(int id,Transform parent = null)
    {
        GameObject obj = LoadObj(id,parent);
        T cpt = obj.GetComponent<T>();
        return cpt;
    }

    public T LoadObj<T>(string path,Transform parent = null)
    {
        GameObject obj = LoadGameObject(path,parent);
        T cmpt = obj.GetComponent<T>();
        return cmpt;
    }

    public GameObject LoadGameObject(string path,Transform parent = null,bool rePosition =false,bool reScale =false,bool reRotation = false)
    {
        GameObject obj =  GameObject.Instantiate<GameObject>(Resources.Load<GameObject>(path),parent);
        if(rePosition)
        {
            obj.transform.localPosition = Vector3.zero;
        }

        if(reScale)
        {
            obj.transform.localScale = Vector3.one;
        }

        if(reRotation)
        {
            obj.transform.localRotation = Quaternion.identity;
        }
        return obj;
    }

    /// <summary>
    /// 加载资源
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="path"></param>
    /// <returns></returns> <summary>
    /// 
    /// </summary>
    /// <param name="path"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public T LoadAssets<T>(string path) where T:Object
    {
        T assets =  Resources.Load<T>(path);
        return assets;
    }
}
