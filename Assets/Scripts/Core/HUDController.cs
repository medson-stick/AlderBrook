using TMPro;
using UnityEngine;

// Updates the day, time, and money text on the HUD only when values change.
public class HUDController : MonoBehaviour
{
    [Header("HUD Text")]
    [Tooltip("Label showing the current day number.")]
    [SerializeField] private TMP_Text dayText;

    [Tooltip("Label showing the current in-game time.")]
    [SerializeField] private TMP_Text timeText;

    [Tooltip("Label showing the player's current money.")]
    [SerializeField] private TMP_Text moneyText;

    // Subscribes to wallet and clock changes.
    private void Start()
    {
        if (PlayerWallet.Instance != null)
        {
            PlayerWallet.Instance.onMoneyChanged.AddListener(UpdateMoney);
            UpdateMoney(PlayerWallet.Instance.Money);
        }

        GameEvents.TimeChanged.AddListener(UpdateTime);
        UpdateTime();
    }

    // Removes the listeners when the HUD is destroyed.
    private void OnDestroy()
    {
        if (PlayerWallet.Instance != null) PlayerWallet.Instance.onMoneyChanged.RemoveListener(UpdateMoney);
        GameEvents.TimeChanged.RemoveListener(UpdateTime);
    }

    private void UpdateTime()
    {
        if (DayManager.Instance == null) return;

        if (dayText != null) dayText.text = $"Day {DayManager.Instance.CurrentDay}";
        if (timeText != null) timeText.text = DayManager.Instance.GetTimeString();
    }

    private void UpdateMoney(int amount)
    {
        if (moneyText != null) moneyText.text = $"{amount}g";
    }
}
