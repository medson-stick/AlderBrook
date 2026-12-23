using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Toggles the pause menu with Escape and keeps the game frozen while open.
public class PauseMenu : MonoBehaviour
{
    [Header("Panels")]
    [Tooltip("Main pause panel hidden while playing.")]
    [SerializeField] private GameObject pausePanel;

    [Tooltip("Settings panel shown from the pause menu.")]
    [SerializeField] private GameObject settingsPanel;

    [Tooltip("Full-screen dimmer shown behind the pause panel.")]
    [SerializeField] private GameObject screenOverlay;

    [Header("Buttons")]
    [Tooltip("Closes the pause menu.")]
    [SerializeField] private Button resumeButton;

    [Tooltip("Opens the settings panel.")]
    [SerializeField] private Button settingsButton;

    [Tooltip("Returns to the title screen.")]
    [SerializeField] private Button quitButton;

    [Tooltip("Closes the settings panel.")]
    [SerializeField] private Button backButton;

    [Tooltip("Button selected first when pausing on a gamepad.")]
    [SerializeField] private GameObject firstSelectedButton;

    [Header("Settings")]
    [Tooltip("Controls the overall game volume.")]
    [SerializeField] private Slider volumeSlider;

    private bool isPaused;
    private float previousTimeScale = 1f;
    private PlayerController playerController;

    // Wires the buttons, slider, and hidden panels.
    private void Awake()
    {
        if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
        if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
        if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
        if (backButton != null) backButton.onClick.AddListener(CloseSettings);

        if (volumeSlider != null)
        {
            volumeSlider.value = AudioListener.volume;
            volumeSlider.onValueChanged.AddListener(SetVolume);
        }

        if (screenOverlay == null)
        {
            Transform dim = transform.Find("PauseDim");
            if (dim != null) screenOverlay = dim.gameObject;
        }

        if (pausePanel != null) pausePanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (screenOverlay != null) screenOverlay.SetActive(false);
    }

    // Escape toggles the menu on and off, even while time is frozen.
    private void Update()
    {
        if (Keyboard.current == null) return;
        if (!Keyboard.current.escapeKey.wasPressedThisFrame) return;

        if (isPaused) Resume();
        else TogglePause();
    }

    public void TogglePause()
    {
        if (isPaused) Resume();
        else Pause();
    }

    // Freezes time and shows the pause panel.
    public void Pause()
    {
        if (Time.timeScale == 0f) return;

        isPaused = true;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;

        playerController = PlayerController.Instance;
        if (playerController != null) playerController.SetInputEnabled(false);

        if (screenOverlay != null) screenOverlay.SetActive(true);
        if (pausePanel != null) pausePanel.SetActive(true);
        if (settingsPanel != null) settingsPanel.SetActive(false);

        if (EventSystem.current != null && firstSelectedButton != null)
        {
            EventSystem.current.SetSelectedGameObject(firstSelectedButton);
        }
    }

    // Closes the menu and gives control back to the player.
    public void Resume()
    {
        if (!isPaused) return;

        isPaused = false;
        if (playerController != null) playerController.SetInputEnabled(true);

        if (screenOverlay != null) screenOverlay.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        Time.timeScale = previousTimeScale;
    }

    // Shows the small settings panel on top of the pause menu.
    public void OpenSettings()
    {
        if (settingsPanel != null) settingsPanel.SetActive(true);
    }

    // Returns from settings to the main pause buttons.
    public void CloseSettings()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    // Applies the slider value to the global audio volume.
    private void SetVolume(float value)
    {
        AudioListener.volume = value;
    }

    // Returns to the title screen and always restores normal time first.
    public void QuitGame()
    {
        Time.timeScale = 1f;

        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.QuitToTitle();
            return;
        }

        SceneManager.LoadScene("TitleScene");
    }

    // Restores time if the scene changes while paused.
    private void OnDisable()
    {
        if (!isPaused) return;

        isPaused = false;
        if (screenOverlay != null) screenOverlay.SetActive(false);
        Time.timeScale = previousTimeScale;
    }
}
