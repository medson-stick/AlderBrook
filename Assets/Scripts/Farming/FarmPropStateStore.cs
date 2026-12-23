using System.Collections.Generic;
using UnityEngine;

// In-memory record of cleared farm props per scene. Mirrors FarmStateStore and
// lets the spawner skip cells that the player has already cleared.
public static class FarmPropStateStore
{
    private static readonly Dictionary<string, HashSet<Vector3Int>> cleared =
        new Dictionary<string, HashSet<Vector3Int>>();

    public static void MarkCleared(string sceneName, Vector3Int cell)
    {
        if (string.IsNullOrEmpty(sceneName)) return;

        if (!cleared.TryGetValue(sceneName, out HashSet<Vector3Int> cells))
        {
            cells = new HashSet<Vector3Int>();
            cleared[sceneName] = cells;
        }
        cells.Add(cell);
    }

    public static bool IsCleared(string sceneName, Vector3Int cell)
    {
        return !string.IsNullOrEmpty(sceneName) &&
               cleared.TryGetValue(sceneName, out HashSet<Vector3Int> cells) &&
               cells.Contains(cell);
    }

    // Returns the cleared cells for one scene, used by the save file.
    public static List<Vector3Int> GetCleared(string sceneName)
    {
        List<Vector3Int> cells = new List<Vector3Int>();
        if (string.IsNullOrEmpty(sceneName)) return cells;

        if (cleared.TryGetValue(sceneName, out HashSet<Vector3Int> stored))
        {
            cells.AddRange(stored);
        }
        return cells;
    }

    // Forgets one scene's cleared cells, used by the respawn context menu.
    public static void ClearScene(string sceneName)
    {
        if (!string.IsNullOrEmpty(sceneName)) cleared.Remove(sceneName);
    }

    // Clears every scene when a new game starts.
    public static void ClearAll()
    {
        cleared.Clear();
    }
}
