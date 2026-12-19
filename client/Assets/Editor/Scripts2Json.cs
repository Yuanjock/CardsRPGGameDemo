using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public class Scripts2Json : Editor
{
    [MenuItem("Tools/SkillConfig2Json")]
    public static void SkillConfig2Json()
    {
        Debuger.Log("SkillConfig2Json");
        string path = Application.dataPath+"/Resources/Skill";
        string [] paths = Directory.GetFiles(path,"*",SearchOption.AllDirectories);
        List<SkillConfig> skillConfigs = new List<SkillConfig>();
        for(int i = 0;i< paths.Length;i++)
        {
            if(paths[i].EndsWith(".mate"))
            {
                continue;
            }
            string skillID = Path.GetFileNameWithoutExtension(paths[i]);
            SkillConfig skillConfig = Resources.Load<SkillConfig>("Skill/"+skillID);
            skillConfigs.Add(skillConfig);
        }

        string skillJson = Newtonsoft.Json.JsonConvert.SerializeObject(skillConfigs,Newtonsoft.Json.Formatting.Indented);
        Debug.Log(skillJson);

        StreamWriter streamWriter = File.CreateText(Application.dataPath+"/Scripts/LogicLayer/Config/skillConfig.json");
        streamWriter.Write(skillJson);
        streamWriter.Flush();
        streamWriter.Dispose();
        streamWriter.Close();
        AssetDatabase.Refresh();
    }
    

    [MenuItem("Tools/BuffConfig2Json")]
    public static void BuffConfig2Json()
    {
        Debuger.Log("BuffConfig2Json");
        string path = Application.dataPath+"/Resources/Buff";
        string [] paths = Directory.GetFiles(path,"*",SearchOption.AllDirectories);
        List<BuffConfig> skillConfigs = new List<BuffConfig>();
        for(int i = 0;i< paths.Length;i++)
        {
            if(paths[i].EndsWith(".mate"))
            {
                continue;
            }
            string skillID = Path.GetFileNameWithoutExtension(paths[i]);
            BuffConfig skillConfig = Resources.Load<BuffConfig>("Buff/"+skillID);
            skillConfigs.Add(skillConfig);
        }

        string skillJson = Newtonsoft.Json.JsonConvert.SerializeObject(skillConfigs,Newtonsoft.Json.Formatting.Indented);
        Debug.Log(skillJson);

        StreamWriter streamWriter = File.CreateText(Application.dataPath+"/Scripts/LogicLayer/Config/BuffConfig.json");
        streamWriter.Write(skillJson);
        streamWriter.Flush();
        streamWriter.Dispose();
        streamWriter.Close();
        AssetDatabase.Refresh();
    }
}
