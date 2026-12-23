using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Draws a single inventory slot and forwards clicks/drags to the owning InventoryUI.
// Clicking picks up/places a stack; dragging moves it and drops it on release.
public class InventorySlotUI : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("References")]
    [Tooltip("Slot background image.")]
    [SerializeField] private Image background;

    [Tooltip("Item icon image.")]
    [SerializeField] private Image icon;

    [Tooltip("Stack amount label.")]
    [SerializeField] private TMP_Text amountText;

    [Tooltip("Selection highlight image.")]
    [SerializeField] private Image selection;

    [Header("Colors")]
    [Tooltip("Background tint used when the slot is empty.")]
    [SerializeField] private Color emptyColor = Color.white;

    [Tooltip("Background tint used when the slot holds an item.")]
    [SerializeField] private Color filledColor = Color.white;

    [Tooltip("Color of the active hotbar slot highlight.")]
    [SerializeField] private Color selectionColor = new Color(1f, 0.87f, 0.4f, 0.9f);

    private InventoryUI inventoryUI;
    private int slotIndex = -1;

    public int SlotIndex => slotIndex;

    // Links this slot to its inventory index and owning UI.
    public void Bind(int index, InventoryUI owner)
    {
        slotIndex = index;
        inventoryUI = owner;
    }

    // Enables or disables clicks on this slot.
    public void SetClickable(bool clickable)
    {
        if (background != null) background.raycastTarget = clickable;
    }

    // Left-click to pick up/place; right-click to eat an edible item.
    public void OnPointerClick(PointerEventData eventData)
    {
        if (inventoryUI != null) inventoryUI.HandleSlotClicked(slotIndex, eventData.button);
    }

    // Drag-and-drop: pick up the stack when a left-click drag starts.
    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (inventoryUI != null) inventoryUI.BeginDrag(slotIndex);
    }

    // Needed for drag events; the visual follows the mouse.
    public void OnDrag(PointerEventData eventData) { }

    // Drag-and-drop: drop the held stack on whatever slot is under the cursor.
    public void OnEndDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (inventoryUI == null) return;

        InventorySlotUI target = null;
        if (eventData.pointerCurrentRaycast.gameObject != null)
        {
            target = eventData.pointerCurrentRaycast.gameObject.GetComponentInParent<InventorySlotUI>();
        }

        inventoryUI.EndDrag(target != null ? target.SlotIndex : -1);
    }

    // Paints the slot from a stack and shows whether it is the active hotbar slot.
    public void Refresh(ItemStack stack, bool isSelected)
    {
        bool hasItem = stack != null && stack.item != null && stack.amount > 0;

        if (icon != null)
        {
            icon.sprite = hasItem ? stack.item.icon : null;
            icon.enabled = hasItem && icon.sprite != null;
        }

        if (amountText != null)
        {
            amountText.text = hasItem && stack.amount > 1 ? stack.amount.ToString() : string.Empty;
        }

        if (background != null) background.color = hasItem ? filledColor : emptyColor;

        if (selection != null)
        {
            selection.color = selectionColor;
            selection.enabled = isSelected;
        }
    }
}
