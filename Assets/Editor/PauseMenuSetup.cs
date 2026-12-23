using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds the pause canvas in FarmScene. It survives into other scenes via PersistentUI.
public static class PauseMenuSetup
{
    private const string ScenePath = "Assets/Scenes/FarmScene.unity";
    private const string CanvasName = "PauseCanvas";
    private const string CellPath = "Assets/Sprites/InventoryCell.png";
    private const string CanvasBackgroundPath = "Assets/Sprites/UICanvasBackground.png";
    private const string WhiteSquarePath = "Assets/Sprites/WhiteSquare.png";
    private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

    [MenuItem("Tools/AlderBrook/Setup Pause Menu")]
    public static void Setup()
    {
        Sprite cellSprite = LoadSprite(CellPath);
        Sprite backgroundSprite = LoadSprite(CanvasBackgroundPath);
        Sprite whiteSprite = LoadSprite(WhiteSquarePath);
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

        if (cellSprite == null || backgroundSprite == null)
        {
            Debug.LogError("Could not load InventoryCell.png or UICanvasBackground.png.");
            return;
        }

        RemoveOldCanvas();
        RectTransform canvasRect = CreateCanvas();
        GameObject pauseDim = BuildDim(canvasRect, whiteSprite);

        GameObject pausePanel = BuildPausePanel(canvasRect, backgroundSprite, cellSprite, font);
        GameObject settingsPanel = BuildSettingsPanel(pausePanel.transform, backgroundSprite, cellSprite, whiteSprite, font);
        WireMenu(canvasRect, pauseDim, pausePanel, settingsPanel);

        SaveManager manager = SaveManagerSetup.EnsureSaveManager();
        SaveManagerSetup.AssignCatalogs(manager);

        pauseDim.SetActive(false);
        pausePanel.SetActive(false);
        settingsPanel.SetActive(false);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("Pause menu ready: Escape toggles the UICanvasBackground panel.");
    }

    // Batch-mode entry point: opens FarmScene, builds the pause menu, and saves it.
    public static void SetupFarmSceneAndSave()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Setup();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    // Removes the old pause canvas so the setup can be re-run.
    private static void RemoveOldCanvas()
    {
        GameObject oldCanvas = GameObject.Find(CanvasName);
        if (oldCanvas != null) Undo.DestroyObjectImmediate(oldCanvas);
    }

    // Creates the pause canvas above the HUD but below the fade overlay.
    private static RectTransform CreateCanvas()
    {
        GameObject canvasObject = new GameObject(CanvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasObject, "Create Pause Canvas");

        int uiLayer = LayerMask.NameToLayer("UI");
        if (uiLayer >= 0) canvasObject.layer = uiLayer;

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 80;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        PersistentUI marker = Undo.AddComponent<PersistentUI>(canvasObject);
        SerializedObject serialized = new SerializedObject(marker);
        SerializedProperty id = serialized.FindProperty("persistentId");
        if (id != null) id.stringValue = CanvasName;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        return canvasObject.GetComponent<RectTransform>();
    }

    // Adds a dark overlay behind the panel so the pause menu reads clearly.
    private static GameObject BuildDim(RectTransform canvasRect, Sprite whiteSprite)
    {
        RectTransform dim = CreateRect("PauseDim", canvasRect);
        SetStretch(dim, 0f, 0f, 0f, 0f);

        Image image = dim.gameObject.AddComponent<Image>();
        if (whiteSprite != null) image.sprite = whiteSprite;
        image.type = Image.Type.Simple;
        image.color = new Color(0.04f, 0.03f, 0.02f, 0.6f);
        image.raycastTarget = true;
        return dim.gameObject;
    }

    // Builds the large centered pause panel that covers most of the screen.
    private static GameObject BuildPausePanel(RectTransform canvasRect, Sprite backgroundSprite, Sprite cellSprite, TMP_FontAsset font)
    {
        RectTransform panel = CreateRect("PausePanel", canvasRect);
        SetAnchored(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200f, 760f));

        Image panelImage = panel.gameObject.AddComponent<Image>();
        panelImage.sprite = backgroundSprite;
        panelImage.type = Image.Type.Simple;
        panelImage.color = Color.white;

        TMP_Text title = CreateText("PauseTitle", panel, "Paused", 80, new Color(0.98f, 0.93f, 0.76f, 1f), font);
        title.fontStyle = FontStyles.Bold;
        SetAnchored(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(700f, 120f));

        Button resume = CreateButton("ResumeButton", panel, "Resume", cellSprite, font);
        Button settings = CreateButton("SettingsButton", panel, "Settings", cellSprite, font);
        Button quit = CreateButton("QuitButton", panel, "Quit", cellSprite, font);

        SetAnchored(resume.GetComponent<RectTransform>(), CenterAnchor, CenterAnchor, CenterAnchor, new Vector2(0f, 60f), new Vector2(340f, 90f));
        SetAnchored(settings.GetComponent<RectTransform>(), CenterAnchor, CenterAnchor, CenterAnchor, new Vector2(0f, -50f), new Vector2(340f, 90f));
        SetAnchored(quit.GetComponent<RectTransform>(), CenterAnchor, CenterAnchor, CenterAnchor, new Vector2(0f, -160f), new Vector2(340f, 90f));

