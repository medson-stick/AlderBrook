using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds the title scene: grass background, title text, and the three menu buttons.
public static class TitleSceneSetup
{
    private const string ScenePath = "Assets/Scenes/TitleScene.unity";
    private const string CanvasName = "TitleCanvas";
    private const string GrassPath = "Assets/Sprites/TempGrass.png";
    private const string CellPath = "Assets/Sprites/InventoryCell.png";
    private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

    [MenuItem("Tools/AlderBrook/Setup Title Scene")]
    public static void Setup()
    {
        Scene scene = OpenOrCreateScene();
        Sprite grassSprite = LoadSprite(GrassPath);
        Sprite cellSprite = LoadSprite(CellPath);
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

        if (grassSprite == null || cellSprite == null || font == null)
        {
            Debug.LogError("Missing TempGrass, InventoryCell, or LiberationSans SDF.");
            return;
        }

        RemoveOldCanvas();
        EnsureCamera();
        EnsureEventSystem();
        RectTransform canvasRect = CreateCanvas();
        BuildBackground(canvasRect, grassSprite);
        BuildTitle(canvasRect, font);
        TitleMenu menu = BuildButtons(canvasRect, cellSprite, font);

        SaveManager manager = SaveManagerSetup.EnsureSaveManager();
        SaveManagerSetup.AssignCatalogs(manager);
        EditorUtility.SetDirty(menu);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("Title scene ready: TempGrass background with Play, Resume, and Quit buttons.");
    }

    // Batch-mode entry point used by the menu setup pipeline.
    public static void SetupAndSave()
    {
        Setup();
    }

    private static Scene OpenOrCreateScene()
    {
        SceneAsset asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        if (asset != null) return EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }

    // Removes the old canvas so the setup can be run more than once.
    private static void RemoveOldCanvas()
    {
        GameObject oldCanvas = GameObject.Find(CanvasName);
        if (oldCanvas != null) Undo.DestroyObjectImmediate(oldCanvas);
    }

    // Adds a simple camera when the scene does not have one.
    private static void EnsureCamera()
    {
        if (Camera.main != null) return;

        GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        Undo.RegisterCreatedObjectUndo(cameraObject, "Create Title Camera");
        cameraObject.tag = "MainCamera";

        Camera camera = cameraObject.GetComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.16f, 0.26f, 0.16f, 1f);
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
    }

    // Adds an EventSystem using the new Input System's UI module.
    private static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;

        GameObject eventObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        Undo.RegisterCreatedObjectUndo(eventObject, "Create Title EventSystem");
    }

    // Creates the full-screen canvas shared by every title element.
    private static RectTransform CreateCanvas()
    {
        GameObject canvasObject = new GameObject(CanvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasObject, "Create Title Canvas");

        int uiLayer = LayerMask.NameToLayer("UI");
        if (uiLayer >= 0) canvasObject.layer = uiLayer;

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 0;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        return canvasObject.GetComponent<RectTransform>();
    }

    // Stretches the temp grass sprite across the whole screen.
    private static void BuildBackground(RectTransform canvasRect, Sprite grassSprite)
    {
        RectTransform background = CreateRect("Background", canvasRect);
        SetStretch(background, 0f, 0f, 0f, 0f);

        Image image = background.gameObject.AddComponent<Image>();
        image.sprite = grassSprite;
        image.type = Image.Type.Tiled;
        image.color = Color.white;
        image.raycastTarget = false;
    }

    // Adds the game name near the top middle of the screen.
    private static void BuildTitle(RectTransform canvasRect, TMP_FontAsset font)
    {
        TMP_Text title = CreateText("TitleText", canvasRect, "AlderBrook", 120, new Color(1f, 0.95f, 0.76f, 1f), font);
        title.fontStyle = FontStyles.Bold;

        RectTransform rect = title.rectTransform;
        SetAnchored(rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(1200f, 180f));
    }

    // Creates Play, Resume, and Quit stacked over the bottom middle.
    private static TitleMenu BuildButtons(RectTransform canvasRect, Sprite cellSprite, TMP_FontAsset font)
    {
        Button play = CreateButton("PlayButton", canvasRect, "Play", cellSprite, font);
        Button resume = CreateButton("ResumeButton", canvasRect, "Resume", cellSprite, font);
        Button quit = CreateButton("QuitButton", canvasRect, "Quit", cellSprite, font);

        SetAnchored(play.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 260f), new Vector2(360f, 90f));
        SetAnchored(resume.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(360f, 90f));
        SetAnchored(quit.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(360f, 90f));

        TitleMenu menu = canvasRect.gameObject.AddComponent<TitleMenu>();
        SerializedObject serialized = new SerializedObject(menu);
        SetObjectReference(serialized, "playButton", play);
        SetObjectReference(serialized, "resumeButton", resume);
        SetObjectReference(serialized, "quitButton", quit);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return menu;
    }

    // Creates one inventory-cell button with a centered text label.
    private static Button CreateButton(string name, RectTransform parent, string label, Sprite cellSprite, TMP_FontAsset font)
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
    private static TMP_Text CreateText(string name, RectTransform parent, string value, float size, Color color, TMP_FontAsset font)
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

    // Makes the title scene the first scene in the build list.
    private static void AddToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));

        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
        {
            if (scene.path != ScenePath) scenes.Add(scene);
        }

        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
