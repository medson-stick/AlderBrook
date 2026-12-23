using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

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

    [Tooltip("Real seconds per in-game minute. 0.7 matches Stardew's pace.")]
    [Range(0f, 10f)]
    [SerializeField] private float secondsPerGameMinute = 0.7f;

    [Header("Day Transition")]
    [Tooltip("Seconds for the fade out and fade in during a day change.")]
    [Range(0f, 3f)]
    [SerializeField] private float fadeDuration = 0.5f;

    [Header("Scene Transition")]
    [Tooltip("Seconds for the fade out and fade in during a scene change.")]
    [Range(0f, 3f)]
    [SerializeField] private float sceneFadeDuration = 0.35f;

    [Header("Pass Out")]
    [Tooltip("Offset from the Bed where the player wakes after passing out.")]
    [SerializeField] private Vector3 bedSpawnOffset = new Vector3(0f, 1f, 0f);

    [Header("Scene References")]
    [Tooltip("Optional fade overlay. Found in the scene when left empty.")]
    [SerializeField] private ScreenFader screenFader;

    [Tooltip("Optional player controller disabled during the fade.")]
    [SerializeField] private PlayerController playerController;

    // Current day number, starting at startingDay.
    public int CurrentDay { get; private set; }

    public int CurrentHour => currentHour;
    public int CurrentMinute => currentMinute;

    private int currentHour;
    private int currentMinute;
    private float minuteTimer;
    private bool isChangingDay;
    private bool isSceneTransitioning;

    // Keeps only one DayManager alive and caches the fade and player.
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (screenFader == null) screenFader = FindFirstObjectByType<ScreenFader>();
        if (playerController == null) playerController = FindFirstObjectByType<PlayerController>();
    }

    // Subscribes to scene loads so the clock keeps running across scenes.
    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    // Re-finds the fade overlay and player in the newly loaded scene.
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (screenFader == null) screenFader = FindFirstObjectByType<ScreenFader>();
        if (playerController == null) playerController = PlayerController.Instance;
    }

    // Sets the starting day and time.
    private void Start()
    {
        CurrentDay = startingDay;
        currentHour = dayStartHour;
        currentMinute = 0;
        GameEvents.TimeChanged.Invoke();
    }

    // Restores the day and time from a save file.
    public void RestoreTime(int day, int hour, int minute)
    {
        CurrentDay = Mathf.Max(1, day);
        currentHour = Mathf.Clamp(hour, 0, 23);
        currentMinute = Mathf.Clamp(minute, 0, 59);
        minuteTimer = 0f;
        GameEvents.TimeChanged.Invoke();
    }

    // Advances the clock as real time passes.
    private void Update()
    {
        if (secondsPerGameMinute <= 0f) return;
        if (isChangingDay || isSceneTransitioning) return;

        minuteTimer += Time.deltaTime;

        // Catch up minutes if a frame was long enough to span more than one.
        int guard = 0;
        while (minuteTimer >= secondsPerGameMinute && guard++ < 1000)
        {
            minuteTimer -= secondsPerGameMinute;
            if (!AddMinute()) break;
        }
    }

    // Adds one minute and rolls over hours and days. Returns false when the day ends.
    private bool AddMinute()
    {
        currentMinute++;
        if (currentMinute >= 60)
        {
            currentMinute = 0;
            currentHour++;
        }

        if (currentHour >= dayEndHour)
        {
            StartNewDay(true);
            return false;
        }

        GameEvents.TimeChanged.Invoke();
        return true;
    }

    // Starts the fade-out, advances the day, then fades back in.
    public void StartNewDay()
    {
        StartNewDay(false);
    }

    // Pass out=true moves the player to the bed before the next day starts.
    public void StartNewDay(bool passOut)
    {
        if (isChangingDay || isSceneTransitioning) return;
        StartCoroutine(NewDayRoutine(passOut));
    }

    // Fades out, loads another scene, then fades back in.
    public bool StartSceneTransition(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return false;
        if (isChangingDay || isSceneTransitioning) return false;

        StartCoroutine(SceneTransitionRoutine(sceneName));
        return true;
    }

    // Handles the scene fade-out, load, and fade-in on the persistent manager.
    private IEnumerator SceneTransitionRoutine(string sceneName)
    {
        isSceneTransitioning = true;
        if (playerController != null) playerController.SetInputEnabled(false);

        if (screenFader != null) yield return screenFader.FadeOut(sceneFadeDuration);

        SceneManager.LoadScene(sceneName);
        yield return null;

        if (screenFader != null) yield return screenFader.FadeIn(sceneFadeDuration);
        if (playerController != null) playerController.SetInputEnabled(true);
        isSceneTransitioning = false;
    }

    // Handles the full day transition.
    private IEnumerator NewDayRoutine(bool passOut)
    {
        isChangingDay = true;
        PlayerController player = playerController != null ? playerController : PlayerController.Instance;
        if (player != null) player.SetInputEnabled(false);

        if (screenFader != null) yield return screenFader.FadeOut(fadeDuration);

        if (passOut) MovePlayerToBed(player);

        CurrentDay++;
        currentHour = dayStartHour;
        currentMinute = 0;
        minuteTimer = 0f;
        GameEvents.NewDay.Invoke(CurrentDay);
        GameEvents.TimeChanged.Invoke();

        if (screenFader != null) yield return screenFader.FadeIn(fadeDuration);
        if (player != null) player.SetInputEnabled(true);

        isChangingDay = false;
    }

    // Moves the player onto the Bed when they pass out at day end.
    private void MovePlayerToBed(PlayerController player)
    {
        if (player == null) return;

        Bed bed = FindFirstObjectByType<Bed>();
        if (bed == null) return;

        Vector3 spawn = bed.transform.position + bedSpawnOffset;
        player.transform.position = spawn;

        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        if (body != null)
        {
            body.position = spawn;
            body.linearVelocity = Vector2.zero;
        }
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
