using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Adds the persistent save manager and fills its asset catalogs.
public static class SaveManagerSetup
{
    [MenuItem("Tools/AlderBrook/Setup Save Manager")]
    public static void Setup()
    {
        SaveManager manager = EnsureSaveManager();
        AssignCatalogs(manager);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("Save manager ready. Day-end saves write to persistentDataPath.");
    }

    // Finds the save manager in this scene or creates one.
    public static SaveManager EnsureSaveManager()
    {
        SaveManager manager = Object.FindFirstObjectByType<SaveManager>(FindObjectsInactive.Include);
        if (manager != null) return manager;

        GameObject managerObject = new GameObject("SaveManager");
        Undo.RegisterCreatedObjectUndo(managerObject, "Create Save Manager");
        return Undo.AddComponent<SaveManager>(managerObject);
    }

    // Scans Assets/Data so saved ids can be turned back into assets.
    public static void AssignCatalogs(SaveManager manager)
    {
        if (manager == null) return;

        HashSet<ItemData> items = new HashSet<ItemData>();
        HashSet<CropData> crops = new HashSet<CropData>();

        string[] guids = AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/Data" });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is CropData crop)
                {
                    crops.Add(crop);
                    items.Add(crop);
                }
                else if (asset is ItemData item)
                {
                    items.Add(item);
                }
            }
        }

        List<ItemData> itemList = new List<ItemData>(items);
        List<CropData> cropList = new List<CropData>(crops);
        itemList.Sort((a, b) => a.name.CompareTo(b.name));
        cropList.Sort((a, b) => a.name.CompareTo(b.name));

        SerializedObject serialized = new SerializedObject(manager);
        WriteList(serialized, "itemCatalog", itemList);
        WriteList(serialized, "cropCatalog", cropList);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(manager);
    }

    // Replaces a serialized object list with the supplied assets.
    private static void WriteList<T>(SerializedObject serialized, string propertyName, List<T> values) where T : Object
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null) return;

        property.ClearArray();
        for (int i = 0; i < values.Count; i++)
        {
            property.InsertArrayElementAtIndex(i);
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
