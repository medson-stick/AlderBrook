using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Builds the Stardew-style farm: a FarmSoil tilemap plus a FarmGrid that owns
// all per-cell soil, watering, and crop state.
public static class FarmTilemapSetup
{
    private const string SpriteMaterialGuid = "9dfc825aed78fcd4ba02077103263b40";
    private const string TileFolder = "Assets/Tilemaps/Tiles";
    private const string GroundName = "Ground";
    private const string ObstaclesName = "Obstacles";
    private const string FarmSoilName = "FarmSoil";
    private const string FarmGridName = "FarmGrid";
    private const string CropsName = "FarmCrops";
    private const string TempGrassPath = "Assets/Sprites/TempGrass.png";
    private const string FallbackGrassPath = "Assets/Sprites/Grass.png";
    private const string GrassName = "Grass";
    private const int GrassTileSize = 32;
    private const int GrassVariantColumns = 4;
    private const int GrassVariantRows = 4;
    private const int GrassStartX = 3072;
    private const int GrassStartY = 3520;
    private const int GroundMinX = -15;
    private const int GroundMaxX = 15;
    private const int GroundMinY = -12;
    private const int GroundMaxY = 12;

    [MenuItem("Tools/AlderBrook/Setup Farm Tilemap")]
    public static void Setup()
    {
        MapHierarchySetup.Setup();

        Scene scene = SceneManager.GetActiveScene();
        Grid grid = Object.FindFirstObjectByType<Grid>();
        if (grid == null)
        {
            Debug.LogError("No Grid found. Run Tools > AlderBrook > Setup Map Hierarchy first.");
            return;
        }

        AlignGridOrigin(grid);
        EnsureTileFolder();

        Sprite untilledSprite = LoadSprite("Assets/Sprites/SoilUntilled.png");
        Sprite tilledSprite = LoadSprite("Assets/Sprites/SoilTilled.png");
        Sprite wateredSprite = LoadSprite("Assets/Sprites/SoilWatered.png");

        Tile untilledTile = CreateOrLoadTile("SoilUntilled", untilledSprite);
        Tile tilledTile = CreateOrLoadTile("SoilTilled", tilledSprite);
        Tile wateredTile = CreateOrLoadTile("SoilWatered", wateredSprite);

        Tilemap soil = GetOrCreateTilemap(grid.transform, FarmSoilName, -10);

        Transform crops = GetOrCreateChild(grid.transform, CropsName);
        FarmGrid farmGrid = GetOrCreateFarmGrid(grid, soil, untilledTile, tilledTile, wateredTile, crops);

        WireToolController(farmGrid);
        SetupGrassGround(grid, farmGrid);

        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = farmGrid.gameObject;
        Debug.Log("Farm tilemap ready. Grass ground is painted, and till/water swap FarmSoil tiles.");
    }

    // Batch-mode entry point: opens the farm scene, runs setup, and saves it.
    public static void SetupAndSave()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        Setup();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    // Matches the tile grid to the existing sprite layout when the map is still blank.
    private static void AlignGridOrigin(Grid grid)
    {
        Tilemap ground = FindTilemap(grid.transform, GroundName);
        Tilemap obstacles = FindTilemap(grid.transform, ObstaclesName);
        bool alreadyPainted = (ground != null && ground.GetUsedTilesCount() > 0) ||
                              (obstacles != null && obstacles.GetUsedTilesCount() > 0);

        if (alreadyPainted)
        {
            Debug.LogWarning("Grid origin left unchanged because Ground/Obstacles already contain tiles.");
            return;
        }

        Vector3 origin = new Vector3(-0.5f, -0.5f, 0f);
        if (grid.transform.position == origin) return;

        Undo.RecordObject(grid.transform, "Align Grid Origin");
        grid.transform.position = origin;
        EditorUtility.SetDirty(grid.transform);
        Debug.Log("Grid origin set to (-0.5, -0.5) so tile centers land on whole world coordinates and match the existing sprite layout.");
    }

