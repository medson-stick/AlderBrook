using UnityEngine;

// Base class for tools. Tools are items, so they share item data.
public abstract class ToolData : ItemData
{
    // Applies the tool to a farm cell.
    public abstract bool UseOn(FarmGrid farm, Vector3Int cell);
}
