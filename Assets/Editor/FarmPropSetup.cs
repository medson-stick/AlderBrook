using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Creates the temporary farm-prop prefabs and adds the scatterer to FarmScene.
// Each prefab uses a 32x32 (32 PPU) sprite; drag a replacement 32x32 sprite
// onto its SpriteRenderer to change the look without touching the code.
public static class FarmPropSetup
{
    private const string SpriteFolder = "Assets/Sprites/Props";
    private const string PrefabFolder = "Assets/Prefab/Props";
    private const string FarmScenePath = "Assets/Scenes/FarmScene.unity";
    private const string SpriteMaterialGuid = "9dfc825aed78fcd4ba02077103263b40";
    private const string SpawnerName = "FarmPropSpawner";

    [MenuItem("Tools/AlderBrook/Setup Farm Props")]
    public static void Setup()
    {
        EnsureFolder(PrefabFolder);

        CreateOrLoadProp("FarmRock", "FarmRock", ToolKind.Pickaxe, 3, 10);
        CreateOrLoadProp("FarmRubble", "FarmRubble", ToolKind.Pickaxe, 2, 8);
        CreateOrLoadProp("FarmTree", "FarmTree", ToolKind.Axe, 5, 4);
        CreateOrLoadProp("FarmLog", "FarmLog", ToolKind.Axe, 3, 6);
        CreateOrLoadProp("FarmWeed", "FarmWeed", ToolKind.Hoe, 1, 8);

        Scene scene = EditorSceneManager.OpenScene(FarmScenePath, OpenSceneMode.Single);
        GameObject spawnerObject = GameObject.Find(SpawnerName);
        if (spawnerObject == null)
        {
            spawnerObject = new GameObject(SpawnerName);
            Undo.RegisterCreatedObjectUndo(spawnerObject, "Create " + SpawnerName);
        }

        FarmPropSpawner spawner = spawnerObject.GetComponent<FarmPropSpawner>();
        if (spawner == null) spawner = Undo.AddComponent<FarmPropSpawner>(spawnerObject);

        AssetDatabase.SaveAssets();
        List<FarmProp> prefabs = LoadPropPrefabs();
        SerializedObject serialized = new SerializedObject(spawner);
        SerializedProperty list = serialized.FindProperty("propPrefabs");
        list.arraySize = prefabs.Count;
        for (int i = 0; i < prefabs.Count; i++)
        {
            list.GetArrayElementAtIndex(i).objectReferenceValue = prefabs[i];
        }

        serialized.FindProperty("grid").objectReferenceValue = Object.FindFirstObjectByType<Grid>();
        serialized.FindProperty("farmGrid").objectReferenceValue = Object.FindFirstObjectByType<FarmGrid>();
        serialized.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Farm props ready: " + prefabs.Count + " prefabs and a " + SpawnerName + " in FarmScene.");
    }

    // Batch-mode entry point.
    public static void SetupAndSave()
    {
        Setup();
    }

    // Creates one 32x32 prop prefab once. Existing prefabs are left alone so
    // custom sprites dragged onto them are preserved.
    private static FarmProp CreateOrLoadProp(string prefabName, string spriteName, ToolKind tool, int hits, int weight)
    {
        string prefabPath = PrefabFolder + "/" + prefabName + ".prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (existing != null) return existing.GetComponent<FarmProp>();

        Sprite sprite = LoadSprite(SpriteFolder + "/" + spriteName + ".png");
        if (sprite == null)
        {
            Debug.LogWarning("Missing prop sprite: " + SpriteFolder + "/" + spriteName + ".png");
            return null;
        }

        GameObject root = new GameObject(prefabName);
        root.layer = LayerMask.NameToLayer("World");

        SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 2;
        Material material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(SpriteMaterialGuid));
        if (material != null) renderer.sharedMaterial = material;

        BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(0.9f, 0.9f);

        FarmProp prop = root.AddComponent<FarmProp>();
        SerializedObject serialized = new SerializedObject(prop);
        serialized.FindProperty("spriteRenderer").objectReferenceValue = renderer;
        serialized.FindProperty("requiredTool").enumValueIndex = (int)tool;
        serialized.FindProperty("hitsToClear").intValue = hits;
        serialized.FindProperty("spawnWeight").intValue = weight;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        return saved != null ? saved.GetComponent<FarmProp>() : null;
    }

    // Loads every FarmProp prefab in the props folder for the spawner list.
    private static List<FarmProp> LoadPropPrefabs()
    {
        List<FarmProp> prefabs = new List<FarmProp>();
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefabObject = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefabObject == null) continue;

            FarmProp prefab = prefabObject.GetComponent<FarmProp>();
            if (prefab != null) prefabs.Add(prefab);
        }
        prefabs.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        return prefabs;
    }

    private static Sprite LoadSprite(string path)
    {
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (asset is Sprite sprite) return sprite;
        }
        return null;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;

        int slash = path.LastIndexOf('/');
        string parent = path.Substring(0, slash);
        string name = path.Substring(slash + 1);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }
}
