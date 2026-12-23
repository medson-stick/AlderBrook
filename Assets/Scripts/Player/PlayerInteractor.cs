using UnityEngine;
using UnityEngine.InputSystem;

// Finds and interacts with nearby IInteractive objects.
public class PlayerInteractor : MonoBehaviour
{
    [Header("Interaction")]
    [Tooltip("Radius around the player used to find interactables.")]
    [Range(0.1f, 3f)]
    [SerializeField] private float interactRange = 1.25f;

    [Tooltip("Layers that can contain IInteractive objects.")]
    [SerializeField] private LayerMask interactableLayer;

    // Reused overlap buffer so pressing E does not allocate every time.
    private readonly Collider2D[] hits = new Collider2D[16];
    private ContactFilter2D filter;

    // Configures the reusable physics filter once.
    private void Awake()
    {
        filter = new ContactFilter2D();
        filter.useLayerMask = true;
        filter.layerMask = interactableLayer;
        filter.useTriggers = true;
    }

    // Starts an interaction when the Interact action is pressed.
    public void OnInteract(InputValue value)
    {
        if (!value.isPressed) return;
        if (InventoryUI.Instance != null && InventoryUI.Instance.IsOpen) return;
        TryInteract();
    }

    // Finds the closest interactable and triggers it.
    private void TryInteract()
    {
        int hitCount = Physics2D.OverlapCircle(transform.position, interactRange, filter, hits);

        IInteractive closestInteractable = null;
        float closestDistance = float.MaxValue;

        for (int i = 0; i < hitCount; i++)
        {
            Collider2D hit = hits[i];
            if (hit == null) continue;

            IInteractive interactable = hit.GetComponent<IInteractive>();
            if (interactable == null) continue;

            float distance = Vector2.Distance(transform.position, hit.ClosestPoint(transform.position));
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestInteractable = interactable;
            }
        }

        if (closestInteractable != null) closestInteractable.OnInteract();
    }
}
