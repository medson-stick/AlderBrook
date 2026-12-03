using UnityEngine;
using UnityEngine.Events;

// Stores the player's energy and raises an event whenever it changes.
public class PlayerEnergy : MonoBehaviour
{
    // Single scene instance used by the energy bar.
    public static PlayerEnergy Instance { get; private set; }

    [Header("Energy")]
    [Tooltip("Maximum energy the player can have.")]
    [SerializeField] private int maxEnergy = 300;

    [Tooltip("Energy the player starts the scene with.")]
    [SerializeField] private int startingEnergy = 300;

    [Header("Events")]
    [Tooltip("Raised with current and maximum energy whenever energy changes.")]
    public UnityEvent<int, int> onEnergyChanged = new UnityEvent<int, int>();

    public int CurrentEnergy { get; private set; }
    public int MaxEnergy => maxEnergy;

    // 0..1 value used by the bar and low-energy movement penalty.
    public float EnergyPercent => maxEnergy <= 0 ? 0f : (float)CurrentEnergy / maxEnergy;

    // True at 15% energy or lower.
    public bool IsLowEnergy => EnergyPercent <= 0.15f;

    // Keeps one energy component alive and sets the starting value.
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        CurrentEnergy = Mathf.Clamp(startingEnergy, 0, maxEnergy);
    }

    // Sends the initial value after the UI has subscribed.
    private void Start()
    {
        onEnergyChanged.Invoke(CurrentEnergy, maxEnergy);
    }

    // Sleeping restores the player's energy for the next day.
    private void OnEnable()
    {
        GameEvents.NewDay.AddListener(OnNewDay);
    }

    private void OnDisable()
    {
        GameEvents.NewDay.RemoveListener(OnNewDay);
    }

    // Spends energy if the player has enough.
    public bool SpendEnergy(int amount)
    {
        if (amount <= 0 || CurrentEnergy < amount) return false;

        CurrentEnergy -= amount;
        onEnergyChanged.Invoke(CurrentEnergy, maxEnergy);
        return true;
    }

    // Adds energy without going over the maximum.
    public void RestoreEnergy(int amount)
    {
        if (amount <= 0) return;

        CurrentEnergy = Mathf.Min(maxEnergy, CurrentEnergy + amount);
        onEnergyChanged.Invoke(CurrentEnergy, maxEnergy);
    }

    // Sets energy directly, clamped to the valid range.
    public void SetEnergy(int value)
    {
        CurrentEnergy = Mathf.Clamp(value, 0, maxEnergy);
        onEnergyChanged.Invoke(CurrentEnergy, maxEnergy);
    }

    // A new day starts with full energy.
    private void OnNewDay(int day)
    {
        SetEnergy(maxEnergy);
    }
}
