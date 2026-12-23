using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Temporary farm debris scatterer. This is the seed for the later world
// generator: swap the spawn area and seed for real world-gen passes.
public class FarmPropSpawner : MonoBehaviour
{
    [Header("Prop Prefabs")]
    [Tooltip("Prefabs chosen when scattering props. Each prefab carries its own spawn weight.")]
    [SerializeField] private FarmProp[] propPrefabs;

    [Header("Placement")]
    [Tooltip("Grid used for cell positions. Found at runtime when empty.")]
    [SerializeField] private Grid grid;

    [Tooltip("Farm grid used to avoid soil/crops. Found at runtime when empty.")]
    [SerializeField] private FarmGrid farmGrid;

    [Tooltip("Cell rectangle where props may spawn (xMin, yMin, width, height).")]
    [SerializeField] private RectInt spawnArea = new RectInt(-14, -11, 29, 23);

    [Tooltip("Number of props to place.")]
    [Min(0)]
    [SerializeField] private int spawnCount = 18;

    [Tooltip("Seed for the layout. The same seed gives the same prop layout.")]
    [SerializeField] private int randomSeed = 1337;

    [Tooltip("Random cell attempts before the spawner gives up.")]
    [Min(1)]
    [SerializeField] private int maxPlacementAttempts = 300;

    [Header("Clearing")]
    [Tooltip("Never spawn a prop on a FarmSoil cell.")]
    [SerializeField] private bool avoidFarmSoil = true;

    [Tooltip("Cells kept clear around the player spawn.")]
    [Min(0)]
    [SerializeField] private int playerClearRadius = 2;

    [Tooltip("Cells kept clear around the bed.")]
    [Min(0)]
    [SerializeField] private int bedClearRadius = 2;

    [Tooltip("Cells kept clear around the shop.")]
    [Min(0)]
    [SerializeField] private int shopClearRadius = 2;

    [Tooltip("Layers checked for existing colliders before placing a prop.")]
    [SerializeField] private LayerMask occupancyLayers = ~0;

    [Header("Lifetime")]
    [Tooltip("Spawn props when the scene starts.")]
    [SerializeField] private bool spawnOnStart = true;

    [Tooltip("Parent for spawned props. Created at runtime when empty.")]
    [SerializeField] private Transform propRoot;

    private readonly Collider2D[] occupancyHits = new Collider2D[8];
    private ContactFilter2D occupancyFilter;
    private bool hasSpawned;

    // Builds the overlap filter and finds the grid/farm/root references.
    private void Awake()
    {
        if (occupancyLayers.value == 0) occupancyLayers = ~0;

        occupancyFilter = new ContactFilter2D();
        occupancyFilter.useLayerMask = true;
        occupancyFilter.layerMask = occupancyLayers;
        occupancyFilter.useTriggers = true;

        if (grid == null) grid = FindFirstObjectByType<Grid>();
        if (farmGrid == null) farmGrid = FarmGrid.Instance;
        if (farmGrid == null) farmGrid = FindFirstObjectByType<FarmGrid>();

        if (propRoot == null)
        {
            GameObject root = new GameObject("FarmProps");
            root.transform.SetParent(transform, false);
            propRoot = root.transform;
        }
    }

    // Waits one frame so arrival spawn points and other Start methods finish.
    private IEnumerator Start()
    {
        if (!spawnOnStart) yield break;
        yield return null;
        SpawnProps();
    }

