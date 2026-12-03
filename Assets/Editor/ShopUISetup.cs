using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Rebuilds the ShopPanel into a Stardew-style scrollable stock list with the
// player's inventory grid along the bottom for selling.
public static class ShopUISetup
{
    private const string ShopCanvasName = "ShopUI";
    private const string ShopPanelName = "ShopPanel";
    private const string RowPrefabPath = "Assets/Prefab/ShopRow.prefab";
    private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
    private const int InventorySlotCount = 30;
    private const int InventoryColumns = 10;

    private static readonly Color PanelColor = new Color(0.10f, 0.08f, 0.06f, 0.88f);
    private static readonly Color BodyColor = new Color(0.16f, 0.13f, 0.10f, 0.95f);
    private static readonly Color InventoryColor = new Color(0.10f, 0.08f, 0.06f, 0.96f);
    private static readonly Color TextColor = new Color(0.95f, 0.90f, 0.75f, 1f);
    private static readonly Color MutedTextColor = new Color(0.72f, 0.67f, 0.56f, 1f);
    private static readonly Color ButtonColor = new Color(0.55f, 0.38f, 0.22f, 1f);
    private static readonly Color SlotColor = new Color(0.18f, 0.14f, 0.10f, 0.90f);
    private static readonly Color ScrollbarTrackColor = new Color(0.16f, 0.13f, 0.10f, 0.95f);
    private static readonly Color ScrollbarHandleColor = new Color(0.62f, 0.48f, 0.28f, 1f);

    [MenuItem("Tools/AlderBrook/Setup Shop UI")]
    public static void Setup()
    {
        GameObject canvasObject = GameObject.Find(ShopCanvasName);
        if (canvasObject == null)
        {
            Debug.LogError("No ShopUI Canvas found in the scene.");
            return;
        }

        Transform panelTransform = canvasObject.transform.Find(ShopPanelName);
        if (panelTransform == null)
        {
            Debug.LogError("No ShopPanel found under the ShopUI Canvas.");
            return;
        }

        GameObject panel = panelTransform.gameObject;
        ShopUI shopUI = panel.GetComponent<ShopUI>();
        if (shopUI == null) shopUI = Undo.AddComponent<ShopUI>(panel);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        if (canvas != null)
        {
            canvas.sortingOrder = 30;
            EditorUtility.SetDirty(canvas);
        }

        TMP_FontAsset font = LoadFont(panel);
        Sprite uiSprite = LoadUISprite(panel);
        Image panelImage = panel.GetComponent<Image>();
        if (panelImage != null) panelImage.color = PanelColor;

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        for (int i = panelRect.childCount - 1; i >= 0; i--)
        {
            Undo.DestroyObjectImmediate(panelRect.GetChild(i).gameObject);
        }

        TextMeshProUGUI title = CreateText("TitleTMP", panelRect, "General Store", font, 42f, TextColor, TextAlignmentOptions.Center);
        SetAnchored(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(900f, 70f));

        TextMeshProUGUI moneyText = CreateText("MoneyText", panelRect, "0g", font, 30f, TextColor, TextAlignmentOptions.Right);
        SetAnchored(moneyText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -30f), new Vector2(260f, 50f));

