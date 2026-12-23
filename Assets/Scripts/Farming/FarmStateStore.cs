using System.Collections.Generic;
using UnityEngine;

// One saved farm cell: what is planted and how far it has grown.
[System.Serializable]
public class FarmCellState
{
    public Vector3Int cell;
    public CropData crop;
    public int daysGrown;
    public bool wateredToday;
}

// In-memory farm state keyed by scene name so it survives scene transitions.
public static class FarmStateStore
{
    private static readonly Dictionary<string, List<FarmCellState>> states =
        new Dictionary<string, List<FarmCellState>>();

    public static void Save(string sceneName, List<FarmCellState> cells)
    {
        if (string.IsNullOrEmpty(sceneName)) return;
        states[sceneName] = cells;
    }

    // Returns null when the scene has no stored farm state yet.
    public static List<FarmCellState> Load(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return null;
        return states.TryGetValue(sceneName, out List<FarmCellState> cells) ? cells : null;
    }

    // Clears all in-memory farm state when a new game starts.
    public static void ClearAll()
    {
        states.Clear();
    }
}
