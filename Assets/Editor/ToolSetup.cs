using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Creates the basic tools, sets tool energy costs, and adds the pickaxe/axe
// to the player's starting inventory.
public static class ToolSetup
{
    private const string PickaxePath = "Assets/Data/Tools/Pickaxe.asset";
    private const string AxePath = "Assets/Data/Tools/Axe.asset";
    private const string PickaxeSpritePath = "Assets/Sprites/Pickaxe.png";
    private const string AxeSpritePath = "Assets/Sprites/Axe.png";
    private const int ToolEnergyCost = 5;

    [MenuItem("Tools/AlderBrook/Setup Player Tools")]
    public static void Setup()
    {
        FarmToolData pickaxe = CreateOrLoadFarmTool(PickaxePath, "Pickaxe", PickaxeSpritePath, FarmToolData.FarmAction.Untill);
        BasicToolData axe = CreateOrLoadBasicTool(AxePath, "Axe", AxeSpritePath);

        SetEnergyCost("Assets/Data/Tools/HoeTool.asset", ToolEnergyCost);
        SetEnergyCost("Assets/Data/Tools/WateringCanTool.asset", ToolEnergyCost);
        SetEnergyCost("Assets/Data/Items/TurnipSeeds.asset", 0);

        PlayerInventory inventory = Object.FindFirstObjectByType<PlayerInventory>();
        if (inventory == null)
        {
            Debug.LogWarning("No PlayerInventory found; tools were not added to the hotbar.");
            return;
        }

        AddStartingItem(inventory, pickaxe);
        AddStartingItem(inventory, axe);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("Player tools ready: pickaxe and axe added; energy cost = " + ToolEnergyCost + " per use.");
    }

    // Batch-mode entry point: opens the farm scene, sets up tools, and saves it.
    public static void SetupAndSave()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/FarmScene.unity", OpenSceneMode.Single);
        Setup();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    // Creates a basic tool asset once, then updates it on later runs.
    private static BasicToolData CreateOrLoadBasicTool(string path, string itemName, string spritePath)
    {
        BasicToolData tool = AssetDatabase.LoadAssetAtPath<BasicToolData>(path);
        if (tool == null)
        {
            tool = ScriptableObject.CreateInstance<BasicToolData>();
            tool.name = itemName;
            AssetDatabase.CreateAsset(tool, path);
        }

        tool.itemName = itemName;
        tool.icon = LoadSprite(spritePath);
        tool.buyPrice = 0;
        tool.sellPrice = 0;
        tool.energyCost = ToolEnergyCost;
        EditorUtility.SetDirty(tool);
        return tool;
    }

    // Creates a farm tool asset once, then updates it and its farm action.
    private static FarmToolData CreateOrLoadFarmTool(string path, string itemName, string spritePath, FarmToolData.FarmAction action)
    {
        FarmToolData tool = AssetDatabase.LoadAssetAtPath<FarmToolData>(path);
        if (tool == null)
        {
            ToolData existing = AssetDatabase.LoadAssetAtPath<ToolData>(path);
            if (existing != null)
            {
                Debug.LogWarning(path + " is not a FarmToolData; convert or delete it before running setup.", existing);
                return null;
            }

            tool = ScriptableObject.CreateInstance<FarmToolData>();
            tool.name = itemName;
            AssetDatabase.CreateAsset(tool, path);
        }

        tool.itemName = itemName;
        tool.icon = LoadSprite(spritePath);
        tool.buyPrice = 0;
        tool.sellPrice = 0;
        tool.energyCost = ToolEnergyCost;
        tool.action = action;
        EditorUtility.SetDirty(tool);
        return tool;
    }

    // Sets the energy cost on an existing tool asset.
    private static void SetEnergyCost(string path, int cost)
    {
        ToolData tool = AssetDatabase.LoadAssetAtPath<ToolData>(path);
        if (tool == null) return;

        tool.energyCost = cost;
        EditorUtility.SetDirty(tool);
    }

    // Adds an item to the starting inventory if it is not already there.
    private static void AddStartingItem(PlayerInventory inventory, ItemData item)
    {
        if (inventory == null || item == null) return;

        SerializedObject serialized = new SerializedObject(inventory);
        SerializedProperty list = serialized.FindProperty("startingItems");
        if (list == null) return;

        for (int i = 0; i < list.arraySize; i++)
        {
            SerializedProperty existing = list.GetArrayElementAtIndex(i).FindPropertyRelative("item");
            if (existing != null && existing.objectReferenceValue == item) return;
        }

        list.arraySize++;
        SerializedProperty entry = list.GetArrayElementAtIndex(list.arraySize - 1);
        entry.FindPropertyRelative("item").objectReferenceValue = item;
        entry.FindPropertyRelative("amount").intValue = 1;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(inventory);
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
