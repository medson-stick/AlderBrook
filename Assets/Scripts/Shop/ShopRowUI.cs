using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Controls one row in the shop list.
public class ShopRowUI : MonoBehaviour
{
    [Header("Row UI")]
    [Tooltip("Item icon.")]
    [SerializeField] private Image icon;

    [Tooltip("Item name label.")]
    [SerializeField] private TMP_Text nameText;

    [Tooltip("Price label.")]
    [SerializeField] private TMP_Text priceText;

    [Tooltip("Buy or Sell label.")]
    [SerializeField] private TMP_Text actionText;

    [Tooltip("Button that performs the buy or sell action.")]
    [SerializeField] private Button actionButton;

    // Fills the row and hooks the buy button to this shop.
    public void SetupForBuy(Shop shop, ItemData item, ShopUI shopUI)
    {
        if (item == null) return;

        SetDisplay(item, item.buyPrice);
        if (actionText != null) actionText.text = "Buy";
        if (actionButton == null) return;

        actionButton.onClick.RemoveAllListeners();
        actionButton.onClick.AddListener(() =>
        {
            shop.Buy(item);
            shopUI.Refresh();
        });
    }

    // Copies the item icon, name, and price into the row labels.
    private void SetDisplay(ItemData item, int price)
    {
        if (item == null) return;

        if (icon != null) icon.sprite = item.icon;
        if (nameText != null) nameText.text = item.itemName;
        if (priceText != null) priceText.text = $"{price}g";
    }
}
