using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

// Handles hotbar slot selection and using the active item/tool on farm cells.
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
    }

    // Selects the starting hotbar slot.
    private void Start()
    {
        SelectSlot(selectedSlotIndex);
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
        tool.UseOn(farmGrid, cell);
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
        if (targetCamera == null || Mouse.current == null || farmGrid == null || farmGrid.Grid == null) return false;

        Vector2 screenPosition = Mouse.current.position.ReadValue();
        Vector3 worldPosition = targetCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, -targetCamera.transform.position.z));
        worldPosition.z = 0f;

        cell = farmGrid.Grid.WorldToCell(worldPosition);
        return true;
    }

    // Draws the tool radius around the player in the Scene view.
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.3f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, Mathf.Max(0f, toolRange));
    }
}
