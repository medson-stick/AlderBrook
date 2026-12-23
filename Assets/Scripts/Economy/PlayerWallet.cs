using UnityEngine;
using UnityEngine.Events;

// Stores and manages the player's money.
public class PlayerWallet : MonoBehaviour
{
    // Single scene instance used by the HUD and shop.
    public static PlayerWallet Instance { get; private set; }

    [Header("Wallet")]
    [Tooltip("Money the player starts with.")]
    [SerializeField] private int startingMoney = 500;

    [Header("Events")]
    [Tooltip("Raised with the new money total whenever it changes.")]
    public UnityEvent<int> onMoneyChanged = new UnityEvent<int>();

    public int Money { get; private set; }

    // Keeps only one wallet alive and sets the starting money.
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Money = startingMoney;
        onMoneyChanged.Invoke(Money);
    }

    // Spends money if the player can afford it.
    public bool SpendMoney(int amount)
    {
        if (amount <= 0 || Money < amount) return false;
        Money -= amount;
        onMoneyChanged.Invoke(Money);
        return true;
    }

    public void AddMoney(int amount)
    {
        if (amount <= 0) return;
        Money += amount;
        onMoneyChanged.Invoke(Money);
    }

    // Sets the wallet directly when a saved game is restored.
    public void SetMoney(int amount)
    {
        Money = Mathf.Max(0, amount);
        onMoneyChanged.Invoke(Money);
    }
}
