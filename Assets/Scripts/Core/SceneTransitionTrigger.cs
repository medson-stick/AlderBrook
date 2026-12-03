using UnityEngine;
using UnityEngine.SceneManagement;

// Carries the destination spawn id into the next scene.
public static class SceneTransitionState
{
    public static string NextSpawnId;
}

// Loads another scene when the player enters this trigger area, and can also
// act as the spawn point when arriving from another scene.
[RequireComponent(typeof(Collider2D))]
public class SceneTransitionTrigger : MonoBehaviour
{
    [Header("Transition")]
    [Tooltip("Name of the scene to load when the player enters.")]
    [SerializeField] private string targetSceneName;

    [Header("Spawn Point")]
    [Tooltip("Id of this shadow when the player arrives in this scene.")]
    [SerializeField] private string spawnId;

    [Tooltip("Offset from the shadow center used when spawning the player.")]
    [SerializeField] private Vector2 spawnOffset = new Vector2(-2.5f, 0f);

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

        Vector3 spawnPosition = transform.position + (Vector3)spawnOffset;
        player.transform.position = spawnPosition;

        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        if (body != null)
        {
            body.position = spawnPosition;
            body.linearVelocity = Vector2.zero;
        }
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
