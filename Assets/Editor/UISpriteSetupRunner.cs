using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// One-shot helper that applies the UI sprites inside the already-open editor.
[InitializeOnLoad]
public static class UISpriteSetupRunner
{
    private const string SentinelName = "Assets/Editor/.run_ui_sprite_setup";

    static UISpriteSetupRunner()
    {
        EditorApplication.delayCall += TryRun;
    }

    private static void TryRun()
    {
        string sentinel = Path.Combine(Directory.GetCurrentDirectory(), SentinelName);
        if (!File.Exists(sentinel)) return;

        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += TryRun;
            return;
        }

        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != "SampleScene")
        {
            Debug.LogWarning("UI sprite setup is waiting for SampleScene to be opened.");
            return;
        }

        File.Delete(sentinel);
        DeleteMeta(sentinel);

        bool wasDirty = scene.isDirty;
        UISpriteSetup.Setup();
        if (!wasDirty) EditorSceneManager.SaveScene(scene);
        AssetDatabase.Refresh();

        Debug.Log("UI sprite runner finished.");
    }

    private static void DeleteMeta(string path)
    {
        string meta = path + ".meta";
        if (File.Exists(meta)) File.Delete(meta);
    }
}
