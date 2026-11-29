using UnityEngine;

// Smoothly follows a target with SmoothDamp, optionally clamped to the map bounds.
public class CameraFollow2D : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float smoothTime = 0.2f;
    [SerializeField] private Vector3 offset = new Vector3(0f, 0f, -10f);
    [SerializeField] private MapBounds2D mapBounds;

    private Vector3 currentVelocity = Vector3.zero;
    private Camera cam;

    // Caches the camera used for the bounds size.
    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    // Moves the camera after all normal updates.
    private void LateUpdate()
    {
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
