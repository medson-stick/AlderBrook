using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Handles inventory and hotbar input from PlayerInput.
public class InventoryInput : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Inventory panel controller opened by Tab.")]
    [SerializeField] private InventoryUI inventoryUI;

    [Tooltip("Controller that owns the active hotbar slot.")]
    [SerializeField] private PlayerToolController toolController;

    private int lastScrollFrame = -1;

    // Re-finds the scene UI after scene loads.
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
        EnsureReferences();
    }

    // Tab toggles the inventory panel. PlayerInput only sends "performed" for buttons.
    public void OnToggleInventory(InputValue value)
    {
        EnsureReferences();
        if (value.isPressed && inventoryUI != null) inventoryUI.Toggle();
    }

    // Number keys 1-0 select the matching hotbar slot.
    public void OnHotbar1(InputValue value) { SelectHotbar(0, value); }
    public void OnHotbar2(InputValue value) { SelectHotbar(1, value); }
    public void OnHotbar3(InputValue value) { SelectHotbar(2, value); }
    public void OnHotbar4(InputValue value) { SelectHotbar(3, value); }
    public void OnHotbar5(InputValue value) { SelectHotbar(4, value); }
    public void OnHotbar6(InputValue value) { SelectHotbar(5, value); }
    public void OnHotbar7(InputValue value) { SelectHotbar(6, value); }
    public void OnHotbar8(InputValue value) { SelectHotbar(7, value); }
    public void OnHotbar9(InputValue value) { SelectHotbar(8, value); }
    public void OnHotbar0(InputValue value) { SelectHotbar(9, value); }

    // Mouse wheel cycles the hotbar while the inventory is closed.
    public void OnHotbarScroll(InputValue value)
    {
        EnsureReferences();
        if (inventoryUI == null || toolController == null || inventoryUI.IsOpen) return;
        if (lastScrollFrame == Time.frameCount) return;

        Vector2 scroll = value.Get<Vector2>();
        if (Mathf.Abs(scroll.y) < 0.01f) return;

        lastScrollFrame = Time.frameCount;
        toolController.CycleSlot(scroll.y > 0f ? -1 : 1);
        inventoryUI.Refresh();
    }

    // Selects a hotbar slot when its number key is pressed.
    private void SelectHotbar(int index, InputValue value)
    {
        EnsureReferences();
        if (value.isPressed && inventoryUI != null) inventoryUI.SelectHotbar(index);
    }

    // Re-finds the scene UI and persistent tool controller when needed.
    private void EnsureReferences()
    {
        if (inventoryUI == null) inventoryUI = InventoryUI.Instance;
        if (toolController != null) return;

        PlayerController player = PlayerController.Instance;
        if (player != null) toolController = player.GetComponent<PlayerToolController>();
        if (toolController == null) toolController = FindFirstObjectByType<PlayerToolController>();
    }
}
