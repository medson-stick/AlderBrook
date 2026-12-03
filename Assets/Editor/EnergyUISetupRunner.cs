using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// One-shot helper that runs the energy setup inside the already-open editor.
[InitializeOnLoad]
public static class EnergyUISetupRunner
{
    private const string SentinelName = "Assets/Editor/.run_energy_ui_setup";

    static EnergyUISetupRunner()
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
            Debug.LogWarning("Energy UI setup is waiting for SampleScene to be opened.");
            return;
        }

        File.Delete(sentinel);
        DeleteMeta(sentinel);

        bool wasDirty = scene.isDirty;
        EnergyUISetup.Setup();
        if (!wasDirty) EditorSceneManager.SaveScene(scene);
        AssetDatabase.Refresh();

        Debug.Log("Energy UI runner finished.");
    }

    private static void DeleteMeta(string path)
    {
        string meta = path + ".meta";
        if (File.Exists(meta)) File.Delete(meta);
    }
}