        Button closeButton = CreateButton("CloseButton", panelRect, "Close", font, 26f, ButtonColor, uiSprite);
        SetAnchored(closeButton.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -88f), new Vector2(160f, 48f));
        UnityEventTools.AddPersistentListener(closeButton.onClick, shopUI.Close);

        RectTransform scrollRect = CreateRect("ShopScroll", panelRect);
        SetAnchored(scrollRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(780f, 540f));
        AddImage(scrollRect, BodyColor, true, uiSprite);

        ScrollRect scroll = scrollRect.gameObject.AddComponent<ScrollRect>();
        RectTransform viewport = CreateRect("Viewport", scrollRect);
        SetStretch(viewport, 12f, 12f, 40f, 12f);
        viewport.gameObject.AddComponent<RectMask2D>();

        RectTransform content = CreateRect("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;

        VerticalLayoutGroup verticalLayout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        verticalLayout.padding = new RectOffset(8, 8, 8, 8);
        verticalLayout.spacing = 8f;
        verticalLayout.childAlignment = TextAnchor.UpperCenter;
        verticalLayout.childControlWidth = true;
        verticalLayout.childControlHeight = true;
        verticalLayout.childForceExpandWidth = true;
        verticalLayout.childForceExpandHeight = false;

        ContentSizeFitter sizeFitter = content.gameObject.AddComponent<ContentSizeFitter>();
        sizeFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        sizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Scrollbar scrollbar = CreateScrollbar(scrollRect, uiSprite);
        scroll.content = content;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30f;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

        RectTransform inventoryPanel = CreateRect("InventoryPanel", panelRect);
        SetAnchored(inventoryPanel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(1080f, 300f));
        AddImage(inventoryPanel, InventoryColor, true, uiSprite);

        TextMeshProUGUI inventoryTitle = CreateText("InventoryTitle", inventoryPanel, "Inventory", font, 28f, TextColor, TextAlignmentOptions.Left);
        SetAnchored(inventoryTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -12f), new Vector2(300f, 40f));

        TextMeshProUGUI sellHint = CreateText("SellHint", inventoryPanel, "Click to sell one. Hold Shift to sell the stack. Gray items cannot be sold.", font, 20f, MutedTextColor, TextAlignmentOptions.Right);
        SetAnchored(sellHint.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -12f), new Vector2(640f, 40f));

        RectTransform inventoryGrid = CreateRect("InventoryGrid", inventoryPanel);
        SetAnchored(inventoryGrid, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -12f), new Vector2(792f, 248f));

        GridLayoutGroup gridLayout = inventoryGrid.gameObject.AddComponent<GridLayoutGroup>();
        gridLayout.cellSize = new Vector2(64f, 64f);
        gridLayout.spacing = new Vector2(12f, 12f);
        gridLayout.padding = new RectOffset(16, 16, 12, 12);
        gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        gridLayout.constraintCount = InventoryColumns;
        gridLayout.childAlignment = TextAnchor.MiddleCenter;

        for (int i = 0; i < InventorySlotCount; i++)
        {
            CreateInventorySlot(inventoryGrid, i, font, uiSprite);
        }

        SerializedObject serialized = new SerializedObject(shopUI);
        SetObjectReference(serialized, "panel", panel);
        SetObjectReference(serialized, "shopContent", content);
        SetObjectReference(serialized, "inventoryGrid", inventoryGrid);
        SetObjectReference(serialized, "rowPrefab", LoadRowPrefab());
        SetObjectReference(serialized, "playerController", Object.FindFirstObjectByType<PlayerController>());
        SetObjectReference(serialized, "moneyText", moneyText);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(shopUI);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("Shop UI ready: scrollable stock list with sellable inventory grid.");
    }

    // Batch-mode entry point: opens the farm scene, rebuilds the shop, and saves it.
    public static void SetupAndSave()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        Setup();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    // Creates one scene-authored player inventory slot.
    private static void CreateInventorySlot(Transform parent, int index, TMP_FontAsset font, Sprite uiSprite)
    {
        RectTransform slot = CreateRect("ShopInventorySlot_" + index, parent);
        Image background = AddImage(slot, SlotColor, true, uiSprite);
        ShopInventorySlotUI view = slot.gameObject.AddComponent<ShopInventorySlotUI>();

        RectTransform iconRect = CreateRect("Icon", slot);
        SetAnchored(iconRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48f, 48f));
        Image icon = iconRect.gameObject.AddComponent<Image>();
        icon.raycastTarget = false;
        icon.enabled = false;

        TextMeshProUGUI amount = CreateText("Amount", slot, string.Empty, font, 18f, TextColor, TextAlignmentOptions.BottomRight);
        SetAnchored(amount.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-4f, 2f), new Vector2(44f, 22f));

        SerializedObject serialized = new SerializedObject(view);
        SetObjectReference(serialized, "background", background);
        SetObjectReference(serialized, "icon", icon);
        SetObjectReference(serialized, "amountText", amount);
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // Creates the vertical scrollbar for the stock list.
    private static Scrollbar CreateScrollbar(Transform parent, Sprite uiSprite)
    {
        RectTransform root = CreateRect("Scrollbar", parent);
        root.anchorMin = new Vector2(1f, 0f);
        root.anchorMax = new Vector2(1f, 1f);
        root.pivot = new Vector2(1f, 0.5f);
        root.anchoredPosition = new Vector2(-12f, 0f);
        root.sizeDelta = new Vector2(20f, -24f);
        AddImage(root, ScrollbarTrackColor, true, uiSprite);

        Scrollbar scrollbar = root.gameObject.AddComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;

        RectTransform slidingArea = CreateRect("Sliding Area", root);
        SetStretch(slidingArea, 0f, 0f, 0f, 0f);

        RectTransform handle = CreateRect("Handle", slidingArea);
        SetStretch(handle, 0f, 0f, 0f, 0f);
        Image handleImage = AddImage(handle, ScrollbarHandleColor, true, uiSprite);

        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = handleImage;
        scrollbar.value = 1f;
        scrollbar.size = 0.2f;
        return scrollbar;
    }

    // Creates a simple text button with a centered label.
    private static Button CreateButton(string name, Transform parent, string label, TMP_FontAsset font, float size, Color color, Sprite uiSprite)
    {
        RectTransform rect = CreateRect(name, parent);
        Image image = AddImage(rect, color, true, uiSprite);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        TextMeshProUGUI text = CreateText("Text (TMP)", rect, label, font, size, TextColor, TextAlignmentOptions.Center);
        SetStretch(text.rectTransform, 0f, 0f, 0f, 0f);
        return button;
    }

    // Creates a TextMeshPro label with the shared shop styling.
    private static TextMeshProUGUI CreateText(string name, Transform parent, string text, TMP_FontAsset font, float size, Color color, TextAlignmentOptions alignment)
    {
        RectTransform rect = CreateRect(name, parent);
        TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = alignment;
        label.raycastTarget = false;
        return label;
    }

    // Creates an Image on a RectTransform.
    private static Image AddImage(RectTransform rect, Color color, bool raycastTarget, Sprite sprite)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        if (sprite != null)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
        }
        image.color = color;
        image.raycastTarget = raycastTarget;
        return image;
    }

    // Creates an empty UI RectTransform under a parent.
    private static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    // Sets a fixed-size anchored RectTransform.
    private static void SetAnchored(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    // Stretches a RectTransform to its parent with the given margins.
    private static void SetStretch(RectTransform rect, float left, float bottom, float right, float top)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    // Loads the project's TMP font, falling back to one already used in the panel.
    private static TMP_FontAsset LoadFont(GameObject panel)
    {
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null)
        {
            TextMeshProUGUI existing = panel.GetComponentInChildren<TextMeshProUGUI>(true);
            if (existing != null) font = existing.font;
        }
        return font;
    }

    // Loads the built-in UI sprite used by the existing panels.
    private static Sprite LoadUISprite(GameObject panel)
    {
        Sprite sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        if (sprite == null)
        {
            Image panelImage = panel.GetComponent<Image>();
            if (panelImage != null) sprite = panelImage.sprite;
        }
        return sprite;
    }

    // Finds the row prefab used for buy rows.
    private static ShopRowUI LoadRowPrefab()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RowPrefabPath);
        return prefab != null ? prefab.GetComponent<ShopRowUI>() : null;
    }

    // Assigns a serialized object reference if the property exists.
    private static void SetObjectReference(SerializedObject serializedObject, string propertyName, Object value)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property != null) property.objectReferenceValue = value;
    }
}
