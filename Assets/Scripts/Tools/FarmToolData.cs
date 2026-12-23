using UnityEngine;

// Tool that tills, waters, or untills a farm cell.
[CreateAssetMenu(fileName = "FarmTool", menuName = "AlderBrook/Tools/Farm Tool")]
public class FarmToolData : ToolData
{
    // Farm operation performed when this tool is used.
    public enum FarmAction { Till, Water, Untill }

    [Header("Tool")]
    [Tooltip("Operation performed on the target farm cell.")]
    public FarmAction action = FarmAction.Till;

    // Applies the configured action to the target cell.
    public override bool UseOn(FarmGrid farm, Vector3Int cell)
    {
        if (farm == null) return false;

        switch (action)
        {
            case FarmAction.Till: return farm.Till(cell);
            case FarmAction.Water: return farm.Water(cell);
            case FarmAction.Untill: return farm.Untill(cell);
            default: return false;
        }
    }
}
