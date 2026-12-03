using UnityEngine;

// Tool with no special world action yet, such as a pickaxe, axe, or fishing rod.
[CreateAssetMenu(fileName = "BasicTool", menuName = "AlderBrook/Tools/Basic Tool")]
public class BasicToolData : ToolData
{
    // Mining, chopping, and fishing are not implemented yet. The swing still
    // counts as a tool use so energy is spent normally.
    public override bool UseOn(FarmGrid farm, Vector3Int cell)
    {
        return true;
    }
}
