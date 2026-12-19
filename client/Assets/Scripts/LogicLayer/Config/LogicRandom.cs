using System.Collections;
using System.Collections.Generic;
using System;

public class LogicRandom : Singleton<LogicRandom>
{
    public int seed;
    public Random random;


    public void Initialize(int seed)
    {
        this.seed = seed;
        random = new Random(this.seed);
    }

    public int Random(int min,int max)
    {
        return random.Next(min,max);
    }
}
