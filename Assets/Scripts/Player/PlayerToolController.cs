using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Handles hotbar selection, tool use, the swing animation, and the target-cell highlight.
public class PlayerToolController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Optional label showing the active hotbar item.")]
    [SerializeField] private TMP_Text selectedToolText;

    [Tooltip("Camera used to convert the mouse position into world space.")]
    [SerializeField] private Camera targetCamera;

    [Tooltip("Farm grid used for tool actions. Found at runtime when left empty.")]
    [SerializeField] private FarmGrid farmGrid;

    [Header("Farm Props")]
    [Tooltip("Layers that contain clearable farm props.")]
    [SerializeField] private LayerMask propLayer = 1 << 6;

    private readonly Collider2D[] propHits = new Collider2D[4];
    private ContactFilter2D propFilter;

    [Header("Tool Targeting")]
    [Tooltip("Active hotbar slot index.")]
    [SerializeField] private int selectedSlotIndex;

    [Tooltip("How far from the player a tool can reach, in world units.")]
    [Range(0.5f, 4f)]
    [SerializeField] private float toolRange = 1.5f;

    [Header("Tile Highlight")]
    [Tooltip("Turns the yellow target-cell highlight on or off while playing.")]
    [SerializeField] private bool highlightEnabled = true;

    [Tooltip("Color of the target-cell outline.")]
    [SerializeField] private Color highlightColor = new Color(1f, 0.9f, 0.2f, 0.9f);

    [Tooltip("Sorting order of the highlight, above soil and below crops.")]
    [SerializeField] private int highlightSortingOrder = -5;

    [Header("Tool Swing")]
    [Tooltip("Seconds the swing animation plays. Movement is locked for this long.")]
    [Range(0.1f, 1f)]
    [SerializeField] private float swingDuration = 0.35f;

    [Tooltip("Distance from the player the tool icon sweeps, in world units.")]
    [Range(0.2f, 1.5f)]
    [SerializeField] private float swingRadius = 0.65f;

    [Tooltip("Scale applied to the tool icon during the swing.")]
    [Range(0.5f, 6f)]
    [SerializeField] private float swingIconScale = 2f;

    [Tooltip("Sorting order of the swing icon, above the player.")]
    [SerializeField] private int swingSortingOrder = 5;

    private SpriteRenderer highlightRenderer;
    private Material highlightMaterial;
    private SpriteRenderer swingRenderer;
    private bool isSwinging;
    private float swingTimer;
    private float swingSide = 1f;
    private Vector3 swingPivotOffset;

    // Index of the currently selected hotbar slot.
    public int SelectedSlotIndex => selectedSlotIndex;

    // The active slot's item only works as a tool when it is ToolData.
    public ToolData SelectedTool
    {
        get
        {
            if (PlayerInventory.Instance == null) return null;
            return PlayerInventory.Instance.GetItem(selectedSlotIndex) as ToolData;
        }
    }

    // Caches the camera and farm grid.
    private void Awake()
    {
        if (targetCamera == null) targetCamera = Camera.main;
        if (farmGrid == null) farmGrid = FarmGrid.Instance;
        CreateHighlight();
        CreateSwingVisual();

        if (propLayer.value == 0)
        {
            int worldLayer = LayerMask.NameToLayer("World");
            if (worldLayer >= 0) propLayer = 1 << worldLayer;
        }

        propFilter = new ContactFilter2D();
        propFilter.useLayerMask = true;
        propFilter.layerMask = propLayer;
        propFilter.useTriggers = true;
    }

    // Selects the starting hotbar slot.
    private void Start()
    {
        SelectSlot(selectedSlotIndex);
    }

    // Re-finds scene-specific references after a scene load.
    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (isSwinging) EndSwing();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (targetCamera == null) targetCamera = Camera.main;
        if (farmGrid == null) farmGrid = FarmGrid.Instance;
        if (selectedToolText == null) selectedToolText = FindHotbarLabel();
        UpdateToolLabel();
    }

    // Finds the hotbar label in the current scene, if one exists.
    private static TMP_Text FindHotbarLabel()
    {
        GameObject labelObject = GameObject.Find("HotbarLabel");
        return labelObject != null ? labelObject.GetComponent<TMP_Text>() : null;
    }

    // Toggles the highlight with Left Alt and updates the swing/highlight.
    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.leftAltKey.wasPressedThisFrame)
        {
            highlightEnabled = !highlightEnabled;
        }

        if (isSwinging) UpdateSwing();
        UpdateHighlight();
    }

    // Uses the selected tool when Attack is pressed.
    public void OnAttack(InputValue value)
    {
        if (!value.isPressed) return;
        if (InventoryUI.Instance != null && InventoryUI.Instance.IsOpen) return;
        UseSelectedTool();
    }

    // Makes a hotbar slot active and refreshes the tool name label.
    public void SelectSlot(int index)
    {
        selectedSlotIndex = Mathf.Clamp(index, 0, PlayerInventory.HotbarSize - 1);
        UpdateToolLabel();
    }

    // Cycles through the hotbar row with wrap-around.
    public void CycleSlot(int direction)
    {
        int next = (selectedSlotIndex + direction + PlayerInventory.HotbarSize) % PlayerInventory.HotbarSize;
        SelectSlot(next);
    }

    // Updates the optional active item name label.
    private void UpdateToolLabel()
    {
        if (selectedToolText == null) return;

        ItemData item = PlayerInventory.Instance != null ? PlayerInventory.Instance.GetItem(selectedSlotIndex) : null;
        selectedToolText.text = item != null ? item.itemName : string.Empty;
    }

    // Swings the selected tool and applies it to the farm cell under the mouse.
    private void UseSelectedTool()
    {
        if (isSwinging) return;

        ToolData tool = SelectedTool;
        if (tool == null) return;

        bool usesEnergy = !(tool is SeedItemData) && tool.energyCost > 0;
        if (usesEnergy && PlayerEnergy.Instance != null && PlayerEnergy.Instance.CurrentEnergy < tool.energyCost) return;

        bool hasCell = TryGetCellUnderMouse(out Vector3Int cell);
        Vector3 aimPoint = hasCell ? farmGrid.Grid.GetCellCenterWorld(cell) : GetMouseWorldPosition();
        StartSwing(tool, aimPoint);

        if (!hasCell) return;
        if (!IsCellInRange(cell)) return;

        FarmProp prop = FindPropAt(cell);
        if (prop != null)
        {
            if (prop.TryHit(tool.kind) && usesEnergy && PlayerEnergy.Instance != null)
            {
                PlayerEnergy.Instance.SpendEnergy(tool.energyCost);
            }
            return;
        }

        if (!tool.UseOn(farmGrid, cell)) return;
        if (usesEnergy && PlayerEnergy.Instance != null) PlayerEnergy.Instance.SpendEnergy(tool.energyCost);
    }

    // True when the target cell is close enough to the player to use a tool.
    private bool IsCellInRange(Vector3Int cell)
    {
        if (farmGrid == null || farmGrid.Grid == null) return false;

        Vector3 cellCenter = farmGrid.Grid.GetCellCenterWorld(cell);
        return Vector2.Distance(transform.position, cellCenter) <= toolRange;
    }

    // Finds a clearable prop under the target cell, if any.
    private FarmProp FindPropAt(Vector3Int cell)
    {
        if (farmGrid == null || farmGrid.Grid == null) return null;

        Vector3 center = farmGrid.Grid.GetCellCenterWorld(cell);
        int count = Physics2D.OverlapBox(center, new Vector2(0.85f, 0.85f), 0f, propFilter, propHits);
        for (int i = 0; i < count; i++)
        {
            if (propHits[i] == null) continue;

            FarmProp prop = propHits[i].GetComponent<FarmProp>();
            if (prop != null) return prop;
        }
        return null;
    }

    // Converts the mouse position into a cell on the farm grid.
    private bool TryGetCellUnderMouse(out Vector3Int cell)
    {
        cell = default;
        if (farmGrid == null) farmGrid = FarmGrid.Instance;
        if (farmGrid == null || farmGrid.Grid == null) return false;
        if (targetCamera == null) targetCamera = Camera.main;
        if (targetCamera == null || Mouse.current == null) return false;

        cell = farmGrid.Grid.WorldToCell(GetMouseWorldPosition());
        return true;
    }

    // Returns the mouse position in world space for tool aiming.
    private Vector3 GetMouseWorldPosition()
    {
        if (targetCamera == null) targetCamera = Camera.main;
        if (targetCamera == null || Mouse.current == null) return transform.position;

        Vector2 screenPosition = Mouse.current.position.ReadValue();
        Vector3 worldPosition = targetCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, -targetCamera.transform.position.z));
        worldPosition.z = 0f;
        return worldPosition;
    }

    // Starts the swing animation and locks movement until it finishes.
    private void StartSwing(ToolData tool, Vector3 aimPoint)
    {
        if (swingRenderer == null) return;

        isSwinging = true;
        swingTimer = swingDuration;
        swingSide = aimPoint.x < transform.position.x ? -1f : 1f;

        swingRenderer.sprite = tool.icon;
        swingRenderer.enabled = swingRenderer.sprite != null;
        swingRenderer.color = Color.white;
        swingPivotOffset = tool.icon != null ? (Vector3)tool.icon.bounds.center * swingIconScale : Vector3.zero;

        PlayerController player = PlayerController.Instance;
        if (player != null)
        {
            player.SetMovementLocked(true);
            player.FaceDirection(swingSide);
        }
    }

    // Sweeps the tool icon in an arc and ends the swing when the timer runs out.
    private void UpdateSwing()
    {
        swingTimer -= Time.deltaTime;
        float progress = swingDuration <= 0f ? 1f : 1f - Mathf.Clamp01(swingTimer / swingDuration);

        if (swingRenderer != null)
        {
            float sweep = Mathf.Lerp(70f, -70f, progress);
            float angle = swingSide > 0f ? sweep : 180f - sweep;
            float radians = angle * Mathf.Deg2Rad;
            Quaternion rotation = Quaternion.Euler(0f, 0f, angle - 90f);

            Vector3 arc = new Vector3(Mathf.Cos(radians), Mathf.Sin(radians), 0f) * swingRadius;
            swingRenderer.transform.localPosition = arc + rotation * swingPivotOffset;
            swingRenderer.transform.localRotation = rotation;

            Color color = swingRenderer.color;
            color.a = 1f - progress * progress;
            swingRenderer.color = color;
        }

        if (swingTimer <= 0f) EndSwing();
    }

    // Hides the swing visual and gives movement back to the player.
    private void EndSwing()
    {
        isSwinging = false;
        swingTimer = 0f;

        if (swingRenderer != null)
        {
            swingRenderer.enabled = false;
            swingRenderer.color = Color.white;
        }

        PlayerController player = PlayerController.Instance;
        if (player != null) player.SetMovementLocked(false);
    }

    // Creates the yellow outline used to show the active farm cell.
    private void CreateHighlight()
    {
        GameObject highlightObject = new GameObject("TileHighlight");
        highlightObject.transform.SetParent(transform, false);
        highlightObject.transform.localScale = Vector3.one * 0.95f;

        highlightRenderer = highlightObject.AddComponent<SpriteRenderer>();
        highlightRenderer.sprite = CreateHighlightSprite();
        highlightRenderer.color = highlightColor;
        highlightRenderer.sortingOrder = highlightSortingOrder;

        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader != null)
        {
            highlightMaterial = new Material(shader);
            highlightRenderer.sharedMaterial = highlightMaterial;
        }

        highlightRenderer.enabled = false;
    }

    // Creates the tool icon that sweeps during a swing. Hidden until needed.
    private void CreateSwingVisual()
    {
        GameObject swingObject = new GameObject("ToolSwing");
        swingObject.transform.SetParent(transform, false);
        swingObject.transform.localScale = Vector3.one * swingIconScale;

        swingRenderer = swingObject.AddComponent<SpriteRenderer>();
        swingRenderer.sortingOrder = swingSortingOrder;
        if (highlightMaterial != null) swingRenderer.sharedMaterial = highlightMaterial;
        swingRenderer.color = Color.white;
        swingRenderer.enabled = false;
    }

    // Builds a 32x32 outline sprite so the highlight frames one tile.
    private static Sprite CreateHighlightSprite()
    {
        const int size = 32;
        const int thickness = 2;
        Texture2D texture = new Texture2D(size, size);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool edge = x < thickness || y < thickness || x >= size - thickness || y >= size - thickness;
                texture.SetPixel(x, y, edge ? Color.white : Color.clear);
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
    }

    // Shows the outline on the active cell when the highlight is enabled.
    private void UpdateHighlight()
    {
        if (highlightRenderer == null) return;

        if (farmGrid == null) farmGrid = FarmGrid.Instance;
        if (targetCamera == null) targetCamera = Camera.main;

        bool inventoryOpen = InventoryUI.Instance != null && InventoryUI.Instance.IsOpen;
        bool gamePaused = Time.timeScale == 0f;

        if (!highlightEnabled || inventoryOpen || gamePaused || SelectedTool == null || farmGrid == null || farmGrid.Grid == null)
        {
            highlightRenderer.enabled = false;
            return;
        }

        if (!TryGetCellUnderMouse(out Vector3Int cell) || !IsCellInRange(cell))
        {
            highlightRenderer.enabled = false;
            return;
        }

        highlightRenderer.transform.position = farmGrid.Grid.GetCellCenterWorld(cell);
        highlightRenderer.enabled = true;
    }

    // Frees the runtime sprite and material created for the highlight.
    private void OnDestroy()
    {
        if (isSwinging && PlayerController.Instance != null)
        {
            PlayerController.Instance.SetMovementLocked(false);
        }

        if (highlightRenderer != null && highlightRenderer.sprite != null)
        {
            Destroy(highlightRenderer.sprite.texture);
            Destroy(highlightRenderer.sprite);
        }

        if (highlightMaterial != null) Destroy(highlightMaterial);
    }

    // Draws the tool radius around the player in the Scene view.
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.3f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, Mathf.Max(0f, toolRange));
    }
}
