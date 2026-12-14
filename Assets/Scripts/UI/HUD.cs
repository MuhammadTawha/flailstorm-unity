using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The in-game heads-up display.
// Every frame it reads the current values from the GameManager and the player
// (health, lives, score, timer, combo, dash) and animates the UI toward them.
// Other scripts call ShowBanner / ShowPrompt / ShowBoss for big messages.
public class HUD : MonoBehaviour
{
    [Header("Health & lives")]
    public Image healthFill;
    public Image healthTrail;          // white bar that slowly catches up (shows damage taken)
    public TMP_Text healthText;
    public Image[] lifeIcons;
    public Color lifeOnColor = new Color(0.13f, 0.9f, 1f);
    public Color lifeOffColor = new Color(1f, 1f, 1f, 0.12f);

    [Header("Score & time")]
    public TMP_Text scoreText;
    public TMP_Text highScoreText;
    public TMP_Text timerText;
    public RectTransform scoreRect;

    [Header("Wave")]
    public TMP_Text levelText;
    public TMP_Text waveText;
    public TMP_Text enemiesText;

    [Header("Combo")]
    public CanvasGroup comboGroup;
    public RectTransform comboRect;
    public TMP_Text comboMultiplierText;
    public TMP_Text comboCountText;
    public Image comboBar;
    public Color[] multiplierColors;

    [Header("Abilities")]
    public Image dashFill;
    public TMP_Text dashLabel;
    public CanvasGroup powerUpGroup;
    public TMP_Text powerUpText;
    public Image powerUpFill;

    [Header("Banner")]
    public Animator bannerAnimator;
    public TMP_Text bannerTitle;
    public TMP_Text bannerSubtitle;
    public TMP_Text countdownText;
    public Animator countdownAnimator;

    [Header("Prompt")]
    public CanvasGroup promptGroup;
    public TMP_Text promptText;

    [Header("Boss")]
    public CanvasGroup bossGroup;
    public Image bossFill;
    public TMP_Text bossNameText;
    public TMP_Text bossStateText;

    [Header("Damage flash")]
    public Image damageFlash;

    GameManager gm;
    float shownScore;
    int lastScore;
    float lastHealth = 1f;
    float scorePunch;
    float comboPunch;
    float promptAlpha;
    float promptHideTimer = -1f;
    float powerUpTime;
    float powerUpDuration = 1f;
    BossController boss;

    void Start()
    {
        gm = GameManager.Instance;
        if (comboGroup != null) comboGroup.alpha = 0f;
        if (powerUpGroup != null) powerUpGroup.alpha = 0f;
        if (bossGroup != null) bossGroup.alpha = 0f;
        if (promptGroup != null) promptGroup.alpha = 0f;
        if (highScoreText != null) highScoreText.text = "BEST " + SaveSystem.Data.highScore.ToString("N0");
        if (gm != null && levelText != null) levelText.text = "LEVEL " + (gm.LevelIndex + 1) + "  ·  " + gm.Level.levelName.ToUpper();
        if (waveText != null) waveText.text = "GET READY";
        if (enemiesText != null) enemiesText.text = "";
    }

