using UnityEngine;
using UnityEngine.SceneManagement;

// Smoothly follows a target with SmoothDamp, optionally clamped to the map bounds.
public class CameraFollow2D : MonoBehaviour
{
    [Header("Follow")]
    [Tooltip("Transform the camera follows.")]
    [SerializeField] private Transform target;

    [Tooltip("Approximate time for the camera to reach the target.")]
    [Range(0f, 1f)]
    [SerializeField] private float smoothTime = 0.2f;

    [Tooltip("Camera offset from the target. Z must stay negative for 2D.")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 0f, -10f);

    [Header("Bounds")]
    [Tooltip("Optional map bounds used to clamp the camera inside the map.")]
    [SerializeField] private MapBounds2D mapBounds;

    private Vector3 currentVelocity = Vector3.zero;
    private Camera cam;
    private bool snapToTarget;

    // Caches the camera used for the bounds size.
    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    // Re-finds the player only when a scene loads, never every frame.
    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureTarget();
        snapToTarget = true;
    }

    // Finds the persistent player when the scene camera starts without one.
    private void Start()
    {
        EnsureTarget();
        snapToTarget = true;
    }

    // Always prefers the surviving PlayerController over a scene copy.
    private void EnsureTarget()
    {
        PlayerController player = PlayerController.Instance;
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (player != null) target = player.transform;
    }

    // Moves the camera after all normal updates.
    private void LateUpdate()
    {
        PlayerController player = PlayerController.Instance;
        if (player != null && target != player.transform)
        {
            target = player.transform;
            snapToTarget = true;
        }

        if (target == null) return;

        Vector3 targetPosition = target.position + offset;

        // Keep the camera inside the map so empty space never shows.
        if (mapBounds != null)
        {
            if (cam == null) cam = GetComponent<Camera>();

            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;

            targetPosition.x = ClampAxis(targetPosition.x, mapBounds.Min.x, mapBounds.Max.x, halfWidth);
            targetPosition.y = ClampAxis(targetPosition.y, mapBounds.Min.y, mapBounds.Max.y, halfHeight);
        }

        // Snap after a scene load so the camera never starts from the old scene position.
        if (snapToTarget)
        {
            transform.position = targetPosition;
            currentVelocity = Vector3.zero;
            snapToTarget = false;
            return;
        }

        transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref currentVelocity, smoothTime);
    }

    // Centers the axis when the map is smaller than the camera view.
    private static float ClampAxis(float value, float min, float max, float halfSize)
    {
        float lower = min + halfSize;
        float upper = max - halfSize;
        if (lower > upper) return (min + max) * 0.5f;
        return Mathf.Clamp(value, lower, upper);
    }
}
