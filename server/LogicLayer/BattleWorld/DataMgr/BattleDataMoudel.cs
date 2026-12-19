using System.Collections;
using System.Collections.Generic;
#if CLIENT_LOGIC
using UnityEngine;
#endif

public class BattleDataMoudel
{
    public const string key = "BattleDataMoudelKey";
    public int BattleSeed; //战斗种子

    public List<HeroData> playerList;
    public List<HeroData> enemyList;
}
