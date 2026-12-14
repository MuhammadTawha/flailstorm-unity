using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Pause menu for the Gameplay scene. Opened with the "Pause" input action
// (Esc / P / gamepad Start). Stops time and muffles the music.
public class PauseMenu : MonoBehaviour
{
    public InputActionAsset controls;
    public GameObject pausePanel;
    public SettingsMenu settingsMenu;
    public Button firstButton;

    public static bool IsPaused { get; private set; }

    InputAction pauseAction;

    void Awake()
    {
        pauseAction = controls.FindAction("Player/Pause", true);
        pausePanel.SetActive(false);
        IsPaused = false;
    }

    void OnEnable() { pauseAction.Enable(); }

    void OnDestroy()
    {
        IsPaused = false;
        if (AudioManager.Instance != null) AudioManager.Instance.SetMuffled(false);
    }

    void Update()
    {
        if (!pauseAction.WasPressedThisFrame()) return;

        // Esc inside the settings panel goes back to the pause panel
        if (settingsMenu != null && settingsMenu.IsOpen)
        {
            settingsMenu.Close();
            return;
        }
        TogglePause();
    }

    public void TogglePause()
    {
        // No pausing during the end-of-level screens
        GameManager gm = GameManager.Instance;
        if (gm != null && (gm.State == GameState.LevelClear || gm.State == GameState.GameOver)) return;
        if (SceneFader.IsBusy) return;

        SetPaused(!IsPaused);
    }

    void SetPaused(bool paused)
    {
        IsPaused = paused;
        pausePanel.SetActive(paused);
        if (TimeController.Instance != null) TimeController.Instance.Paused = paused;
        else Time.timeScale = paused ? 0f : 1f;
        if (AudioManager.Instance != null) AudioManager.Instance.SetMuffled(paused);
        AudioManager.Play(paused ? Sfx.UIClick : Sfx.UIBack);

        if (paused && firstButton != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(firstButton.gameObject);
    }

    // ---- buttons
    public void Resume()
    {
        if (IsPaused) SetPaused(false);
    }

    public void Restart()
    {
        SetPaused(false);
        SceneFader.LoadScene("Gameplay");
    }

    public void OpenSettings()
    {
        if (settingsMenu != null) settingsMenu.Open(pausePanel);
    }

    public void QuitToMenu()
    {
        SetPaused(false);
        SceneFader.LoadScene("MainMenu");
    }
}
