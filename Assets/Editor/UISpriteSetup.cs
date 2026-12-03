using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Applies the inventory cell and canvas background sprites to the existing UI.
public static class UISpriteSetup
{
    private const string CellSpritePath = "Assets/Sprites/InventoryCell.png";
    private const string CanvasSpritePath = "Assets/Sprites/UICanvasBackground.png";
    private const string WhiteSquarePath = "Assets/Sprites/white square.png";
    private const string ShopRowPrefabPath = "Assets/Prefab/ShopRow.prefab";
    private const string ShopCanvasName = "ShopUI";
    private const string ShopDimName = "ShopDim";

    [MenuItem("Tools/AlderBrook/Setup UI Sprites")]
    public static void Setup()
    {
        Sprite cellSprite = LoadSprite(CellSpritePath);
        Sprite canvasSprite = LoadSprite(CanvasSpritePath);
        if (cellSprite == null || canvasSprite == null)
        {
            Debug.LogError("Could not load InventoryCell.png or UICanvasBackground.png.");
            return;
        }

        InventorySlotUI[] inventorySlots = Object.FindObjectsByType<InventorySlotUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (InventorySlotUI slot in inventorySlots) ApplyInventorySlot(slot, cellSprite);

        ShopInventorySlotUI[] shopSlots = Object.FindObjectsByType<ShopInventorySlotUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (ShopInventorySlotUI slot in shopSlots) ApplyShopSlot(slot, cellSprite);

        ApplyPanel("InventoryCanvas/HotbarPanel", canvasSprite);
        ApplyPanel("InventoryCanvas/InventoryPanel", canvasSprite);
        ApplyPanel("ShopUI/ShopPanel", canvasSprite);
        ApplyPanel("ShopUI/ShopPanel/ShopScroll", canvasSprite);
        ApplyPanel("ShopUI/ShopPanel/InventoryPanel", canvasSprite);
        ApplyImage("InventoryCanvas/HeldItem", cellSprite, Color.white);

        ApplyShopOverlay();
        ApplyButtonSprites(cellSprite);
        UpdateSellHint();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("UI sprites ready: inventory cells and canvas backgrounds.");
    }

    // Batch-mode entry point: opens the farm scene, applies sprites, and saves it.
    public static void SetupAndSave()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        Setup();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    // Sets the cell sprite and neutral tint on one inventory slot.
    private static void ApplyInventorySlot(InventorySlotUI slot, Sprite cellSprite)
    {
        if (slot == null) return;

        SerializedObject serialized = new SerializedObject(slot);
        Image background = serialized.FindProperty("background").objectReferenceValue as Image;
        ApplyBackground(background, cellSprite, Color.white);
        SetColor(serialized, "emptyColor", Color.white);
        SetColor(serialized, "filledColor", Color.white);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(slot);
    }

    // Sets the cell sprite and sell-state colors on one shop inventory slot.
    private static void ApplyShopSlot(ShopInventorySlotUI slot, Sprite cellSprite)
    {
        if (slot == null) return;

        SerializedObject serialized = new SerializedObject(slot);
        Image background = serialized.FindProperty("background").objectReferenceValue as Image;
        ApplyBackground(background, cellSprite, Color.white);
        SetColor(serialized, "emptyColor", Color.white);
        SetColor(serialized, "sellableColor", Color.white);
        SetColor(serialized, "unsellableColor", new Color(0.45f, 0.45f, 0.45f, 1f));
        SetColor(serialized, "unsellableIconColor", new Color(0.35f, 0.35f, 0.35f, 1f));
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(slot);
    }

