using UnityEngine;

// Stores the basic data for one item.
[CreateAssetMenu(fileName = "NewItem", menuName = "AlderBrook/Item")]
public class ItemData : ScriptableObject
{
    [Header("Display")]
    [Tooltip("Name shown in the inventory and shop.")]
    public string itemName;

    [Tooltip("Icon shown in the inventory and shop.")]
    public Sprite icon;

    [Header("Economy")]
    [Tooltip("Money the shop charges for one of this item.")]
    public int buyPrice = 20;

    [Tooltip("Money received when selling one of this item.")]
    public int sellPrice = 10;

    [Header("Food")]
    [Tooltip("Energy restored when eaten. 0 means the item cannot be eaten.")]
    [Min(0)]
    public int energyRestore;
}
