using UnityEngine.Events;

// Holds global events that other scripts can subscribe to.
public static class GameEvents
{
    // Raised with the new day number after a day transition finishes.
    public static UnityEvent<int> NewDay = new UnityEvent<int>();

    // Raised whenever the in-game clock changes.
    public static UnityEvent TimeChanged = new UnityEvent();
}
