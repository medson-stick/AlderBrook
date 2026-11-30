using UnityEngine;
using UnityEngine.Tilemaps;

// Defines the rectangular walkable area of a scene and builds invisible walls around it.
// If a ground Tilemap is assigned, the bounds auto-fit to the painted ground.
public class MapBounds2D : MonoBehaviour
{
    [Header("Auto-fit")]
    [Tooltip("Painted ground tilemap whose bounds define the walkable area.")]
    [SerializeField] private Tilemap groundTilemap;

    [Tooltip("When enabled, the painted Ground bounds override the manual rectangle.")]
    [SerializeField] private bool useTilemapBounds = true;

    [Header("Map Rectangle (fallback / manual)")]
    [Tooltip("Bottom-left corner used when the Ground tilemap is empty.")]
    [SerializeField] private Vector2 minBounds = new Vector2(-16f, -12f);

    [Tooltip("Top-right corner used when the Ground tilemap is empty.")]
    [SerializeField] private Vector2 maxBounds = new Vector2(16f, 12f);

    [Header("Walls")]
    [Tooltip("Builds four invisible collider walls around the map rectangle.")]
    [SerializeField] private bool buildWalls = true;

    [Tooltip("Thickness of the invisible boundary walls.")]
    [Range(0.1f, 5f)]
    [SerializeField] private float wallThickness = 1f;

    private Vector2 resolvedMin;
    private Vector2 resolvedMax;

    // Bottom-left and top-right edges of the walkable rectangle.
    public Vector2 Min => resolvedMin;
    public Vector2 Max => resolvedMax;

    private Vector2 Center => (resolvedMin + resolvedMax) * 0.5f;
    private Vector2 Size => resolvedMax - resolvedMin;

    private const string WallRootName = "MapWalls";

    // Resolves the bounds, then creates the walls before the first frame.
    private void Awake()
    {
        ResolveBounds();
        if (buildWalls) BuildWalls();
    }

    // Recomputes the walkable rectangle, auto-fitting to the ground tilemap when possible.
    [ContextMenu("Refresh Bounds")]
    public void ResolveBounds()
    {
        if (useTilemapBounds && groundTilemap != null)
        {
            Bounds local = groundTilemap.localBounds;
            if (local.size.x > 0.1f && local.size.y > 0.1f)
            {
                Vector3 worldMin = groundTilemap.transform.TransformPoint(local.min);
                Vector3 worldMax = groundTilemap.transform.TransformPoint(local.max);
                resolvedMin = new Vector2(Mathf.Min(worldMin.x, worldMax.x), Mathf.Min(worldMin.y, worldMax.y));
                resolvedMax = new Vector2(Mathf.Max(worldMin.x, worldMax.x), Mathf.Max(worldMin.y, worldMax.y));
                return;
            }
        }

        resolvedMin = minBounds;
        resolvedMax = maxBounds;
    }

    // Rebuilds the four invisible boundary walls from the current bounds.
    [ContextMenu("Rebuild Walls")]
    public void BuildWalls()
    {
        ResolveBounds();

        Transform old = transform.Find(WallRootName);
        if (old != null)
        {
            if (Application.isPlaying) Destroy(old.gameObject);
            else DestroyImmediate(old.gameObject);
        }

        GameObject root = new GameObject(WallRootName);
        root.transform.SetParent(transform, false);

        float thickness = Mathf.Max(0.1f, wallThickness);
        Vector2 size = Size;
        Vector2 center = Center;

        CreateWall(root.transform, "Wall_Top", new Vector2(center.x, resolvedMax.y + thickness * 0.5f), new Vector2(size.x + thickness * 2f, thickness));
        CreateWall(root.transform, "Wall_Bottom", new Vector2(center.x, resolvedMin.y - thickness * 0.5f), new Vector2(size.x + thickness * 2f, thickness));
        CreateWall(root.transform, "Wall_Left", new Vector2(resolvedMin.x - thickness * 0.5f, center.y), new Vector2(thickness, size.y));
        CreateWall(root.transform, "Wall_Right", new Vector2(resolvedMax.x + thickness * 0.5f, center.y), new Vector2(thickness, size.y));
    }

    // Builds one solid wall collider.
    private static void CreateWall(Transform parent, string name, Vector2 position, Vector2 size)
    {
        GameObject wall = new GameObject(name);
        wall.transform.SetParent(parent, false);
        wall.transform.position = position;

        BoxCollider2D collider = wall.AddComponent<BoxCollider2D>();
        collider.size = size;
    }

    // Draws the map rectangle in the Scene view when selected.
    private void OnDrawGizmosSelected()
    {
        ResolveBounds();
        Gizmos.color = new Color(0.2f, 0.9f, 0.4f, 1f);
        Gizmos.DrawWireCube(new Vector3(Center.x, Center.y, 0f), new Vector3(Size.x, Size.y, 0.1f));
    }
}
