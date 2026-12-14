using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The GameOver scene: shows "LEVEL CLEAR" or "CORE DESTROYED" with the stats of
// the run. The score counts up, the stars pop in one by one, and the buttons
// let the player go to the next level, retry instantly (R) or go to the menu.
public class ResultsScreen : MonoBehaviour
{
    public LevelData[] levels;

    [Header("Texts")]
    public TMP_Text titleText;
    public TMP_Text subtitleText;
    public TMP_Text scoreText;
    public TMP_Text timeText;
    public TMP_Text killsText;
    public TMP_Text comboText;
    public TMP_Text livesText;
    public TMP_Text highScoreText;
    public GameObject newHighScoreBadge;

    [Header("Stars")]
    public Image[] stars;
    public TMP_Text[] starLabels;
    public GameObject starsRow;
    public Color starOnColor = new Color(1f, 0.82f, 0.25f);
    public Color starOffColor = new Color(1f, 1f, 1f, 0.12f);

    [Header("Buttons")]
    public Button nextButton;
    public Button retryButton;
    public Button menuButton;
    public TMP_Text nextLabel;

    [Header("Colours")]
    public Color winColor = new Color(0.3f, 1f, 0.6f);
    public Color loseColor = new Color(1f, 0.2f, 0.35f);
    public Image titleUnderline;

    bool isLastLevel;

    void Start()
    {
        Time.timeScale = 1f;
        int levelIndex = Mathf.Clamp(GameSession.selectedLevel, 0, levels.Length - 1);
        LevelData level = levels[levelIndex];
        bool won = GameSession.lastWon;
        isLastLevel = levelIndex >= levels.Length - 1;

        // Title
        if (won) titleText.text = isLastLevel ? "STORM CONQUERED" : "LEVEL CLEAR";
        else titleText.text = "CORE DESTROYED";
        Color c = won ? winColor : loseColor;
        titleText.color = c;
        titleUnderline.color = c;
        subtitleText.text = "LEVEL " + (levelIndex + 1) + "  ·  " + level.levelName.ToUpper();

        // Stats (score is counted up in Reveal)
        scoreText.text = "0";
        timeText.text = StarRating.FormatTime(GameSession.lastTime);
        killsText.text = GameSession.lastKills.ToString();
        comboText.text = GameSession.lastBestCombo.ToString();
        livesText.text = GameSession.lastLivesLeft.ToString();
        highScoreText.text = "HIGH SCORE  " + SaveSystem.Data.highScore.ToString("N0");
        newHighScoreBadge.SetActive(false);

        // Star labels explain how to earn each star
        starLabels[0].text = "CLEAR THE LEVEL";
        starLabels[1].text = "NO LIVES LOST";
        starLabels[2].text = "UNDER " + StarRating.FormatTime(level.parTime);
        foreach (Image s in stars) s.color = starOffColor;

        // Buttons
        nextButton.gameObject.SetActive(won && !isLastLevel);
        if (won && isLastLevel) nextLabel.text = "MENU";

        AudioManager.Play(won ? Sfx.LevelClear : Sfx.GameOver);

        Button first = won && !isLastLevel ? nextButton : retryButton;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(first.gameObject);

        StartCoroutine(Reveal());
    }

    IEnumerator Reveal()
    {
        yield return new WaitForSeconds(0.6f);

        // Count the score up with ticking sounds
        int target = GameSession.lastScore;
        float t = 0f;
        float duration = Mathf.Clamp(target / 4000f, 0.6f, 1.6f);
        float tick = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            tick -= Time.deltaTime;
            int shown = Mathf.RoundToInt(Mathf.Lerp(0, target, Mathf.SmoothStep(0f, 1f, t / duration)));
            scoreText.text = shown.ToString("N0");
            if (tick <= 0f)
            {
                AudioManager.Play(Sfx.Tick, 0.4f, 1f + t / duration * 0.5f, 0f);
                tick = 0.06f;
            }
            yield return null;
        }
        scoreText.text = target.ToString("N0");

        // Stars pop in one at a time
        for (int i = 0; i < stars.Length; i++)
        {
            yield return new WaitForSeconds(0.3f);
            if (i < GameSession.lastStars)
            {
                stars[i].color = starOnColor;
                StartCoroutine(Punch(stars[i].rectTransform, 1.6f));
                AudioManager.Play(Sfx.StarPop, 1f, 1f + i * 0.12f, 0f);
            }
        }

        if (GameSession.lastNewHighScore)
        {
            yield return new WaitForSeconds(0.3f);
            newHighScoreBadge.SetActive(true);
            StartCoroutine(Punch(newHighScoreBadge.GetComponent<RectTransform>(), 1.4f));
            AudioManager.Play(Sfx.PowerUp);
        }
    }

    IEnumerator Punch(RectTransform target, float amount)
    {
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.deltaTime;
            float k = t / 0.35f;
            target.localScale = Vector3.one * Mathf.Lerp(amount, 1f, 1f - (1f - k) * (1f - k));
            yield return null;
        }
        target.localScale = Vector3.one;
    }

    void Update()
    {
        // R = instant restart
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) Retry();
    }

    // ---- buttons
    public void NextLevel()
    {
        if (isLastLevel)
        {
            MainMenuButton();
            return;
        }
        GameSession.selectedLevel = Mathf.Min(GameSession.selectedLevel + 1, levels.Length - 1);
        SceneFader.LoadScene("Gameplay");
    }

    public void Retry()
    {
        SceneFader.LoadScene("Gameplay");
    }

    public void MainMenuButton()
    {
        SceneFader.LoadScene("MainMenu");
    }
}
