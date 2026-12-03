using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Owns the tile-based farm. Ground stays painted once; tilled and watered soil
// are swapped on the FarmSoil tilemap, and crops are spawned as objects on top.
public class FarmGrid : MonoBehaviour
{
    [Header("Tilemaps")]
    [Tooltip("Grid that owns the tilemaps.")]
    [SerializeField] private Grid grid;

    [Tooltip("Tilemap that renders untilled, tilled, and watered soil.")]
    [SerializeField] private Tilemap soilTilemap;

    [Header("Grass Ground")]
    [Tooltip("Base ground tilemap. Tilling only succeeds where a tillable ground tile is painted.")]
    [SerializeField] private Tilemap groundTilemap;

    [Tooltip("Ground tiles the hoe can till. Leave empty to accept any painted ground tile.")]
    [SerializeField] private TileBase[] tillableGroundTiles;

    [Header("Soil Tiles")]
    [Tooltip("Tile painted after a cell is tilled.")]
    [SerializeField] private TileBase tilledTile;

    [Tooltip("Tile painted while a tilled cell is watered.")]
    [SerializeField] private TileBase wateredTile;

    [Tooltip("Tile painted when tilled soil reverts to regular dirt.")]
    [SerializeField] private TileBase untilledTile;

    [Header("Soil Decay")]
    [Tooltip("Chance for empty, unwatered tilled soil to revert to dirt when a day ends.")]
    [Range(0f, 1f)]
    [SerializeField] private float revertChance = 0.25f;

    [Header("Crops")]
    [Tooltip("Parent transform for spawned crop objects.")]
    [SerializeField] private Transform cropRoot;

    [Tooltip("Material used by spawned crop sprites.")]
    [SerializeField] private Material cropMaterial;

    [Tooltip("Sorting order for spawned crop sprites.")]
    [SerializeField] private int cropSortingOrder = 0;

    // All tilled cells, keyed by tilemap cell.
    private readonly Dictionary<Vector3Int, FarmCell> cells = new Dictionary<Vector3Int, FarmCell>();

    // Single scene instance used by tools and crop views.
    public static FarmGrid Instance { get; private set; }

    // Grid used to convert cells to world positions.
    public Grid Grid => grid;

    // Per-cell farm data, keyed by tilemap cell.
    private class FarmCell
    {
        public CropData crop;
        public int daysGrown;
        public bool wateredToday;
        public FarmCropView view;
    }

    // Stores the singleton and resolves missing references.
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (grid == null && soilTilemap != null) grid = soilTilemap.layoutGrid;
        if (grid == null) grid = GetComponentInParent<Grid>();
        if (grid == null) Debug.LogError("FarmGrid needs a Grid reference.", this);

        if (grid != null)
        {
            if (soilTilemap == null) soilTilemap = FindChildTilemap(grid.transform, "FarmSoil");
            if (groundTilemap == null) groundTilemap = FindChildTilemap(grid.transform, "Ground");
        }

        if (cropRoot == null && grid != null) cropRoot = grid.transform.Find("FarmCrops");

        if (cropRoot == null)
        {
            GameObject root = new GameObject("FarmCrops");
            root.transform.SetParent(transform, false);
            cropRoot = root.transform;
        }

