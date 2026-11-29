using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Builds the map hierarchy (Grid + empty tilemaps + bounds + camera clamp) with one menu click.
public static class MapHierarchySetup
{
    private const string SpriteMaterialGuid = "9dfc825aed78fcd4ba02077103263b40";
    private const string GridName = "Grid";
    private const string GroundName = "Ground";
    private const string ObstaclesName = "Obstacles";
    private const string BoundsName = "MapBounds";

    [MenuItem("Tools/AlderBrook/Setup Map Hierarchy")]
    public static void Setup()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid())
        {
            Debug.LogError("No active scene to set up.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Setup Map Hierarchy");

        Grid grid = GetOrCreateGrid();
        Tilemap ground = GetOrCreateTilemap(grid.transform, GroundName, -20, false);
        GetOrCreateTilemap(grid.transform, ObstaclesName, -15, true);
        MapBounds2D mapBounds = GetOrCreateBounds();

        SerializedObject serializedBounds = new SerializedObject(mapBounds);
        SetObjectReference(serializedBounds, "groundTilemap", ground);
        serializedBounds.ApplyModifiedPropertiesWithoutUndo();

        Camera cam = Camera.main;
        if (cam != null)
        {
            CameraFollow2D follow = cam.GetComponent<CameraFollow2D>();
            if (follow == null) follow = Undo.AddComponent<CameraFollow2D>(cam.gameObject);

            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            SerializedObject serializedFollow = new SerializedObject(follow);
            SetObjectReference(serializedFollow, "target", player != null ? player.transform : null);
            SetObjectReference(serializedFollow, "mapBounds", mapBounds);
            serializedFollow.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(follow);
        }
        else
        {
            Debug.LogWarning("No MainCamera found; camera clamp was not wired.");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Selection.activeGameObject = grid.gameObject;
        Debug.Log("Map hierarchy ready: Grid > Ground/Obstacles (empty tilemaps), MapBounds walls, camera clamp wired.");
    }

    // Finds or creates the Grid parent.
    private static Grid GetOrCreateGrid()
    {
        GameObject existing = GameObject.Find(GridName);
        if (existing == null)
        {
            existing = new GameObject(GridName);
            Undo.RegisterCreatedObjectUndo(existing, "Create Grid");
        }

        Grid grid = existing.GetComponent<Grid>();
        if (grid == null) grid = Undo.AddComponent<Grid>(existing);

        grid.cellSize = new Vector3(1f, 1f, 0f);
        EditorUtility.SetDirty(grid);
        return grid;
    }

    // Finds or creates a Tilemap child with a renderer (and optional 2D colliders).
    private static Tilemap GetOrCreateTilemap(Transform parent, string name, int sortingOrder, bool withCollider)
    {
        Transform existing = parent.Find(name);
        GameObject go;

        if (existing == null)
        {
            go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.transform.SetParent(parent, false);
        }
        else
        {
            go = existing.gameObject;
        }

        Tilemap tilemap = go.GetComponent<Tilemap>();
        if (tilemap == null) tilemap = go.AddComponent<Tilemap>();

        TilemapRenderer tilemapRenderer = go.GetComponent<TilemapRenderer>();
        if (tilemapRenderer == null) tilemapRenderer = go.AddComponent<TilemapRenderer>();
        tilemapRenderer.sortingOrder = sortingOrder;

        Material spriteMaterial = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(SpriteMaterialGuid));
        if (spriteMaterial != null) tilemapRenderer.sharedMaterial = spriteMaterial;

        if (withCollider) EnsureObstacleColliders(go);

        EditorUtility.SetDirty(go);
        EditorUtility.SetDirty(tilemap);
        EditorUtility.SetDirty(tilemapRenderer);
        return tilemap;
    }

    // Adds a static composite collider so painted obstacle tiles block the player.
    private static void EnsureObstacleColliders(GameObject go)
    {
        Rigidbody2D body = go.GetComponent<Rigidbody2D>();
        if (body == null) body = Undo.AddComponent<Rigidbody2D>(go);
        body.bodyType = RigidbodyType2D.Static;

        TilemapCollider2D tileCollider = go.GetComponent<TilemapCollider2D>();
        if (tileCollider == null) tileCollider = Undo.AddComponent<TilemapCollider2D>(go);
        tileCollider.compositeOperation = Collider2D.CompositeOperation.Merge;

        CompositeCollider2D composite = go.GetComponent<CompositeCollider2D>();
        if (composite == null) composite = Undo.AddComponent<CompositeCollider2D>(go);
        composite.geometryType = CompositeCollider2D.GeometryType.Polygons;

        EditorUtility.SetDirty(body);
        EditorUtility.SetDirty(tileCollider);
        EditorUtility.SetDirty(composite);
    }

    // Finds or creates the MapBounds object that holds the map rectangle.
    private static MapBounds2D GetOrCreateBounds()
    {
        GameObject go = GameObject.Find(BoundsName);
        if (go == null)
        {
            go = new GameObject(BoundsName);
            Undo.RegisterCreatedObjectUndo(go, "Create MapBounds");
        }

        MapBounds2D bounds = go.GetComponent<MapBounds2D>();
        if (bounds == null) bounds = Undo.AddComponent<MapBounds2D>(go);

        EditorUtility.SetDirty(bounds);
        return bounds;
    }

    // Assigns a serialized object reference if the property exists.
    private static void SetObjectReference(SerializedObject serializedObject, string propertyName, Object value)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property != null) property.objectReferenceValue = value;
    }
}
