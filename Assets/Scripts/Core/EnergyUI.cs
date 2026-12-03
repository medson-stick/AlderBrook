using UnityEngine;
using UnityEngine.UI;

// Updates the vertical energy bar fill and colors it by remaining energy.
public class EnergyUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Image whose fillAmount shows the player's energy.")]
    [SerializeField] private Image fillImage;

    [Tooltip("Energy source. Found automatically when left empty.")]
    [SerializeField] private PlayerEnergy playerEnergy;

    [Header("Colors")]
    [Tooltip("Color while energy is above 50%.")]
    [SerializeField] private Color normalColor = new Color(0.32f, 0.78f, 0.32f, 1f);

    [Tooltip("Color while energy is below 50%.")]
    [SerializeField] private Color yellowColor = new Color(0.95f, 0.85f, 0.25f, 1f);

    [Tooltip("Color while energy is below 25%.")]
    [SerializeField] private Color orangeColor = new Color(0.95f, 0.55f, 0.18f, 1f);

    [Tooltip("Color while energy is below 15%.")]
    [SerializeField] private Color redColor = new Color(0.85f, 0.18f, 0.16f, 1f);

    // Caches the fill and energy source.
    private void Awake()
    {
        if (fillImage == null) fillImage = GetComponentInChildren<Image>();
        if (playerEnergy == null) playerEnergy = PlayerEnergy.Instance;
    }

    // Subscribes to energy changes and draws the starting value.
    private void Start()
    {
        if (playerEnergy == null) playerEnergy = PlayerEnergy.Instance;
        if (playerEnergy == null)
        {
            Debug.LogWarning("EnergyUI needs a PlayerEnergy in the scene.", this);
            return;
        }

        playerEnergy.onEnergyChanged.AddListener(UpdateEnergy);
        UpdateEnergy(playerEnergy.CurrentEnergy, playerEnergy.MaxEnergy);
    }

    // Removes the listener when the bar is destroyed.
    private void OnDestroy()
    {
        if (playerEnergy != null) playerEnergy.onEnergyChanged.RemoveListener(UpdateEnergy);
    }

    // Updates the fill amount and color for the current energy percentage.
    private void UpdateEnergy(int current, int max)
    {
        if (fillImage == null) return;

        float percent = max <= 0 ? 0f : (float)current / max;
        fillImage.fillAmount = percent;
        fillImage.color = GetEnergyColor(percent);
    }

    // Picks a color from the configured thresholds.
    private Color GetEnergyColor(float percent)
    {
        if (percent < 0.15f) return redColor;
        if (percent < 0.25f) return orangeColor;
        if (percent < 0.5f) return yellowColor;
        return normalColor;
    }
}
