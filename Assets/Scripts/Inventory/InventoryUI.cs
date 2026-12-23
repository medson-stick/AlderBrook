using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Displays the player's 3x10 inventory grid and the always-visible hotbar row.
// Slot visuals are authored in the scene; this fills them and handles moving items.
public class InventoryUI : MonoBehaviour
{
    // Single scene instance used by interaction and tool scripts.
    public static InventoryUI Instance { get; private set; }

    [Header("Scene References")]
    [Tooltip("Full inventory panel shown when the inventory is open.")]
    [SerializeField] private GameObject panel;

    [Tooltip("Always-visible hotbar row root.")]
    [SerializeField] private Transform hotbarRoot;

    [Tooltip("Full 3x10 inventory grid root.")]
    [SerializeField] private Transform gridRoot;

    [Tooltip("Selects the active hotbar slot.")]
    [SerializeField] private PlayerToolController toolController;

    [Header("Held Item")]
    [Tooltip("Visual that follows the mouse while dragging a stack.")]
    [SerializeField] private GameObject heldItemRoot;

    [Tooltip("Icon shown on the held item visual.")]
    [SerializeField] private Image heldItemIcon;

    [Tooltip("Amount label shown on the held item visual.")]
    [SerializeField] private TMP_Text heldItemAmount;

    private InventorySlotUI[] hotbarSlots;
    private InventorySlotUI[] gridSlots;
    private RectTransform heldItemRect;
    private ItemStack heldStack;
    private bool isOpen;

    public bool IsOpen => isOpen;

    // Finds the inventory slots and prepares the held item visual.
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (hotbarRoot != null)
        {
            hotbarSlots = hotbarRoot.GetComponentsInChildren<InventorySlotUI>(true);
            for (int i = 0; i < hotbarSlots.Length; i++) hotbarSlots[i].Bind(i, this);
        }

        if (gridRoot != null)
        {
            gridSlots = gridRoot.GetComponentsInChildren<InventorySlotUI>(true);
            for (int i = 0; i < gridSlots.Length; i++) gridSlots[i].Bind(i, this);
        }

