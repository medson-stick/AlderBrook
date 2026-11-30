using UnityEngine;

// Seed item that can also be used as a planting tool.
[CreateAssetMenu(fileName = "NewSeed", menuName = "AlderBrook/Seed")]
public class SeedItemData : ToolData
{
    [Header("Seed")]
    [Tooltip("Crop planted when this seed is used on a tilled cell.")]
    public CropData crop;

    // Plants the crop and consumes one seed.
    public override bool UseOn(FarmGrid farm, Vector3Int cell)
    {
        if (farm == null || crop == null) return false;
        if (!farm.CanPlant(cell)) return false;
        if (PlayerInventory.Instance == null) return false;
        if (!PlayerInventory.Instance.RemoveItem(this, 1)) return false;

        bool planted = farm.Plant(cell, crop);
        if (!planted) PlayerInventory.Instance.AddItem(this, 1);
        return planted;
    }
}