    // Creates the full-screen dimmer behind the shop panel and wires it to ShopUI.
    private static void ApplyShopOverlay()
    {
        GameObject shopCanvas = GameObject.Find(ShopCanvasName);
        if (shopCanvas == null)
        {
            Debug.LogWarning("ShopUI Canvas not found; shop dimmer was not created.");
            return;
        }

        Transform dimTransform = shopCanvas.transform.Find(ShopDimName);
        GameObject dim;
        if (dimTransform == null)
        {
            dim = new GameObject(ShopDimName, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(dim, "Create Shop Dim");
            dim.layer = shopCanvas.layer;
            dim.transform.SetParent(shopCanvas.transform, false);
        }
        else
        {
            dim = dimTransform.gameObject;
        }

        RectTransform rect = dim.GetComponent<RectTransform>();
        SetStretch(rect, 0f, 0f, 0f, 0f);

        Image image = dim.GetComponent<Image>();
        if (image == null) image = dim.AddComponent<Image>();
        Sprite dimSprite = LoadSprite(WhiteSquarePath);
        if (dimSprite == null) dimSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        image.sprite = dimSprite;
        image.type = Image.Type.Simple;
        image.color = new Color(0.04f, 0.03f, 0.02f, 0.88f);
        image.raycastTarget = true;
        EditorUtility.SetDirty(image);

        dim.transform.SetAsFirstSibling();

        ShopUI shopUI = Object.FindFirstObjectByType<ShopUI>();
        if (shopUI == null) return;

        SerializedObject serialized = new SerializedObject(shopUI);
        SerializedProperty overlay = serialized.FindProperty("screenOverlay");
        if (overlay != null) overlay.objectReferenceValue = dim;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(shopUI);
    }

    // Applies the inventory cell sprite to the store's buttons.
    private static void ApplyButtonSprites(Sprite cellSprite)
    {
        GameObject closeButton = FindObjectByPath("ShopUI/ShopPanel/CloseButton");
        if (closeButton != null) ApplyImage(closeButton, cellSprite, Color.white);

        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(ShopRowPrefabPath);
        if (prefabRoot == null) return;

        Transform actionButton = prefabRoot.transform.Find("ActionButton");
        if (actionButton != null) ApplyImage(actionButton.gameObject, cellSprite, Color.white);

        PrefabUtility.SaveAsPrefabAsset(prefabRoot, ShopRowPrefabPath);
        PrefabUtility.UnloadPrefabContents(prefabRoot);
    }

    // Updates the shop hint to explain Shift-click stack selling.
    private static void UpdateSellHint()
    {
        GameObject hint = FindObjectByPath("ShopUI/ShopPanel/InventoryPanel/SellHint");
        if (hint == null) return;

        TMP_Text text = hint.GetComponent<TMP_Text>();
        if (text == null) return;

        text.text = "Click to sell one. Hold Shift to sell the stack. Gray items cannot be sold.";
        EditorUtility.SetDirty(text);
    }

    // Applies the canvas background sprite to a named panel.
    private static void ApplyPanel(string path, Sprite canvasSprite)
    {
        GameObject panel = FindObjectByPath(path);
        if (panel == null)
        {
            Debug.LogWarning("UI panel not found: " + path);
            return;
        }

        ApplyImage(panel, canvasSprite, Color.white);
    }

    // Applies a sprite to an Image object and marks it dirty.
    private static void ApplyImage(string path, Sprite sprite, Color color)
    {
        GameObject go = FindObjectByPath(path);
        if (go == null) return;
        ApplyImage(go, sprite, color);
    }

    // Finds an active root and then walks through inactive children by path.
    private static GameObject FindObjectByPath(string path)
    {
        string[] parts = path.Split('/');
        GameObject root = GameObject.Find(parts[0]);
        if (root == null) return null;

        Transform current = root.transform;
        for (int i = 1; i < parts.Length; i++)
        {
            current = current.Find(parts[i]);
            if (current == null) return null;
        }
        return current.gameObject;
    }

    private static void ApplyImage(GameObject go, Sprite sprite, Color color)
    {
        Image image = go.GetComponent<Image>();
        if (image == null) return;

        ApplyBackground(image, sprite, color);
        EditorUtility.SetDirty(image);
    }

    // Sets the sprite, draw mode, and tint on an Image.
    private static void ApplyBackground(Image image, Sprite sprite, Color color)
    {
        if (image == null) return;

        image.sprite = sprite;
        image.type = Image.Type.Simple;
        image.color = color;
        EditorUtility.SetDirty(image);
    }

    // Stretches a RectTransform to its parent with the given margins.
    private static void SetStretch(RectTransform rect, float left, float bottom, float right, float top)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    // Assigns a serialized color if the property exists.
    private static void SetColor(SerializedObject serializedObject, string propertyName, Color color)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property != null) property.colorValue = color;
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