        return panel.gameObject;
    }

    // Builds the settings sub-panel with a master volume slider and back button.
    private static GameObject BuildSettingsPanel(Transform parent, Sprite backgroundSprite, Sprite cellSprite, Sprite whiteSprite, TMP_FontAsset font)
    {
        RectTransform panel = CreateRect("SettingsPanel", parent);
        SetAnchored(panel, CenterAnchor, CenterAnchor, CenterAnchor, Vector2.zero, new Vector2(900f, 600f));

        Image panelImage = panel.gameObject.AddComponent<Image>();
        panelImage.sprite = backgroundSprite;
        panelImage.type = Image.Type.Simple;
        panelImage.color = new Color(0.92f, 0.9f, 0.84f, 1f);

        TMP_Text title = CreateText("SettingsTitle", panel, "Settings", 64, new Color(0.22f, 0.14f, 0.07f, 1f), font);
        title.fontStyle = FontStyles.Bold;
        SetAnchored(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(600f, 100f));

        TMP_Text volumeLabel = CreateText("VolumeLabel", panel, "Master Volume", 40, new Color(0.22f, 0.14f, 0.07f, 1f), font);
        SetAnchored(volumeLabel.rectTransform, CenterAnchor, CenterAnchor, CenterAnchor, new Vector2(0f, 90f), new Vector2(500f, 60f));

        Slider slider = CreateSlider(panel, whiteSprite);
        SetAnchored(slider.GetComponent<RectTransform>(), CenterAnchor, CenterAnchor, CenterAnchor, new Vector2(0f, 10f), new Vector2(520f, 40f));

        Button back = CreateButton("BackButton", panel, "Back", cellSprite, font);
        SetAnchored(back.GetComponent<RectTransform>(), CenterAnchor, CenterAnchor, CenterAnchor, new Vector2(0f, -200f), new Vector2(300f, 80f));

        return panel.gameObject;
    }

    // Creates a horizontal slider using the built-in UI sprites.
    private static Slider CreateSlider(RectTransform parent, Sprite whiteSprite)
    {
        RectTransform root = CreateRect("VolumeSlider", parent);
        Slider slider = root.gameObject.AddComponent<Slider>();

        RectTransform background = CreateRect("Background", root);
        SetStretch(background, 0f, 0f, 0f, 0f);
        Image backgroundImage = background.gameObject.AddComponent<Image>();
        backgroundImage.sprite = whiteSprite;
        backgroundImage.color = new Color(0.2f, 0.16f, 0.1f, 0.75f);

        RectTransform fillArea = CreateRect("Fill Area", root);
        SetStretch(fillArea, 10f, 12f, 10f, 12f);
        RectTransform fill = CreateRect("Fill", fillArea);
        SetStretch(fill, 0f, 0f, 0f, 0f);
        Image fillImage = fill.gameObject.AddComponent<Image>();
        fillImage.sprite = whiteSprite;
        fillImage.color = new Color(0.36f, 0.64f, 0.32f, 1f);

        RectTransform handleArea = CreateRect("Handle Slide Area", root);
        SetStretch(handleArea, 10f, 0f, 10f, 0f);
        RectTransform handle = CreateRect("Handle", handleArea);
        handle.sizeDelta = new Vector2(30f, 30f);
        Image handleImage = handle.gameObject.AddComponent<Image>();
        handleImage.sprite = whiteSprite;
        handleImage.color = new Color(0.95f, 0.92f, 0.8f, 1f);

        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handleImage;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        return slider;
    }

    // Adds the PauseMenu component and stores all of its references.
    private static void WireMenu(RectTransform canvasRect, GameObject screenOverlay, GameObject pausePanel, GameObject settingsPanel)
    {
        PauseMenu menu = canvasRect.gameObject.AddComponent<PauseMenu>();

        Button resume = pausePanel.transform.Find("ResumeButton").GetComponent<Button>();
        Button settings = pausePanel.transform.Find("SettingsButton").GetComponent<Button>();
        Button quit = pausePanel.transform.Find("QuitButton").GetComponent<Button>();
        Button back = settingsPanel.transform.Find("BackButton").GetComponent<Button>();
        Slider slider = settingsPanel.transform.Find("VolumeSlider").GetComponent<Slider>();

        SerializedObject serialized = new SerializedObject(menu);
        SetObjectReference(serialized, "pausePanel", pausePanel);
        SetObjectReference(serialized, "settingsPanel", settingsPanel);
        SetObjectReference(serialized, "screenOverlay", screenOverlay);
        SetObjectReference(serialized, "resumeButton", resume);
        SetObjectReference(serialized, "settingsButton", settings);
        SetObjectReference(serialized, "quitButton", quit);
        SetObjectReference(serialized, "backButton", back);
        SetObjectReference(serialized, "firstSelectedButton", resume.gameObject);
        SetObjectReference(serialized, "volumeSlider", slider);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(menu);
    }

    // Creates one inventory-cell button with a centered text label.
    private static Button CreateButton(string name, Transform parent, string label, Sprite cellSprite, TMP_FontAsset font)
    {
        RectTransform rect = CreateRect(name, parent);

        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = cellSprite;
        image.type = Image.Type.Simple;
        image.color = Color.white;

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        TMP_Text text = CreateText(name + "Text", rect, label, 44, new Color(0.22f, 0.14f, 0.07f, 1f), font);
        SetStretch(text.rectTransform, 0f, 0f, 0f, 0f);
        return button;
    }

    // Creates a TMP label under a parent RectTransform.
    private static TMP_Text CreateText(string name, Transform parent, string value, float size, Color color, TMP_FontAsset font)
    {
        RectTransform rect = CreateRect(name, parent);
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.font = font;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    // Creates an empty UI RectTransform under a parent.
    private static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.layer = parent.gameObject.layer;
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

    // Assigns a serialized object reference if the property exists.
    private static void SetObjectReference(SerializedObject serializedObject, string propertyName, Object value)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property != null) property.objectReferenceValue = value;
    }

    private static readonly Vector2 CenterAnchor = new Vector2(0.5f, 0.5f);
}
