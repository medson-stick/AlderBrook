using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Controls the title screen buttons: play, resume, and quit.
public class TitleMenu : MonoBehaviour
{
    [Header("Buttons")]
    [Tooltip("Starts a new game.")]
    [SerializeField] private Button playButton;

    [Tooltip("Loads the last day-end save.")]
    [SerializeField] private Button resumeButton;

    [Tooltip("Closes the game.")]
    [SerializeField] private Button quitButton;

    [Header("Scene")]
    [Tooltip("Scene loaded when a new game starts.")]
    [SerializeField] private string gameSceneName = "FarmScene";

    // Wires the buttons and only enables Resume when a save exists.
    private void Awake()
    {
        Time.timeScale = 1f;

        if (playButton != null) playButton.onClick.AddListener(PlayGame);
        if (resumeButton != null) resumeButton.onClick.AddListener(ResumeGame);
        if (quitButton != null) quitButton.onClick.AddListener(QuitGame);

        if (resumeButton != null) resumeButton.interactable = SaveManager.HasSave();
    }

    // Starts a fresh game through the save manager when it is available.
    public void PlayGame()
    {
        if (SaveManager.Instance != null) SaveManager.Instance.StartNewGame();
        else SceneManager.LoadScene(gameSceneName);
    }

    // Loads the last save, or starts a new game when there is no save.
    public void ResumeGame()
    {
        if (SaveManager.Instance != null && SaveManager.Instance.LoadGame()) return;
        PlayGame();
    }

    // Stops play mode in the editor and quits in a build.
    public void QuitGame()
    {
        Time.timeScale = 1f;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
