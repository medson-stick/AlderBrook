using UnityEngine;
using UnityEngine.SceneManagement;

// Carries the destination spawn id into the next scene.
public static class SceneTransitionState
{
    public static string NextSpawnId;
}

// Loads another scene when the player enters this trigger area, and can also
// act as the spawn point when arriving from another scene. Arrivals spawn just
// outside the shadow edge on the side set by spawnOffset.
[RequireComponent(typeof(Collider2D))]
public class SceneTransitionTrigger : MonoBehaviour
{
    [Header("Transition")]
    [Tooltip("Name of the scene to load when the player enters.")]
    [SerializeField] private string targetSceneName;

    [Header("Spawn Point")]
    [Tooltip("Id of this shadow when the player arrives in this scene.")]
    [SerializeField] private string spawnId;

    [Tooltip("Direction the player arrives from this shadow. The X sign picks the side; Y is a vertical offset.")]
    [SerializeField] private Vector2 spawnOffset = new Vector2(-2.5f, 0f);

    [Tooltip("Gap between the shadow edge and the player when arriving, in world units.")]
    [Range(0f, 1f)]
    [SerializeField] private float spawnClearance = 0.25f;

    private bool isLoading;

    // Moves the player here when this shadow is the destination spawn point.
    private void Start()
    {
        if (string.IsNullOrEmpty(spawnId)) return;
        if (SceneTransitionState.NextSpawnId != spawnId) return;

        SceneTransitionState.NextSpawnId = null;

        PlayerController player = PlayerController.Instance;
        if (player == null) player = Object.FindFirstObjectByType<PlayerController>();
        if (player == null) return;

        Vector3 spawnPosition = GetSpawnPosition(player);
        player.transform.position = spawnPosition;
        player.FaceDirection(spawnOffset.x < 0f ? -1f : 1f);

        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        if (body != null)
        {
            body.position = spawnPosition;
            body.linearVelocity = Vector2.zero;
        }
    }

    // Places the player just outside this shadow on the side given by spawnOffset.x.
    private Vector3 GetSpawnPosition(PlayerController player)
    {
        Collider2D trigger = GetComponent<Collider2D>();
        Collider2D playerCollider = player != null ? player.GetComponent<Collider2D>() : null;

        Vector3 center = trigger != null ? (Vector3)trigger.bounds.center : transform.position;
        float triggerHalfWidth = trigger != null ? trigger.bounds.extents.x : 0.5f;
        float playerHalfWidth = playerCollider != null ? playerCollider.bounds.extents.x : 0.25f;
        float direction = spawnOffset.x < 0f ? -1f : 1f;
        float distance = triggerHalfWidth + playerHalfWidth + Mathf.Max(0f, spawnClearance);

        return new Vector3(center.x + direction * distance, center.y + spawnOffset.y, transform.position.z);
    }

    // Loads the target scene once when the player enters.
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isLoading) return;
        if (string.IsNullOrEmpty(targetSceneName)) return;
        if (other.GetComponentInParent<PlayerController>() == null) return;

        isLoading = true;
        SceneTransitionState.NextSpawnId = targetSceneName;

        if (DayManager.Instance != null)
        {
            if (!DayManager.Instance.StartSceneTransition(targetSceneName))
            {
                SceneTransitionState.NextSpawnId = null;
                isLoading = false;
            }
            return;
        }

        SceneManager.LoadScene(targetSceneName);
    }
}
