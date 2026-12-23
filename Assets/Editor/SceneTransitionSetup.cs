using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Removes the old transition tilemap and creates a shadow trigger area instead.
public static class SceneTransitionSetup
{
    private const string LayerName = "SceneTransition";
    private const string OldTilemapName = "SceneTransitions";
    private const string TriggerName = "SceneTransitionShadow";
    private const string WhiteSquarePath = "Assets/Sprites/WhiteSquare.png";
    private const string SpriteMaterialGuid = "9dfc825aed78fcd4ba02077103263b40";
    private const int SortingOrder = -5;
    private const float TriggerWidth = 4f;
    private const float TriggerHeight = 2f;

    [MenuItem("Tools/AlderBrook/Setup Scene Transition Trigger")]
    public static void Setup()
    {
        int layer = EnsureLayer();
        if (layer < 0)
        {
            Debug.LogError("Could not create the SceneTransition layer.");
            return;
        }

        RemoveOldTilemap();
        EnsureBuildScenes();

        string sceneName = SceneManager.GetActiveScene().name;
        GameObject trigger = GameObject.Find(TriggerName);
        if (trigger == null)
        {
            trigger = new GameObject(TriggerName);
            Undo.RegisterCreatedObjectUndo(trigger, "Create " + TriggerName);
            trigger.transform.position = GetTriggerPosition(sceneName);
        }

        trigger.layer = layer;

        SpriteRenderer renderer = trigger.GetComponent<SpriteRenderer>();
        if (renderer == null)
        {
            renderer = Undo.AddComponent<SpriteRenderer>(trigger);
            renderer.sprite = LoadSprite(WhiteSquarePath);
            renderer.color = new Color(0f, 0f, 0f, 0.2f);
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = new Vector2(TriggerWidth, TriggerHeight);
            renderer.sortingOrder = SortingOrder;

            Material spriteMaterial = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(SpriteMaterialGuid));
            if (spriteMaterial != null) renderer.sharedMaterial = spriteMaterial;
        }

        BoxCollider2D collider = trigger.GetComponent<BoxCollider2D>();
        if (collider == null)
        {
            collider = Undo.AddComponent<BoxCollider2D>(trigger);
            collider.size = new Vector2(TriggerWidth, TriggerHeight);
        }
        collider.isTrigger = true;

        SceneTransitionTrigger transition = trigger.GetComponent<SceneTransitionTrigger>();
        if (transition == null) transition = Undo.AddComponent<SceneTransitionTrigger>(trigger);

        SerializedObject serialized = new SerializedObject(transition);
        SerializedProperty target = serialized.FindProperty("targetSceneName");
        SerializedProperty spawn = serialized.FindProperty("spawnId");
        SerializedProperty offset = serialized.FindProperty("spawnOffset");
        if (target != null) target.stringValue = GetTargetSceneName(sceneName);
        if (spawn != null) spawn.stringValue = sceneName;
        if (offset != null) offset.vector2Value = GetSpawnOffset(sceneName);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(trigger);
        EditorUtility.SetDirty(renderer);
        EditorUtility.SetDirty(collider);
        EditorUtility.SetDirty(transition);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        Debug.Log("Scene transition trigger ready: " + TriggerName + " using the shadow sprite on layer " + layer + ".");
    }

    // Batch-mode entry point for the farm scene.
    public static void SetupFarmSceneAndSave()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/FarmScene.unity", OpenSceneMode.Single);
        Setup();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    // Batch-mode entry point for the clearing scene.
    public static void SetupClearingAndSave()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Clearing.unity", OpenSceneMode.Single);
        Setup();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    // Removes the old SceneTransitions tilemap from the Grid if it exists.
    private static void RemoveOldTilemap()
    {
        Grid grid = Object.FindFirstObjectByType<Grid>();
        if (grid == null) return;

        Transform old = grid.transform.Find(OldTilemapName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
    }

    // Determines where a newly created shadow trigger sits in each scene.
    private static Vector3 GetTriggerPosition(string sceneName)
    {
        if (sceneName == "Clearing") return new Vector3(-13.5f, 0f, 0f);
        return new Vector3(13.5f, 0f, 0f);
    }

    // Arrival direction: the X sign picks which side of the shadow the player spawns on.
    private static Vector2 GetSpawnOffset(string sceneName)
    {
        if (sceneName == "Clearing") return new Vector2(1f, 0f);
        return new Vector2(-1f, 0f);
    }

    // Sets the destination scene for the shadow trigger.
    private static string GetTargetSceneName(string sceneName)
    {
        if (sceneName == "FarmScene") return "Clearing";
        if (sceneName == "Clearing") return "FarmScene";
        return string.Empty;
    }

    // Makes sure both scenes are available to SceneManager.LoadScene.
    private static void EnsureBuildScenes()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        AddBuildScene(scenes, "Assets/Scenes/FarmScene.unity");
        AddBuildScene(scenes, "Assets/Scenes/Clearing.unity");
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static void AddBuildScene(List<EditorBuildSettingsScene> scenes, string path)
    {
        foreach (EditorBuildSettingsScene scene in scenes)
        {
            if (scene.path == path) return;
        }
        scenes.Add(new EditorBuildSettingsScene(path, true));
    }

    // Finds an existing SceneTransition layer or adds it to the first open slot.
    private static int EnsureLayer()
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets == null || assets.Length == 0) return -1;

        SerializedObject tagManager = new SerializedObject(assets[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");
        if (layers == null) return -1;

        for (int i = 8; i < layers.arraySize; i++)
        {
            SerializedProperty layer = layers.GetArrayElementAtIndex(i);
            if (layer.stringValue == LayerName) return i;
        }

        for (int i = 8; i < layers.arraySize; i++)
        {
            SerializedProperty layer = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(layer.stringValue))
            {
                layer.stringValue = LayerName;
                tagManager.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
                return i;
            }
        }

        return -1;
    }

    // Loads the first sprite from a texture asset.
    private static Sprite LoadSprite(string path)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
        foreach (Object asset in assets)
        {
            if (asset is Sprite sprite) return sprite;
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