    // Creates only the folders the tile assets need.
    private static void EnsureTileFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Tilemaps")) AssetDatabase.CreateFolder("Assets", "Tilemaps");
        if (!AssetDatabase.IsValidFolder(TileFolder)) AssetDatabase.CreateFolder("Assets/Tilemaps", "Tiles");
    }

    // Loads a sprite asset and warns instead of failing silently.
    private static Sprite LoadSprite(string path)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) Debug.LogWarning("Missing sprite: " + path);
        return sprite;
    }

    // Creates the soil Tile asset once, then reuses it on later runs.
    private static Tile CreateOrLoadTile(string name, Sprite sprite)
    {
        string path = TileFolder + "/" + name + ".asset";
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);

        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.name = name;
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.None;
            AssetDatabase.CreateAsset(tile, path);
            return tile;
        }

        if (tile.sprite == null && sprite != null)
        {
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.None;
            EditorUtility.SetDirty(tile);
        }

        return tile;
    }

    // Finds a tilemap child by name.
    private static Tilemap FindTilemap(Transform parent, string name)
    {
        Transform child = parent.Find(name);
        return child != null ? child.GetComponent<Tilemap>() : null;
    }

    // Finds or creates a Tilemap child with a renderer but no collider.
    private static Tilemap GetOrCreateTilemap(Transform parent, string name, int sortingOrder)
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
        if (tilemap == null) tilemap = Undo.AddComponent<Tilemap>(go);

        TilemapRenderer renderer = go.GetComponent<TilemapRenderer>();
        if (renderer == null) renderer = Undo.AddComponent<TilemapRenderer>(go);
        renderer.sortingOrder = sortingOrder;

        Material spriteMaterial = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(SpriteMaterialGuid));
        if (spriteMaterial != null) renderer.sharedMaterial = spriteMaterial;

        EditorUtility.SetDirty(tilemap);
        EditorUtility.SetDirty(renderer);
        return tilemap;
    }

    // Finds or creates a child transform used as a parent for spawned crops.
    private static Transform GetOrCreateChild(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null) return existing;

        GameObject go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    // Finds or creates the FarmGrid object and assigns all of its serialized references.
    private static FarmGrid GetOrCreateFarmGrid(Grid grid, Tilemap soil, Tile untilledTile, Tile tilledTile, Tile wateredTile, Transform crops)
    {
        GameObject go = GameObject.Find(FarmGridName);
        if (go == null)
        {
            go = new GameObject(FarmGridName);
            Undo.RegisterCreatedObjectUndo(go, "Create FarmGrid");
        }

        FarmGrid farmGrid = go.GetComponent<FarmGrid>();
        if (farmGrid == null) farmGrid = Undo.AddComponent<FarmGrid>(go);

        Material spriteMaterial = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(SpriteMaterialGuid));

        SerializedObject serialized = new SerializedObject(farmGrid);
        SetObjectReference(serialized, "grid", grid);
        SetObjectReference(serialized, "soilTilemap", soil);
        SetObjectReference(serialized, "tilledTile", tilledTile);
        SetObjectReference(serialized, "wateredTile", wateredTile);
        SetObjectReference(serialized, "untilledTile", untilledTile);
        SetObjectReference(serialized, "cropRoot", crops);
        SetObjectReference(serialized, "cropMaterial", spriteMaterial);

        SerializedProperty sortOrder = serialized.FindProperty("cropSortingOrder");
        if (sortOrder != null) sortOrder.intValue = 0;

        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(farmGrid);
        return farmGrid;
    }

    // Creates grass tiles and paints the Ground so the hoe has grass to till.
    private static void SetupGrassGround(Grid grid, FarmGrid farmGrid)
    {
        TileBase[] grassTiles = CreateOrLoadGrassTiles();
        if (grassTiles == null || grassTiles.Length == 0)
        {
            Debug.LogWarning("Grass setup skipped because no grass sprite could be loaded.");
            return;
        }

        Tilemap ground = FindTilemap(grid.transform, GroundName);
        if (ground == null)
        {
            Debug.LogWarning("Grass setup skipped because no Ground tilemap exists.");
            return;
        }

        PaintGround(ground, grassTiles);
        WireFarmGridGround(farmGrid, ground, grassTiles);
        EditorUtility.SetDirty(ground);
        Debug.Log("Grass ground ready: Ground painted with " + grassTiles.Length + " grass tile variants.");
    }

    // Loads the TempGrass sprites and creates one Tile asset per variant.
    private static TileBase[] CreateOrLoadGrassTiles()
    {
        Sprite[] sprites = LoadTempGrassSprites();
        if (sprites == null || sprites.Length == 0)
        {
            Sprite fallback = LoadSprite(FallbackGrassPath);
            if (fallback == null) return null;
            sprites = new[] { fallback };
        }

        TileBase[] tiles = new TileBase[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
        {
            tiles[i] = CreateOrLoadGrassTile(GrassName + "_" + i, sprites[i]);
        }
        return tiles;
    }

    // Creates the grass Tile asset once, then reuses it on later runs.
    private static TileBase CreateOrLoadGrassTile(string name, Sprite sprite)
    {
        string path = TileFolder + "/" + name + ".asset";
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);

        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.name = name;
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.None;
            AssetDatabase.CreateAsset(tile, path);
            return tile;
        }

        if (tile.sprite != sprite)
        {
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.None;
            EditorUtility.SetDirty(tile);
        }
        return tile;
    }

    // Slices a small block out of TempGrass so it can repeat as 32px tiles.
    private static Sprite[] LoadTempGrassSprites()
    {
        TextureImporter importer = AssetImporter.GetAtPath(TempGrassPath) as TextureImporter;
        if (importer == null) return null;

        int variantCount = GrassVariantColumns * GrassVariantRows;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = GrassTileSize;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = 4096;

        SpriteMetaData[] sheet = new SpriteMetaData[variantCount];
        for (int row = 0; row < GrassVariantRows; row++)
        {
            for (int column = 0; column < GrassVariantColumns; column++)
            {
                int index = row * GrassVariantColumns + column;
                sheet[index] = new SpriteMetaData
                {
                    name = GrassName + "_" + index,
                    rect = new Rect(GrassStartX + column * GrassTileSize, GrassStartY + row * GrassTileSize, GrassTileSize, GrassTileSize),
                    alignment = (int)SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f)
                };
            }
        }

        importer.spritesheet = sheet;
        importer.SaveAndReimport();

        Sprite[] sprites = new Sprite[variantCount];
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(TempGrassPath);
        for (int i = 0; i < variantCount; i++)
        {
            string spriteName = GrassName + "_" + i;
            foreach (Object asset in assets)
            {
                if (asset is Sprite sprite && sprite.name == spriteName)
                {
                    sprites[i] = sprite;
                    break;
                }
            }
        }

        for (int i = 0; i < sprites.Length; i++)
        {
            if (sprites[i] == null)
            {
                Debug.LogWarning("Could not read grass sprite " + i + " from " + TempGrassPath + ".");
                return null;
            }
        }
        return sprites;
    }

    // Fills empty Ground cells with a deterministic mix of grass variants.
    private static void PaintGround(Tilemap ground, TileBase[] grassTiles)
    {
        for (int x = GroundMinX; x <= GroundMaxX; x++)
        {
            for (int y = GroundMinY; y <= GroundMaxY; y++)
            {
                Vector3Int cell = new Vector3Int(x, y, 0);
                if (ground.GetTile(cell) != null) continue;

                int hash = (x * 73856093) ^ (y * 19349663);
                int variant = (hash & 0x7fffffff) % grassTiles.Length;
                ground.SetTile(cell, grassTiles[variant]);
            }
        }
    }

    // Tells FarmGrid which ground tiles count as tillable grass.
    private static void WireFarmGridGround(FarmGrid farmGrid, Tilemap ground, TileBase[] grassTiles)
    {
        if (farmGrid == null) return;

        SerializedObject serialized = new SerializedObject(farmGrid);
        SetObjectReference(serialized, "groundTilemap", ground);

        SerializedProperty tiles = serialized.FindProperty("tillableGroundTiles");
        if (tiles != null)
        {
            tiles.arraySize = grassTiles.Length;
            for (int i = 0; i < grassTiles.Length; i++)
            {
                tiles.GetArrayElementAtIndex(i).objectReferenceValue = grassTiles[i];
            }
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(farmGrid);
    }

    // Points the player's tool controller at the new grid.
    private static void WireToolController(FarmGrid farmGrid)
    {
        PlayerToolController controller = Object.FindFirstObjectByType<PlayerToolController>();
        if (controller == null)
        {
            Debug.LogWarning("No PlayerToolController found; assign FarmGrid manually.");
            return;
        }

        SerializedObject serialized = new SerializedObject(controller);
        SetObjectReference(serialized, "farmGrid", farmGrid);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(controller);
    }

    // Assigns a serialized object reference if the property exists.
    private static void SetObjectReference(SerializedObject serializedObject, string propertyName, Object value)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property != null) property.objectReferenceValue = value;
    }
}
