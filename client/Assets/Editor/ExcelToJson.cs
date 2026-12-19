using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Excel;
using System.Data;
using Newtonsoft.Json;

public class ExcelToJson 
{
    private static string excelPath;
    [MenuItem("Tools/ExcelToJson")]
    public static void LoadExcel()
    {
        Object selection = Selection.activeObject;
        if (selection==null)
        {
            return;
        }
        excelPath= AssetDatabase.GetAssetPath(selection);
        ConverJson();
    }

    public static void ConverJson()
    {
        //读取excel表 转换未数据表
        FileStream stream = File.Open(excelPath,FileMode.Open,FileAccess.Read);
        IExcelDataReader excelDataReader= ExcelReaderFactory.CreateOpenXmlReader(stream);
        DataSet dataSet = excelDataReader.AsDataSet();
        //开始转换数据表
        if (dataSet.Tables.Count==0)
        {
            return;
        }
        DataTable sheet= dataSet.Tables[0];
        if (sheet.Rows.Count==0)
        {
            return;
        }

        //读取表中的行数和列数
        int rowCount = sheet.Rows.Count;
        int colCount = sheet.Columns.Count;

        //准备一个字典储存全部数据
        List<Dictionary<string, object>> dataTable = new List<Dictionary<string, object>>();
        //遍历列表读取数据
        for (int i = 2; i < rowCount; i++)
        {
            Dictionary<string, object> row = new Dictionary<string, object>();
            for (int j = 0; j < colCount; j++)
            {
                //读取第一行数据作为表头字段
                string field = sheet.Rows[1][j].ToString();
                //获取 key value 格式的数据
                if ( string.Equals(sheet.Rows[0][j].ToString(),"Array"))
                {
                    //单独处理数据数据
                    row[field] = "[" + sheet.Rows[i][j] + "]";
                }
                else
                {
                    row[field] = sheet.Rows[i][j];
                }
            }
            dataTable.Add(row);
        }

        //生成Json字符串
        string json = JsonConvert.SerializeObject(dataTable,Formatting.Indented);
        json = json.Replace("\"[","[").Replace("]\"","]");
        string filePath = Application.dataPath + "/Resources/Config/Hero.json";
        //写入文件
        using (FileStream fileStream=new FileStream(filePath,FileMode.Create,FileAccess.Write))
        {
            using (TextWriter textWriter=new StreamWriter(fileStream,System.Text.Encoding.UTF8))
            {
                textWriter.Write(json);
            }
        }
        AssetDatabase.Refresh();
    }
}