        if (soilTilemap == null)
        {
            Debug.LogWarning("FarmGrid has no FarmSoil tilemap. Run Tools > AlderBrook > Setup Farm Tilemap.", this);
        }
    }

    // Finds a tilemap child by name when a serialized reference is missing.
    private static Tilemap FindChildTilemap(Transform parent, string name)
    {
        Transform child = parent.Find(name);
        return child != null ? child.GetComponent<Tilemap>() : null;
    }

    // Subscribes to the daily growth tick.
    private void OnEnable()
    {
        GameEvents.NewDay.AddListener(OnNewDay);
    }

    // Removes the daily growth listener.
    private void OnDisable()
    {
        GameEvents.NewDay.RemoveListener(OnNewDay);
    }

    // True when the cell is tilled and empty.
    public bool CanPlant(Vector3Int cell)
    {
        return cells.TryGetValue(cell, out FarmCell farmCell) && farmCell.crop == null;
    }

    // True when the hoe can turn this grass/ground cell into tilled soil.
    public bool CanTill(Vector3Int cell)
    {
        if (cells.ContainsKey(cell)) return false;
        return IsTillableGround(cell);
    }

    // Checks the base ground tilemap so only painted grass can be tilled.
    private bool IsTillableGround(Vector3Int cell)
    {
        if (groundTilemap == null) return true;

        TileBase groundTile = groundTilemap.GetTile(cell);
        if (groundTile == null) return false;

        if (tillableGroundTiles == null || tillableGroundTiles.Length == 0) return true;

        for (int i = 0; i < tillableGroundTiles.Length; i++)
        {
            if (tillableGroundTiles[i] == groundTile) return true;
        }

        return false;
    }

    // True when a planted crop has finished growing.
    private bool IsReadyToHarvest(Vector3Int cell)
    {
        if (!cells.TryGetValue(cell, out FarmCell farmCell) || farmCell.crop == null) return false;
        return farmCell.daysGrown >= farmCell.crop.daysToGrow;
    }

    // Tills an untilled grass cell by adding farm data and drawing the soil tile.
    public bool Till(Vector3Int cell)
    {
        if (!CanTill(cell)) return false;

        if (soilTilemap == null)
        {
            Debug.LogWarning("FarmGrid cannot till because no FarmSoil tilemap is assigned.", this);
            return false;
        }

        cells.Add(cell, new FarmCell());
        RefreshSoil(cell);
        return true;
    }

    // Waters a tilled cell once per day.
    public bool Water(Vector3Int cell)
    {
        if (!cells.TryGetValue(cell, out FarmCell farmCell) || farmCell.wateredToday) return false;

        farmCell.wateredToday = true;
        RefreshSoil(cell);
        return true;
    }

    // Plants a crop on an empty tilled cell and creates its view object.
    public bool Plant(Vector3Int cell, CropData crop)
    {
        if (crop == null) return false;
        if (!cells.TryGetValue(cell, out FarmCell farmCell) || farmCell.crop != null) return false;

        farmCell.crop = crop;
        farmCell.daysGrown = 0;
        farmCell.view = CreateCropView(cell);
        if (farmCell.view == null)
        {
            farmCell.crop = null;
            return false;
        }

        farmCell.view.UpdateVisual(crop, farmCell.daysGrown);
        return true;
    }

    // Harvests a ready crop and leaves the cell tilled.
    public bool Harvest(Vector3Int cell)
    {
        if (!IsReadyToHarvest(cell)) return false;

        FarmCell farmCell = cells[cell];
        if (PlayerInventory.Instance != null)
        {
            if (!PlayerInventory.Instance.CanAddItem(farmCell.crop)) return false;
            PlayerInventory.Instance.AddItem(farmCell.crop, farmCell.crop.harvestYield);
        }

        if (farmCell.view != null) Destroy(farmCell.view.gameObject);
        farmCell.view = null;
        farmCell.crop = null;
        farmCell.daysGrown = 0;
        farmCell.wateredToday = false;
        RefreshSoil(cell);
        return true;
    }

    // Grows watered crops, reverts neglected soil, then clears daily watered flags.
    private void OnNewDay(int day)
    {
        List<Vector3Int> revertedCells = null;

        foreach (KeyValuePair<Vector3Int, FarmCell> pair in cells)
        {
            FarmCell farmCell = pair.Value;
            bool hadCrop = farmCell.crop != null;
            bool wasWatered = farmCell.wateredToday;

            if (hadCrop && wasWatered) farmCell.daysGrown++;
            farmCell.wateredToday = false;

            if (!hadCrop && !wasWatered && Random.value < revertChance)
            {
                if (revertedCells == null) revertedCells = new List<Vector3Int>();
                revertedCells.Add(pair.Key);
                continue;
            }

            RefreshSoil(pair.Key);
            if (farmCell.view != null) farmCell.view.UpdateVisual(farmCell.crop, farmCell.daysGrown);
        }

        if (revertedCells == null) return;

        foreach (Vector3Int cell in revertedCells)
        {
            cells.Remove(cell);
            if (soilTilemap != null) soilTilemap.SetTile(cell, untilledTile);
        }
    }

    // Paints the tilled or watered tile for one cell.
    private void RefreshSoil(Vector3Int cell)
    {
        if (soilTilemap == null || !cells.TryGetValue(cell, out FarmCell farmCell)) return;

        TileBase tile = farmCell.wateredToday ? wateredTile : tilledTile;
        soilTilemap.SetTile(cell, tile);
    }

    // Spawns the interactive crop object on a tilled cell.
    private FarmCropView CreateCropView(Vector3Int cell)
    {
        if (grid == null) return null;

        GameObject cropObject = new GameObject("Crop_" + cell.x + "_" + cell.y);
        cropObject.transform.SetParent(cropRoot, false);
        cropObject.transform.position = grid.GetCellCenterWorld(cell);

        int interactableLayer = LayerMask.NameToLayer("Interactable");
        if (interactableLayer >= 0) cropObject.layer = interactableLayer;

        SpriteRenderer spriteRenderer = cropObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sortingOrder = cropSortingOrder;
        if (cropMaterial != null) spriteRenderer.sharedMaterial = cropMaterial;

        BoxCollider2D trigger = cropObject.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = Vector2.one;

        FarmCropView view = cropObject.AddComponent<FarmCropView>();
        view.Initialize(this, cell);
        return view;
    }
}
