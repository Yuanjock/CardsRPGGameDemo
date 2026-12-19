using System.Collections;
using System.Collections.Generic;
#if CLIENT_LOGIC
using UnityEngine;
#endif

public class HeroData
{
    public HeroData() { }

    public int seatID; //座位id

    public int id;
    public string name;
    public int type;
    public int[] skillidArr; // 技能列表
    public int hp;
    public int atk;
    public int def;
    public int agl;//敏捷值
    public int atkRange;//攻击怒气值
    public int takeDamageRange;
    public int maxRage;
    

}
