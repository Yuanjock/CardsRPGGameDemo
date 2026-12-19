using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 一次性清理“Missing (Mono Script)”组件的编辑器工具。
///
/// 典型场景：脚本被删除/改名后，Prefab 资源和场景里仍残留指向旧 GUID 的组件，
/// 每次加载都会刷 “The referenced script on this Behaviour ... is missing!”。
/// 只清场景对象是没用的：组件其实是在 Prefab 资源里，实例只是继承。
///
/// 用法：菜单 Tools/丢失脚本
///   1. 扫描报告（只读，不改任何文件）
///   2. 清理全部 Prefab（会保存 Prefab，建议先提交一次版本控制）
///   3. 清理当前场景
/// </summary>
public static class MissingScriptCleaner
{
    private const string MenuRoot = "Tools/丢失脚本/";

    // ------------------------------------------------------------------ 扫描

    [MenuItem(MenuRoot + "1. 扫描报告（只读）", false, 1)]
    public static void Report()
    {
        var sb = new StringBuilder();
        int badPrefabs = 0;
        int badComponents = 0;

        foreach (string path in FindPrefabPaths())
        {
            GameObject contents = TryLoadPrefabContents(path);
            if (contents == null) continue;

            try
            {
                var names = new List<string>();
                CollectMissing(contents.transform, names);
                if (names.Count > 0)
                {
                    badPrefabs++;
                    badComponents += names.Count;
                    sb.AppendLine($"  {path}");
                    sb.AppendLine($"      {string.Join(", ", names)}");
                }
            }
            finally
            {
                UnloadQuietly(contents);
            }
        }

        Debug.Log($"[丢失脚本] 扫描完成：{badPrefabs} 个 Prefab 含 {badComponents} 个带丢失脚本的对象。" +
                  (badPrefabs > 0 ? "\n" + sb : string.Empty));
    }

    // --------------------------------------------------------------- Prefab

    [MenuItem(MenuRoot + "2. 清理全部 Prefab", false, 2)]
    public static void CleanAllPrefabs()
    {
        List<string> paths = FindPrefabPaths();
        int touchedPrefabs = 0;
        int removedComponents = 0;

        try
        {
            for (int i = 0; i < paths.Count; i++)
            {
                string path = paths[i];
                if (EditorUtility.DisplayCancelableProgressBar(
                        "清理丢失脚本", path, (float)i / Mathf.Max(1, paths.Count)))
                {
                    Debug.LogWarning("[丢失脚本] 用户取消了 Prefab 清理。");
                    break;
                }

                GameObject contents = TryLoadPrefabContents(path);
                if (contents == null) continue;

                try
                {
                    int removed = RemoveMissingRecursively(contents.transform);
                    if (removed <= 0) continue;

                    PrefabUtility.SaveAsPrefabAsset(contents, path, out bool success);
                    if (success)
                    {
                        touchedPrefabs++;
                        removedComponents += removed;
                        Debug.Log($"[丢失脚本] {path}：移除 {removed} 个");
                    }
                    else
                    {
                        Debug.LogError($"[丢失脚本] 保存失败：{path}");
                    }
                }
                finally
                {
                    UnloadQuietly(contents);
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        Debug.Log($"[丢失脚本] Prefab 清理完成：处理 {touchedPrefabs} 个 Prefab，共移除 {removedComponents} 个组件。");
    }

    // ----------------------------------------------------------------- 场景

    [MenuItem(MenuRoot + "3. 清理当前场景", false, 3)]
    public static void CleanOpenScenes()
    {
        int removed = 0;
        int dirtyScenes = 0;

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;

            int sceneRemoved = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
                sceneRemoved += RemoveMissingRecursively(root.transform);

            if (sceneRemoved > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                dirtyScenes++;
                removed += sceneRemoved;
                Debug.Log($"[丢失脚本] 场景 {scene.name}：移除 {sceneRemoved} 个");
            }
        }

        if (removed == 0)
        {
            Debug.Log("[丢失脚本] 当前场景没有丢失脚本组件。");
            return;
        }

        Debug.Log($"[丢失脚本] 场景清理完成：{dirtyScenes} 个场景、共移除 {removed} 个组件。记得 Ctrl+S 保存场景。");
    }

    // ------------------------------------------------------------- 内部实现

    private static List<string> FindPrefabPaths()
    {
        var result = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!string.IsNullOrEmpty(path)) result.Add(path);
        }
        return result;
    }

    private static GameObject TryLoadPrefabContents(string path)
    {
        // 模型（FBX 等）导入的 Prefab 不能这样编辑，跳过。
        GameObject main = AssetDatabase.LoadMainAssetAtPath(path) as GameObject;
        if (main == null) return null;

        PrefabAssetType type = PrefabUtility.GetPrefabAssetType(main);
        if (type != PrefabAssetType.Regular && type != PrefabAssetType.Variant) return null;

        try
        {
            return PrefabUtility.LoadPrefabContents(path);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[丢失脚本] 无法加载 {path}：{e.Message}");
            return null;
        }
    }

    private static void UnloadQuietly(GameObject contents)
    {
        if (contents == null) return;
        try
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
        catch (System.ArgumentException)
        {
            // SaveAsPrefabAsset 之后对象可能已被回收，忽略即可。
        }
    }

    private static int RemoveMissingRecursively(Transform t)
    {
        int removed = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
        foreach (Transform child in t)
            removed += RemoveMissingRecursively(child);
        return removed;
    }

    private static void CollectMissing(Transform t, List<string> names)
    {
        int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
        if (count > 0) names.Add($"{t.name} x{count}");

        foreach (Transform child in t)
            CollectMissing(child, names);
    }
}