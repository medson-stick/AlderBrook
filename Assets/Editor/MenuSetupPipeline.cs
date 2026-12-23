using UnityEditor;
using UnityEngine;

// Runs the title and pause menu setup in the correct order.
public static class MenuSetupPipeline
{
    [MenuItem("Tools/AlderBrook/Setup Title + Pause Menus")]
    public static void SetupAll()
    {
        PauseMenuSetup.SetupFarmSceneAndSave();
        TitleSceneSetup.SetupAndSave();
        AssetDatabase.SaveAssets();
        Debug.Log("Title and pause menu setup complete.");
    }
}