    void Update()
    {
        if (gm == null) return;
        float dt = Time.unscaledDeltaTime;
        PlayerController player = gm.player;

        // ---- health (fill snaps, trail follows slowly)
        if (player != null)
        {
            float health = player.Health.Percent;
            healthFill.fillAmount = Mathf.Lerp(healthFill.fillAmount, health, 20f * dt);
            healthTrail.fillAmount = Mathf.MoveTowards(healthTrail.fillAmount, health, 0.5f * dt);
            if (healthTrail.fillAmount < health) healthTrail.fillAmount = health;
            healthText.text = player.Health.Current.ToString();

            // red when low
            healthFill.color = health < 0.3f ? Color.Lerp(new Color(1f, 0.2f, 0.35f), Color.white, Mathf.PingPong(Time.unscaledTime * 3f, 0.4f)) : new Color(0.13f, 0.9f, 1f);

            if (health < lastHealth && damageFlash != null) damageFlash.color = new Color(1f, 0.1f, 0.25f, 0.35f);
            lastHealth = health;

            dashFill.fillAmount = player.DashReady01;
            dashLabel.color = player.DashReady01 >= 1f ? Color.white : new Color(1f, 1f, 1f, 0.35f);
        }
        if (damageFlash != null)
        {
            Color c = damageFlash.color;
            c.a = Mathf.MoveTowards(c.a, 0f, dt * 1.2f);
            damageFlash.color = c;
        }

        // ---- lives
        for (int i = 0; i < lifeIcons.Length; i++)
            lifeIcons[i].color = i < gm.Lives ? lifeOnColor : lifeOffColor;

        // ---- score rolls up toward the real value
        int score = gm.Score.Score;
        if (score > lastScore) scorePunch = 1f;
        lastScore = score;
        shownScore = Mathf.Lerp(shownScore, score, 12f * dt);
        if (Mathf.Abs(shownScore - score) < 1f) shownScore = score;
        scoreText.text = Mathf.RoundToInt(shownScore).ToString("N0");
        scorePunch = Mathf.MoveTowards(scorePunch, 0f, dt * 5f);
        if (scoreRect != null) scoreRect.localScale = Vector3.one * (1f + scorePunch * 0.12f);

        // ---- timer
        timerText.text = StarRating.FormatTime(gm.LevelTime);

        // ---- wave and enemies
        if (boss != null)
        {
            waveText.text = "BOSS FIGHT";
            enemiesText.text = gm.spawner.EnemiesRemaining > 0 ? gm.spawner.EnemiesRemaining + " ENEMIES" : "";
        }
        else if (gm.spawner != null && gm.spawner.CurrentWave > 0)
        {
            waveText.text = "WAVE " + gm.spawner.CurrentWave + " / " + gm.spawner.TotalWaves;
            enemiesText.text = gm.spawner.EnemiesRemaining + " ENEMIES";
        }

        // ---- combo
        ScoreSystem s = gm.Score;
        float comboTarget = s.Combo >= 2 ? 1f : 0f;
        comboGroup.alpha = Mathf.MoveTowards(comboGroup.alpha, comboTarget, dt * 6f);
        if (s.Combo >= 2)
        {
            // Big number = kills in a row, small text = the score multiplier it gives
            comboMultiplierText.text = s.Combo.ToString();
            comboCountText.text = s.Multiplier > 1 ? "COMBO  ·  x" + s.Multiplier + " SCORE" : "COMBO";
            comboBar.fillAmount = s.ComboTimeLeft01;
            if (multiplierColors != null && multiplierColors.Length > 0)
            {
                Color mc = multiplierColors[Mathf.Clamp(s.Multiplier - 1, 0, multiplierColors.Length - 1)];
                comboMultiplierText.color = mc;
                comboBar.color = mc;
            }
        }
        comboPunch = Mathf.MoveTowards(comboPunch, 0f, dt * 4f);
        if (comboRect != null) comboRect.localScale = Vector3.one * (1f + comboPunch * 0.35f);

        // ---- power-up timer
        if (powerUpTime > 0f)
        {
            powerUpTime -= Time.deltaTime;
            powerUpFill.fillAmount = powerUpTime / powerUpDuration;
        }
        powerUpGroup.alpha = Mathf.MoveTowards(powerUpGroup.alpha, powerUpTime > 0f ? 1f : 0f, dt * 5f);

        // ---- prompt
        if (promptHideTimer > 0f)
        {
            promptHideTimer -= dt;
            if (promptHideTimer <= 0f) promptAlpha = 0f;
        }
        promptGroup.alpha = Mathf.MoveTowards(promptGroup.alpha, promptAlpha, dt * 4f);

        // ---- boss bar
        if (boss != null)
        {
            bossFill.fillAmount = Mathf.Lerp(bossFill.fillAmount, boss.Health.Percent, 10f * dt);
            bossStateText.text = boss.IsShielded ? "SHIELDED" : (boss.IsEnraged ? "OVERDRIVE" : "EXPOSED");
            bossGroup.alpha = Mathf.MoveTowards(bossGroup.alpha, 1f, dt * 3f);
        }
        else
        {
            bossGroup.alpha = Mathf.MoveTowards(bossGroup.alpha, 0f, dt * 3f);
        }
    }

    // ------------------------------------------------------------------ messages
    public void ShowBanner(string title, string subtitle, Color color)
    {
        bannerTitle.text = title;
        bannerTitle.color = color;
        bannerSubtitle.text = subtitle;
        bannerAnimator.Play("BannerShow", 0, 0f);
    }

    public void ShowCountdown(string text)
    {
        countdownText.text = text;
        countdownAnimator.Play("CountdownPop", 0, 0f);
    }

    public void ShowPrompt(string text)
    {
        promptText.text = text;
        promptAlpha = 1f;
        promptHideTimer = -1f;
    }

    // Hides the prompt now, or after a delay
    public void HidePrompt(float delay = 0f)
    {
        if (delay <= 0f) promptAlpha = 0f;
        else promptHideTimer = delay;
    }

    public void PunchCombo()
    {
        comboPunch = 1f;
    }

    public void ShowPowerUp(string name, Color color, float seconds)
    {
        powerUpText.text = name;
        powerUpText.color = color;
        powerUpFill.color = color;
        powerUpDuration = seconds;
        powerUpTime = seconds;
    }

    public void ShowBoss(BossController newBoss)
    {
        boss = newBoss;
        bossNameText.text = newBoss.bossName;
        bossFill.fillAmount = 1f;
    }

    public void HideBoss()
    {
        boss = null;
    }
}
