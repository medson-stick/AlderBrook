using UnityEngine;

// One temporary farm obstacle (rubble, rock, tree, log, or weed).
// The matching tool clears it; the cleared cell is remembered per scene.
public class FarmProp : MonoBehaviour
{
    [Header("Visual")]
    [Tooltip("Renderer whose sprite is the 32x32 (32 PPU) prop art.")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Clearing")]
    [Tooltip("Tool required to clear this prop. None accepts any non-seed tool.")]
    [SerializeField] private ToolKind requiredTool = ToolKind.Pickaxe;

    [Tooltip("Successful tool hits needed before the prop is cleared.")]
    [Min(1)]
    [SerializeField] private int hitsToClear = 1;

    [Tooltip("Optional item added to the inventory when cleared.")]
    [SerializeField] private ItemData dropItem;

    [Tooltip("How many of the drop item are added.")]
    [Min(0)]
    [SerializeField] private int dropAmount;

    [Header("Spawn")]
    [Tooltip("Relative chance this prop is chosen by the spawner.")]
    [Min(0)]
    [SerializeField] private int spawnWeight = 1;

    [Header("Feedback")]
    [Tooltip("Seconds the hit squash animation lasts.")]
    [SerializeField] private float hitFeedbackDuration = 0.15f;

    [Tooltip("Maximum extra scale at the middle of a hit.")]
    [Range(0f, 0.5f)]
    [SerializeField] private float hitFeedbackStrength = 0.15f;

    private Vector3Int cell;
    private string sceneName;
    private int hitsRemaining;
    private Vector3 baseScale;
    private float hitFeedbackTimer;

    public ToolKind RequiredTool => requiredTool;
    public int SpawnWeight => Mathf.Max(0, spawnWeight);

    // Caches the renderer and starting hit count.
    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;
        hitsRemaining = Mathf.Max(1, hitsToClear);
    }

    // Stores the cell so the cleared state can be remembered per scene.
    public void Initialize(Vector3Int farmCell, string ownerScene)
    {
        cell = farmCell;
        sceneName = ownerScene;
        baseScale = transform.localScale;
        hitsRemaining = Mathf.Max(1, hitsToClear);
    }

    // Applies one tool hit. Returns true only when the tool is correct.
    public bool TryHit(ToolKind tool)
    {
        if (tool == ToolKind.None || tool == ToolKind.Seed) return false;
        if (requiredTool != ToolKind.None && tool != requiredTool) return false;
        if (hitsRemaining <= 0) return false;

        hitsRemaining--;
        hitFeedbackTimer = hitFeedbackDuration;

        if (hitsRemaining <= 0) Clear();
        return true;
    }

    // Squashes the sprite briefly so multi-hit props give feedback.
    private void Update()
    {
        if (hitFeedbackTimer <= 0f)
        {
            if (transform.localScale != baseScale) transform.localScale = baseScale;
            return;
        }

        hitFeedbackTimer -= Time.deltaTime;
        float t = Mathf.Clamp01(hitFeedbackTimer / Mathf.Max(0.01f, hitFeedbackDuration));
        float scale = 1f + Mathf.Sin(t * Mathf.PI) * hitFeedbackStrength;
        transform.localScale = baseScale * scale;
    }

    // Adds the optional drop, records the cleared cell, and removes the prop.
    private void Clear()
    {
        if (dropItem != null && dropAmount > 0 && PlayerInventory.Instance != null)
        {
            if (PlayerInventory.Instance.CanAddItem(dropItem))
            {
                PlayerInventory.Instance.AddItem(dropItem, dropAmount);
            }
        }

        FarmPropStateStore.MarkCleared(sceneName, cell);
        Destroy(gameObject);
    }
}
