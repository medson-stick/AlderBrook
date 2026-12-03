using UnityEngine;
using UnityEngine.InputSystem;

// Moves the player in a top-down world.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PlayerInput))]
public class PlayerController : MonoBehaviour
{
    // Single player instance that survives scene changes.
    public static PlayerController Instance { get; private set; }

    [Header("Movement")]
    [Tooltip("Maximum movement speed in world units per second.")]
    [Range(0f, 10f)]
    [SerializeField] private float moveSpeed = 4f;

    [Tooltip("Sprite renderer flipped to face left or right.")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Low Energy")]
    [Tooltip("Speed multiplier while energy is at or below 15%.")]
    [Range(0.1f, 1f)]
    [SerializeField] private float lowEnergySpeedMultiplier = 0.5f;

    private Rigidbody2D rb;
    private PlayerInput playerInput;
    private Vector2 moveInput;

    // Caches the components and sets up physics.
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        rb = GetComponent<Rigidbody2D>();
        playerInput = GetComponent<PlayerInput>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        rb.gravityScale = 0f;
        rb.freezeRotation = true;
    }

    // Reads movement input from the Input System.
    public void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
    }

    // Moves the player and flips the sprite when moving left.
    private void FixedUpdate()
    {
        Vector2 movement = moveInput.normalized;
        float speed = moveSpeed;

        // Low energy makes the player walk slower.
        if (PlayerEnergy.Instance != null && PlayerEnergy.Instance.IsLowEnergy)
        {
            speed *= lowEnergySpeedMultiplier;
        }

        rb.linearVelocity = movement * speed;

        if (movement.sqrMagnitude > 0.01f && spriteRenderer != null)
        {
            spriteRenderer.flipX = movement.x < -0.01f;
        }
    }

    // Enables or disables player input.
    public void SetInputEnabled(bool isEnabled)
    {
        if (playerInput != null) playerInput.enabled = isEnabled;
        if (!isEnabled && rb != null) rb.linearVelocity = Vector2.zero;
        moveInput = Vector2.zero;
    }

    // Stops the player when the script is disabled.
    private void OnDisable()
    {
        if (rb != null) rb.linearVelocity = Vector2.zero;
    }
}
