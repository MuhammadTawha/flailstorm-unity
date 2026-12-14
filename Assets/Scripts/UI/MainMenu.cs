using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The main menu: Play (level select), How to Play, Settings and Quit.
public class MainMenu : MonoBehaviour
{
    public GameObject mainPanel;
    public GameObject levelSelectPanel;
    public GameObject howToPlayPanel;
    public SettingsMenu settingsMenu;
    public Button playButton;
    public LevelData[] levels;
    public LevelSelectCard[] levelCards;
    public TMP_Text highScoreText;
    public TMP_Text totalStarsText;

    void Start()
    {
        Time.timeScale = 1f;
        ShowPanel(mainPanel);
        RefreshLevelCards();
        highScoreText.text = "HIGH SCORE  " + SaveSystem.Data.highScore.ToString("N0");
    }

    void Update()
    {
        // Esc / gamepad B goes back to the main panel
        bool back = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                 || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
        if (back)
        {
            if (settingsMenu.IsOpen) settingsMenu.Close();
            else if (!mainPanel.activeSelf) BackToMain();
        }

        // Hidden shortcut for demonstrations: Ctrl + Shift + U unlocks every level
        Keyboard k = Keyboard.current;
        if (k != null && k.leftCtrlKey.isPressed && k.leftShiftKey.isPressed && k.uKey.wasPressedThisFrame)
        {
            SaveSystem.Data.unlockedLevels = GameSession.LevelCount;
            SaveSystem.Save();
            RefreshLevelCards();
            AudioManager.Play(Sfx.PowerUp);
        }
    }

    void RefreshLevelCards()
    {
        SaveData d = SaveSystem.Data;
        int totalStars = 0;
        for (int i = 0; i < levelCards.Length && i < levels.Length; i++)
        {
            levelCards[i].Setup(i, levels[i], i < d.unlockedLevels, d.levelStars[i], d.levelBestScores[i]);
            totalStars += d.levelStars[i];
        }
        if (totalStarsText != null) totalStarsText.text = totalStars + " / " + (levels.Length * 3);
    }

    void ShowPanel(GameObject panel)
    {
        mainPanel.SetActive(panel == mainPanel);
        levelSelectPanel.SetActive(panel == levelSelectPanel);
        howToPlayPanel.SetActive(panel == howToPlayPanel);

        // Select the first button so keyboard / gamepad navigation works
        Button first = panel == mainPanel ? playButton : panel.GetComponentInChildren<Button>();
        if (first != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
    }

    // ---- buttons
    public void OpenLevelSelect() { ShowPanel(levelSelectPanel); }
    public void OpenHowToPlay() { ShowPanel(howToPlayPanel); }
    public void OpenSettings() { settingsMenu.Open(mainPanel); }
    public void BackToMain() { ShowPanel(mainPanel); }

    public void StartLevel(int index)
    {
        GameSession.selectedLevel = index;
        SceneFader.LoadScene("Gameplay");
    }

    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
