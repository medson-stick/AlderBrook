using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds the scene-authored energy bar in the bottom-left corner.
public static class EnergyUISetup
{
    private const string CanvasName = "EnergyCanvas";
    private const string EnergyBarPath = "Assets/Sprites/EnergyBar.png";
    private const float BarWidth = 76f;
    private const float BarHeight = 392f;

    [MenuItem("Tools/AlderBrook/Setup Energy UI")]
    public static void Setup()
    {
        Sprite energySprite = LoadEnergyBarSprite();
        Sprite uiSprite = LoadUISprite();
        if (energySprite == null)
        {
            Debug.LogError("Could not load Assets/Sprites/EnergyBar.png.");
            return;
        }

        GameObject canvasObject = GameObject.Find(CanvasName);
        if (canvasObject == null)
        {
            canvasObject = new GameObject(CanvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            Undo.RegisterCreatedObjectUndo(canvasObject, "Create Energy Canvas");
        }

        int uiLayer = LayerMask.NameToLayer("UI");
        if (uiLayer >= 0) canvasObject.layer = uiLayer;

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        if (canvas == null) canvas = Undo.AddComponent<Canvas>(canvasObject);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = Undo.AddComponent<CanvasScaler>(canvasObject);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        for (int i = canvasRect.childCount - 1; i >= 0; i--)
        {
            Undo.DestroyObjectImmediate(canvasRect.GetChild(i).gameObject);
        }

        RectTransform barRoot = CreateRect("EnergyBar", canvasRect);
        SetAnchored(barRoot, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 24f), new Vector2(BarWidth, BarHeight));

        RectTransform fillRect = CreateRect("Fill", barRoot);
        SetStretch(fillRect, 16f, 15f, 17f, 77f);
        Image fillImage = fillRect.gameObject.AddComponent<Image>();
        fillImage.sprite = uiSprite;
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Vertical;
        fillImage.fillOrigin = (int)Image.OriginVertical.Bottom;
        fillImage.fillAmount = 1f;
        fillImage.color = new Color(0.32f, 0.78f, 0.32f, 1f);
        fillImage.raycastTarget = false;

        RectTransform frameRect = CreateRect("Frame", barRoot);
        SetStretch(frameRect, 0f, 0f, 0f, 0f);
        Image frameImage = frameRect.gameObject.AddComponent<Image>();
        frameImage.sprite = energySprite;
        frameImage.type = Image.Type.Simple;
        frameImage.preserveAspect = false;
        frameImage.raycastTarget = false;

        PlayerEnergy energy = GetOrCreatePlayerEnergy();
        EnergyUI energyUI = Undo.AddComponent<EnergyUI>(barRoot.gameObject);

        SerializedObject serialized = new SerializedObject(energyUI);
        SetObjectReference(serialized, "fillImage", fillImage);
        SetObjectReference(serialized, "playerEnergy", energy);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(energyUI);

        ToolSetup.Setup();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("Energy UI ready: bottom-left vertical bar with color thresholds.");
    }

    // Batch-mode entry point: opens the farm scene, builds the bar, and saves it.
    public static void SetupAndSave()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        Setup();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    // Finds the player's energy component or adds one to the Player.
    private static PlayerEnergy GetOrCreatePlayerEnergy()
    {
        PlayerEnergy energy = Object.FindFirstObjectByType<PlayerEnergy>();
        if (energy == null)
        {
            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            if (player == null)
            {
                Debug.LogWarning("No PlayerController found; add PlayerEnergy manually.");
                return null;
            }

            energy = Undo.AddComponent<PlayerEnergy>(player.gameObject);
        }

        // Update older 100-energy components to the new 300 default.
        SerializedObject serialized = new SerializedObject(energy);
        SerializedProperty maxEnergy = serialized.FindProperty("maxEnergy");
        SerializedProperty startingEnergy = serialized.FindProperty("startingEnergy");
        if (maxEnergy != null && maxEnergy.intValue < 300) maxEnergy.intValue = 300;
        if (startingEnergy != null && startingEnergy.intValue < 300) startingEnergy.intValue = 300;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(energy);
        return energy;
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

    // Loads the first sprite from the EnergyBar texture.
    private static Sprite LoadEnergyBarSprite()
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(EnergyBarPath);
        foreach (Object asset in assets)
        {
            if (asset is Sprite sprite) return sprite;
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(EnergyBarPath);
    }

    // Loads the built-in UI sprite used for the fill.
    private static Sprite LoadUISprite()
    {
        return AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
    }

    // Assigns a serialized object reference if the property exists.
    private static void SetObjectReference(SerializedObject serializedObject, string propertyName, Object value)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property != null) property.objectReferenceValue = value;
    }
}
