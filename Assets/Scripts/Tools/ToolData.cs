using UnityEngine;

// Base class for tools. Tools are items, so they share item data.
public abstract class ToolData : ItemData
{
    [Header("Tool")]
    [Tooltip("Energy spent each time this tool is used.")]
    [Min(0)]
    public int energyCost = 5;

    // Applies the tool to a farm cell.
    public abstract bool UseOn(FarmGrid farm, Vector3Int cell);
}
