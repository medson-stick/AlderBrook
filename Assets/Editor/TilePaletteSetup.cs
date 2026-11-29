using UnityEditor;
using UnityEditor.Tilemaps;
using UnityEngine;

// Creates the empty Tile Palette the ground/obstacle art will be dragged into.
public static class TilePaletteSetup
{
    private const string TilemapsFolder = "Assets/Tilemaps";
    private const string PalettesFolder = "Assets/Tilemaps/Palettes";
    private const string TilesFolder = "Assets/Tilemaps/Tiles";
    private const string PaletteName = "AlderBrook";

    [MenuItem("Tools/AlderBrook/Create Tile Palette")]
    public static void CreatePalette()
    {
        EnsureFolder(TilemapsFolder);
        EnsureFolder(PalettesFolder);
        EnsureFolder(TilesFolder);

        string palettePath = PalettesFolder + "/" + PaletteName + ".prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(palettePath);
        if (existing != null)
        {
            FocusPalette(existing);
            Debug.Log("Tile palette already exists at " + palettePath);
            return;
        }

        GameObject palette = GridPaletteUtility.CreateNewPalette(
            PalettesFolder,
            PaletteName,
            UnityEngine.GridLayout.CellLayout.Rectangle,
            UnityEditor.GridPalette.CellSizing.Manual,
            new Vector3(1f, 1f, 0f),
            UnityEngine.GridLayout.CellSwizzle.XYZ);

        if (palette == null)
        {
            Debug.LogError("Failed to create the tile palette.");
            return;
        }

        FocusPalette(palette);
        Debug.Log("Created tile palette at " + palettePath + ". Drag your 32x32 sprites into it and generate tiles into " + TilesFolder + ".");
    }

    // Opens the Tile Palette window and makes this palette the active one.
    private static void FocusPalette(GameObject palette)
    {
        Selection.activeObject = palette;
        EditorGUIUtility.PingObject(palette);

        try
        {
            EditorWindow.GetWindow<GridPaintPaletteWindow>();
            GridPaintingState.palette = palette;
        }
        catch
        {
            // Opening the window is a convenience; ignore if it is not ready yet.
        }
    }

    // Recursively creates a project folder if it does not exist.
    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;

        string parent = System.IO.Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent.Replace('\\', '/'));

        string leaf = System.IO.Path.GetFileName(path);
        AssetDatabase.CreateFolder(parent, leaf);
    }
}
