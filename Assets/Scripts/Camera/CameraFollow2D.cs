using UnityEngine;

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

    // Caches the camera used for the bounds size.
    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    // Finds the persistent player when the scene camera starts without one.
    private void Start()
    {
        EnsureTarget();
    }

    // Finds the persistent player, preferring the surviving instance.
    private void EnsureTarget()
    {
        if (target != null) return;

        PlayerController player = PlayerController.Instance;
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (player != null) target = player.transform;
    }

    // Moves the camera after all normal updates.
    private void LateUpdate()
    {
        if (target == null) EnsureTarget();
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