    // Scatters props once using the configured seed and spawn area.
    [ContextMenu("Spawn Props")]
    public void SpawnProps()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("FarmPropSpawner only scatters props in Play mode.", this);
            return;
        }
        if (hasSpawned) return;

        if (grid == null)
        {
            Debug.LogWarning("FarmPropSpawner needs a Grid.", this);
            return;
        }
        if (propPrefabs == null || propPrefabs.Length == 0)
        {
            Debug.LogWarning("FarmPropSpawner has no prop prefabs.", this);
            return;
        }

        hasSpawned = true;
        string sceneName = gameObject.scene.name;
        System.Random rng = new System.Random(randomSeed);
        HashSet<Vector3Int> used = new HashSet<Vector3Int>();
        BlockProtectedCells(used);

        int placed = 0;
        int attempts = 0;
        while (placed < spawnCount && attempts < maxPlacementAttempts)
        {
            attempts++;

            Vector3Int cell = new Vector3Int(
                rng.Next(spawnArea.xMin, spawnArea.xMax),
                rng.Next(spawnArea.yMin, spawnArea.yMax),
                0);

            if (used.Contains(cell)) continue;
            if (avoidFarmSoil && farmGrid != null && farmGrid.HasSoil(cell)) continue;
            if (FarmPropStateStore.IsCleared(sceneName, cell)) continue;
            if (IsOccupied(cell)) continue;

            FarmProp prefab = PickPrefab(rng);
            if (prefab == null) continue;

            Vector3 position = grid.GetCellCenterWorld(cell);
            FarmProp prop = Instantiate(prefab, position, Quaternion.identity, propRoot);
            prop.Initialize(cell, sceneName);
            used.Add(cell);
            placed++;
        }

        if (placed < spawnCount)
        {
            Debug.LogWarning("FarmPropSpawner placed " + placed + " of " + spawnCount + " props.", this);
        }
    }

    // Clears this scene's spawned props and cleared-cell memory for iteration.
    [ContextMenu("Respawn Props")]
    public void RespawnProps()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("FarmPropSpawner only scatters props in Play mode.", this);
            return;
        }

        StartCoroutine(RespawnRoutine());
    }

    // Destroys the old props, waits a frame for their colliders, then respawns.
    private IEnumerator RespawnRoutine()
    {
        if (propRoot != null)
        {
            for (int i = propRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(propRoot.GetChild(i).gameObject);
            }
        }

        FarmPropStateStore.ClearScene(gameObject.scene.name);
        hasSpawned = false;
        yield return null;
        SpawnProps();
    }

    // Reserves soil, player, bed, shop, and transition cells before scattering.
    private void BlockProtectedCells(HashSet<Vector3Int> used)
    {
        if (avoidFarmSoil && farmGrid != null)
        {
            for (int x = spawnArea.xMin; x < spawnArea.xMax; x++)
            {
                for (int y = spawnArea.yMin; y < spawnArea.yMax; y++)
                {
                    Vector3Int cell = new Vector3Int(x, y, 0);
                    if (farmGrid.HasSoil(cell)) used.Add(cell);
                }
            }
        }

        PlayerController player = PlayerController.Instance;
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (player != null) BlockAround(used, grid.WorldToCell(player.transform.position), playerClearRadius);

        Bed bed = FindFirstObjectByType<Bed>();
        if (bed != null) BlockAround(used, grid.WorldToCell(bed.transform.position), bedClearRadius);

        Shop shop = FindFirstObjectByType<Shop>();
        if (shop != null) BlockAround(used, grid.WorldToCell(shop.transform.position), shopClearRadius);

        SceneTransitionTrigger[] transitions = FindObjectsByType<SceneTransitionTrigger>(FindObjectsSortMode.None);
        foreach (SceneTransitionTrigger transition in transitions)
        {
            BlockAround(used, grid.WorldToCell(transition.transform.position), 1);
        }
    }

    // Adds a square of cells around a point to the blocked set.
    private static void BlockAround(HashSet<Vector3Int> used, Vector3Int center, int radius)
    {
        for (int x = -radius; x <= radius; x++)
        {
            for (int y = -radius; y <= radius; y++)
            {
                used.Add(new Vector3Int(center.x + x, center.y + y, 0));
            }
        }
    }

    // True when any collider already occupies the candidate cell.
    private bool IsOccupied(Vector3Int cell)
    {
        Vector3 center = grid.GetCellCenterWorld(cell);
        int count = Physics2D.OverlapBox(center, new Vector2(0.85f, 0.85f), 0f, occupancyFilter, occupancyHits);
        return count > 0;
    }

    // Weighted random prefab choice.
    private FarmProp PickPrefab(System.Random rng)
    {
        int total = 0;
        foreach (FarmProp prefab in propPrefabs)
        {
            if (prefab != null) total += prefab.SpawnWeight;
        }
        if (total <= 0) return null;

        int roll = rng.Next(0, total);
        foreach (FarmProp prefab in propPrefabs)
        {
            if (prefab == null) continue;

            roll -= prefab.SpawnWeight;
            if (roll < 0) return prefab;
        }
        return null;
    }
}
