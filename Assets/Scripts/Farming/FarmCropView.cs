using UnityEngine;

// Draws one planted crop and lets the player harvest it with the interact key.
public class FarmCropView : MonoBehaviour, IInteractive
{
    private FarmGrid farm;
    private Vector3Int cell;
    private SpriteRenderer spriteRenderer;

    // Stores the owning grid and cell, then caches the renderer.
    public void Initialize(FarmGrid farmGrid, Vector3Int farmCell)
    {
        if (farmGrid == null) return;

        farm = farmGrid;
        cell = farmCell;

        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null) spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
    }

    // Shows the sprite for the current growth stage.
    public void UpdateVisual(CropData crop, int daysGrown)
    {
        if (spriteRenderer == null) return;
        spriteRenderer.sprite = crop != null ? crop.GetGrowthSprite(daysGrown) : null;
    }

    // Routes the interaction back to the farm grid for harvesting.
    public void OnInteract()
    {
        if (farm != null) farm.Harvest(cell);
    }
}
