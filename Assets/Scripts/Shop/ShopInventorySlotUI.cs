using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Draws one player inventory slot inside the shop and sells it when clicked.
public class ShopInventorySlotUI : MonoBehaviour, IPointerClickHandler
{
    [Header("References")]
    [Tooltip("Slot background image.")]
    [SerializeField] private Image background;

    [Tooltip("Item icon image.")]
    [SerializeField] private Image icon;

    [Tooltip("Stack amount label.")]
    [SerializeField] private TMP_Text amountText;

    [Header("Colors")]
    [Tooltip("Background tint for an empty slot.")]
    [SerializeField] private Color emptyColor = Color.white;

    [Tooltip("Background tint for an item that can be sold.")]
    [SerializeField] private Color sellableColor = Color.white;

    [Tooltip("Background tint for an item that cannot be sold.")]
    [SerializeField] private Color unsellableColor = new Color(0.45f, 0.45f, 0.45f, 1f);

    [Tooltip("Icon tint for an item that cannot be sold.")]
    [SerializeField] private Color unsellableIconColor = new Color(0.45f, 0.45f, 0.45f, 1f);

    private ShopUI shopUI;
    private int slotIndex = -1;

    // Links this slot to an inventory index and the owning shop UI.
    public void Bind(int index, ShopUI owner)
    {
        slotIndex = index;
        shopUI = owner;
    }

    // Paints the slot and disables clicking when the item cannot be sold.
    public void Refresh(ItemStack stack, bool canSell)
    {
        bool hasItem = stack != null && stack.item != null && stack.amount > 0;

        if (background != null)
        {
            background.color = !hasItem ? emptyColor : (canSell ? sellableColor : unsellableColor);
            background.raycastTarget = hasItem && canSell;
        }

        if (icon != null)
        {
            icon.sprite = hasItem ? stack.item.icon : null;
            icon.enabled = hasItem && icon.sprite != null;
            icon.color = hasItem && !canSell ? unsellableIconColor : Color.white;
        }

        if (amountText != null)
        {
            amountText.text = hasItem && stack.amount > 1 ? stack.amount.ToString() : string.Empty;
        }
    }

    // Sells one item from this slot when the player clicks it.
    public void OnPointerClick(PointerEventData eventData)
    {
        if (shopUI != null) shopUI.SellFromSlot(slotIndex);
    }
}
