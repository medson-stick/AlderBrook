using UnityEngine;
using UnityEngine.UI;
using TMPro;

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

    public void SetupForSell(Shop shop, ItemData item, ShopUI shopUI)
    {
        if (item == null) return;

        SetDisplay(item, item.sellPrice);
        if (actionText != null) actionText.text = "Sell";
        if (actionButton == null) return;

        actionButton.onClick.RemoveAllListeners();
        actionButton.onClick.AddListener(() =>
        {
            shop.Sell(item);
            shopUI.Refresh();
        });
    }

    private void SetDisplay(ItemData item, int price)
    {
        if (item == null) return;

        if (icon != null) icon.sprite = item.icon;
        if (nameText != null) nameText.text = item.itemName;
        if (priceText != null) priceText.text = $"{price}g";
    }
}
