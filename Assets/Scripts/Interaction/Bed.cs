using UnityEngine;

// Lets the player sleep and start the next day.
public class Bed : MonoBehaviour, IInteractive
{
    public void OnInteract()
    {
        if (DayManager.Instance == null) return;
        DayManager.Instance.StartNewDay();
    }
}