        if (heldItemRoot != null) heldItemRect = heldItemRoot.GetComponent<RectTransform>();
        UpdateHeldVisual();
    }

    // Subscribes to inventory changes and hides the full grid at startup.
    private void Start()
    {
        EnsureToolController();
        if (PlayerInventory.Instance != null) PlayerInventory.Instance.onInventoryChanged.AddListener(Refresh);

        Close();
        Refresh();
    }

    // Prefers the tool controller on the persistent Player.
    private void EnsureToolController()
    {
        if (toolController != null) return;

        PlayerController player = PlayerController.Instance;
        if (player != null) toolController = player.GetComponent<PlayerToolController>();
        if (toolController == null) toolController = FindFirstObjectByType<PlayerToolController>();
    }

    // Removes the inventory listener when the UI is destroyed.
    private void OnDestroy()
    {
        if (PlayerInventory.Instance != null) PlayerInventory.Instance.onInventoryChanged.RemoveListener(Refresh);
    }

    private void Update()
    {
        // The held visual only needs per-frame work while a stack is being dragged.
        if (heldStack == null) return;
        UpdateHeldVisual();
    }

    public void Toggle()
    {
        if (isOpen) Close();
        else Open();
    }

    // Shows the full inventory grid without stopping player movement.
    public void Open()
    {
        if (isOpen) return;
        if (Time.timeScale == 0f) return;

        isOpen = true;
        if (panel != null) panel.SetActive(true);
        SetSlotsClickable(true);
        Refresh();
    }

    // Hides the full inventory grid and returns any item still being moved.
    public void Close()
    {
        if (heldStack != null) ReturnHeldStack();

        isOpen = false;
        if (panel != null) panel.SetActive(false);
        SetSlotsClickable(false);
        UpdateHeldVisual();
    }

    // Makes a hotbar slot the active item and repaints the slots.
    public void SelectHotbar(int index)
    {
        if (toolController != null) toolController.SelectSlot(index);
        Refresh();
    }

    // Left-click: pick up, place, or swap the clicked stack.
    public void HandleSlotClicked(int index)
    {
        HandleSlotClicked(index, PointerEventData.InputButton.Left);
    }

    // Right-click an edible item to eat one and restore energy.
    public void HandleSlotClicked(int index, PointerEventData.InputButton button)
    {
        if (PlayerInventory.Instance == null) return;

        if (button == PointerEventData.InputButton.Right)
        {
            if (isOpen && heldStack == null) TryEat(index);
            return;
        }

        if (!isOpen) return;

        if (heldStack == null)
        {
            ItemStack stack = PlayerInventory.Instance.GetStack(index);
            if (stack == null || stack.item == null) return;

            heldStack = PlayerInventory.Instance.TakeStack(index);
        }
        else
        {
            PlaceHeldInto(index);
        }

        Refresh();
        UpdateHeldVisual();
    }

    // Eats one edible item from the slot and restores its energy value.
    private void TryEat(int index)
    {
        ItemStack stack = PlayerInventory.Instance.GetStack(index);
        if (stack == null || stack.item == null || stack.item.energyRestore <= 0) return;
        if (PlayerEnergy.Instance == null) return;
        if (PlayerEnergy.Instance.CurrentEnergy >= PlayerEnergy.Instance.MaxEnergy) return;

        ItemData item = stack.item;
        if (!PlayerInventory.Instance.RemoveFromSlot(index, 1)) return;

        PlayerEnergy.Instance.RestoreEnergy(item.energyRestore);
        Refresh();
        UpdateHeldVisual();
    }

    // Drag-and-drop: called when a drag starts on a slot.
    public void BeginDrag(int index)
    {
        if (!isOpen || PlayerInventory.Instance == null || heldStack != null) return;

        ItemStack stack = PlayerInventory.Instance.GetStack(index);
        if (stack == null || stack.item == null) return;

        heldStack = PlayerInventory.Instance.TakeStack(index);
        Refresh();
        UpdateHeldVisual();
    }

    // Drag-and-drop: called when the mouse is released. Target index is -1 when not over a slot.
    public void EndDrag(int targetIndex)
    {
        if (heldStack == null) return;

        if (targetIndex < 0) ReturnHeldStack();
        else PlaceHeldInto(targetIndex);

        Refresh();
        UpdateHeldVisual();
    }

    // Repaints every hotbar and grid slot from the current inventory data.
    public void Refresh()
    {
        if (PlayerInventory.Instance == null) return;
        EnsureToolController();

        if (toolController != null) toolController.SelectSlot(toolController.SelectedSlotIndex);
        int selected = toolController != null ? toolController.SelectedSlotIndex : 0;

        if (hotbarSlots != null)
        {
            for (int i = 0; i < hotbarSlots.Length && i < PlayerInventory.HotbarSize; i++)
            {
                hotbarSlots[i].Refresh(PlayerInventory.Instance.GetStack(i), i == selected);
            }
        }

        if (gridSlots != null)
        {
            for (int i = 0; i < gridSlots.Length && i < PlayerInventory.SlotCount; i++)
            {
                gridSlots[i].Refresh(PlayerInventory.Instance.GetStack(i), i == selected);
            }
        }
    }

    // Places the held stack into a slot, swapping with anything already there.
    private void PlaceHeldInto(int index)
    {
        if (heldStack == null || PlayerInventory.Instance == null) return;

        ItemStack target = PlayerInventory.Instance.GetStack(index);

        if (target == null)
        {
            PlayerInventory.Instance.SetStack(index, heldStack);
            heldStack = null;
        }
        else
        {
            PlayerInventory.Instance.SetStack(index, heldStack);
            heldStack = target;
        }
    }

    private void SetSlotsClickable(bool clickable)
    {
        if (hotbarSlots != null)
        {
            foreach (InventorySlotUI slot in hotbarSlots) slot.SetClickable(clickable);
        }

        if (gridSlots != null)
        {
            foreach (InventorySlotUI slot in gridSlots) slot.SetClickable(clickable);
        }
    }

    // Puts a held stack back into the inventory so closing never loses items.
    private void ReturnHeldStack()
    {
        if (heldStack == null) return;
        if (PlayerInventory.Instance != null) PlayerInventory.Instance.AddItem(heldStack.item, heldStack.amount);
        heldStack = null;
    }

    // Keeps the dragged item centered on the mouse while a stack is held.
    private void UpdateHeldVisual()
    {
        if (heldItemRoot == null) return;

        bool holding = heldStack != null && heldStack.item != null;

        if (holding && !heldItemRoot.activeSelf) heldItemRoot.transform.SetAsLastSibling();
        heldItemRoot.SetActive(holding);
        if (!holding) return;

        if (heldItemIcon != null)
        {
            heldItemIcon.sprite = heldStack.item.icon;
            heldItemIcon.enabled = heldItemIcon.sprite != null;
        }

        if (heldItemAmount != null)
        {
            heldItemAmount.text = heldStack.amount > 1 ? heldStack.amount.ToString() : string.Empty;
        }

        if (heldItemRect != null && Mouse.current != null && transform is RectTransform)
        {
            RectTransform canvasRect = (RectTransform)transform;
            Canvas canvas = canvasRect.GetComponent<Canvas>();
            Camera eventCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera
                : null;

            Vector2 screen = Mouse.current.position.ReadValue();
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(canvasRect, screen, eventCamera, out Vector3 worldPoint))
            {
                heldItemRect.position = worldPoint;
            }
        }
    }
}
