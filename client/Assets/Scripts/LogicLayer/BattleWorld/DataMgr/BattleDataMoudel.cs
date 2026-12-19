using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BattleDataMoudel
{
    public const string key = "BattleDataMoudelKey";
    public int BattleSeed; //战斗种子
    public int BattleID;
    public List<HeroData> playerList;
    public List<HeroData> enemyList;
}
