using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

// Handles hotbar selection, tool use, and the target-cell highlight.
public class PlayerToolController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text selectedToolText;
    [SerializeField] private Camera targetCamera;
    [SerializeField] private FarmGrid farmGrid;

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

    private SpriteRenderer highlightRenderer;
    private Material highlightMaterial;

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

    // Toggles the highlight with Left Alt and keeps it on the active cell.
    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.leftAltKey.wasPressedThisFrame)
        {
            highlightEnabled = !highlightEnabled;
        }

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

    // Uses the tool on the farm cell under the mouse.
    private void UseSelectedTool()
    {
        ToolData tool = SelectedTool;
        if (tool == null) return;

        if (farmGrid == null) farmGrid = FarmGrid.Instance;
        if (farmGrid == null || farmGrid.Grid == null) return;

        if (!TryGetCellUnderMouse(out Vector3Int cell)) return;
        if (!IsCellInRange(cell)) return;

        bool usesEnergy = !(tool is SeedItemData) && tool.energyCost > 0;
        if (usesEnergy && PlayerEnergy.Instance != null && PlayerEnergy.Instance.CurrentEnergy < tool.energyCost) return;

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

    // Converts the mouse position into a cell on the farm grid.
    private bool TryGetCellUnderMouse(out Vector3Int cell)
    {
        cell = default;
        if (targetCamera == null) targetCamera = Camera.main;
        if (farmGrid == null) farmGrid = FarmGrid.Instance;
        if (targetCamera == null || Mouse.current == null || farmGrid == null || farmGrid.Grid == null) return false;

        Vector2 screenPosition = Mouse.current.position.ReadValue();
        Vector3 worldPosition = targetCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, -targetCamera.transform.position.z));
        worldPosition.z = 0f;

        cell = farmGrid.Grid.WorldToCell(worldPosition);
        return true;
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
            highlightRenderer.material = highlightMaterial;
        }

        highlightRenderer.enabled = false;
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
