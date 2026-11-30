using System.Collections;
using UnityEngine;

// Tracks the current day and time.
public class DayManager : MonoBehaviour
{
    public static DayManager Instance { get; private set; }

    [Header("Day Settings")]
    [Tooltip("Day number shown when the scene starts.")]
    [SerializeField] private int startingDay = 1;

    [Tooltip("Hour of the day when the player wakes up.")]
    [SerializeField] private int dayStartHour = 6;

    [Tooltip("Hour that ends the day and triggers the sleep transition.")]
    [SerializeField] private int dayEndHour = 26;

    [Tooltip("Real seconds per in-game minute. Zero stops the clock.")]
    [Range(0f, 10f)]
    [SerializeField] private float secondsPerGameMinute = 1f;

    [Header("Day Transition")]
    [Tooltip("Seconds for the fade out and fade in during a day change.")]
    [Range(0f, 3f)]
    [SerializeField] private float fadeDuration = 0.5f;

    [Header("Scene References")]
    [Tooltip("Optional fade overlay. Found in the scene when left empty.")]
    [SerializeField] private ScreenFader screenFader;

    [Tooltip("Optional player controller disabled during the fade.")]
    [SerializeField] private PlayerController playerController;

    // Current day number, starting at startingDay.
    public int CurrentDay { get; private set; }

    private int currentHour;
    private int currentMinute;
    private float minuteTimer;
    private bool isChangingDay;

    // Keeps only one DayManager alive and caches the fade and player.
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (screenFader == null) screenFader = FindFirstObjectByType<ScreenFader>();
        if (playerController == null) playerController = FindFirstObjectByType<PlayerController>();
    }

    // Sets the starting day and time.
    private void Start()
    {
        CurrentDay = startingDay;
        currentHour = dayStartHour;
        currentMinute = 0;
        GameEvents.TimeChanged.Invoke();
    }

    // Advances the clock as real time passes.
    private void Update()
    {
        if (secondsPerGameMinute <= 0f) return;

        minuteTimer += Time.deltaTime;
        if (minuteTimer < secondsPerGameMinute) return;

        minuteTimer -= secondsPerGameMinute;
        AddMinute();
    }

    // Adds one minute and rolls over hours and days.
    private void AddMinute()
    {
        currentMinute++;
        if (currentMinute >= 60)
        {
            currentMinute = 0;
            currentHour++;
        }

        if (currentHour >= dayEndHour)
        {
            StartNewDay();
            return;
        }

        GameEvents.TimeChanged.Invoke();
    }

    // Starts the fade-out, advances the day, then fades back in.
    public void StartNewDay()
    {
        if (isChangingDay) return;
        StartCoroutine(NewDayRoutine());
    }

    // Handles the full day transition.
    private IEnumerator NewDayRoutine()
    {
        isChangingDay = true;
        if (playerController != null) playerController.SetInputEnabled(false);

        if (screenFader != null) yield return screenFader.FadeOut(fadeDuration);

        CurrentDay++;
        currentHour = dayStartHour;
        currentMinute = 0;
        minuteTimer = 0f;
        GameEvents.NewDay.Invoke(CurrentDay);
        GameEvents.TimeChanged.Invoke();

        if (screenFader != null) yield return screenFader.FadeIn(fadeDuration);
        if (playerController != null) playerController.SetInputEnabled(true);

        isChangingDay = false;
    }

    // Returns the current time as a 12-hour clock string.
    public string GetTimeString()
    {
        int displayHour = currentHour % 24;
        int hour12 = displayHour % 12;
        if (hour12 == 0) hour12 = 12;
        string suffix = displayHour < 12 ? "AM" : "PM";
        return $"{hour12}:{currentMinute:00} {suffix}";
    }
}
