using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Marks the scene-authored UI roots as persistent across scene loads.
public static class PersistentUISetup
{
    private static readonly string[] RootNames =
    {
        "HUDCanvas",
        "InventoryCanvas",
        "EnergyCanvas",
        "FadeCanvas",
        "EventSystem"
    };

    [MenuItem("Tools/AlderBrook/Setup Persistent UI")]
    public static void Setup()
    {
        int added = 0;
        foreach (string rootName in RootNames)
        {
            GameObject root = GameObject.Find(rootName);
            if (root == null)
            {
                Debug.LogWarning("Persistent UI root not found: " + rootName);
                continue;
            }

            PersistentUI marker = root.GetComponent<PersistentUI>();
            if (marker == null)
            {
                marker = Undo.AddComponent<PersistentUI>(root);
                added++;
            }

            SerializedObject serialized = new SerializedObject(marker);
            SerializedProperty id = serialized.FindProperty("persistentId");
            if (id != null) id.stringValue = rootName;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(marker);
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("Persistent UI ready. New markers added: " + added);
    }

    // Batch-mode entry point: opens the farm scene, marks UI roots, and saves it.
    public static void SetupFarmSceneAndSave()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/FarmScene.unity", OpenSceneMode.Single);
        Setup();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }
}
