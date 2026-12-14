using System.Collections;
using UnityEngine;

public enum GameState { Intro, Playing, LevelClear, GameOver }

// The "brain" of the Gameplay scene. It:
//   - loads the chosen level's settings (LevelData)
//   - runs the intro / tutorial / countdown
//   - keeps the score, combo, timer and lives
//   - reacts to events (enemy killed, player hurt, wave cleared, boss defeated)
//   - decides win / lose, saves the result and opens the GameOver scene
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Levels (in order)")]
    public LevelData[] levels;
    public int startingLives = 3;

    [Header("Scene references")]
    public PlayerController player;
    public FlailBall ball;
    public WaveSpawner spawner;
    public HUD hud;
    public TutorialGuide tutorial;
    public ElectricZone[] electricZones;
    public LaserFence laserFence;
    public Renderer[] accentRenderers;      // glowing wall strips tinted per level
    public Light accentLight;

    [Header("Prefabs")]
    public FloatingText floatingTextPrefab;

    public LevelData Level { get; private set; }
    public int LevelIndex { get; private set; }
    public GameState State { get; private set; }
    public ScoreSystem Score { get; private set; }
    public int Lives { get; private set; }
    public float LevelTime { get; private set; }
    public bool TimerRunning { get; private set; }
    public int LivesLost { get; private set; }

    // The player can only be hurt during the actual game, not on the end screens
    public bool CanPlayerBeHurt { get { return State == GameState.Playing || State == GameState.Intro; } }

    int damageThisWave;
    bool lostLifeThisWave;
    int lastMultiplier = 1;

    void Awake()
    {
        Instance = this;
        Score = new ScoreSystem();

        LevelIndex = Mathf.Clamp(GameSession.selectedLevel, 0, levels.Length - 1);
        Level = levels[LevelIndex];
        Lives = startingLives;
        State = GameState.Intro;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        ApplyLevelSettings();
        StartCoroutine(IntroRoutine());
    }

    // Turns hazards on/off and tints the arena for this level
    void ApplyLevelSettings()
    {
        for (int i = 0; i < electricZones.Length; i++)
        {
            if (electricZones[i] != null) electricZones[i].gameObject.SetActive(i < Level.electricZones);
        }
        if (laserFence != null) laserFence.gameObject.SetActive(Level.laserFence);

        foreach (Renderer r in accentRenderers)
        {
            if (r != null)
            {
                r.material.EnableKeyword("_EMISSION");
                r.material.SetColor("_EmissionColor", Level.accentColor * 1.4f);
            }
        }
        if (accentLight != null) accentLight.color = Level.accentColor;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayMusic(Level.bossFight ? AudioManager.Instance.bossMusic : AudioManager.Instance.gameMusic);
    }

    IEnumerator IntroRoutine()
    {
        hud.ShowBanner("LEVEL " + (LevelIndex + 1), Level.levelName.ToUpper(), Level.accentColor);
        yield return new WaitForSeconds(2f);

        bool tutorialNeeded = Level.showTutorial && !GameSession.tutorialShownThisSession && tutorial != null;
        if (tutorialNeeded)
        {
            yield return StartCoroutine(tutorial.Run(player, ball, spawner, hud));
            GameSession.tutorialShownThisSession = true;
        }
        else
        {
            // A quick reminder of the controls instead of the full tutorial
            hud.ShowPrompt("<color=#22E6FF>MOVE</color> WASD / Stick     <color=#22E6FF>DASH</color> Space / (A)     <color=#22E6FF>PAUSE</color> Esc / Start");
            for (int i = 3; i > 0; i--)
            {
                hud.ShowCountdown(i.ToString());
                AudioManager.Play(Sfx.Tick);
                yield return new WaitForSeconds(0.7f);
            }
            hud.ShowCountdown("GO!");
            AudioManager.Play(Sfx.Go);
            hud.HidePrompt(3f);
        }

        // The player may have lost every life during the tutorial
        if (State != GameState.Intro) yield break;

        State = GameState.Playing;
        TimerRunning = true;
        spawner.Begin(Level);
    }

    void Update()
    {
        if (State != GameState.Playing) return;

        if (TimerRunning) LevelTime += Time.deltaTime;
        Score.Tick(Time.deltaTime);
        if (Score.Combo == 0) lastMultiplier = 1;
    }

    // ------------------------------------------------------------------ scoring
    public void OnEnemyKilled(Enemy enemy)
    {
        int points = Score.AddKill(enemy.scoreValue);
        FloatingText.Spawn(enemy.transform.position + Vector3.forward * 0.6f, "+" + points, enemy.glowColor, 1.1f);

        // Multiplier went up: celebrate
        if (Score.Multiplier > lastMultiplier)
        {
            lastMultiplier = Score.Multiplier;
            AudioManager.Play(Sfx.ComboUp, 0.8f, 1f + Score.Multiplier * 0.08f);
            hud.PunchCombo();
            if (Score.Multiplier >= 3) TimeController.SlowMotion(0.35f, 0.35f);
        }

        // Shout-outs for long combos
        string shout = ComboShout(Score.Combo);
        if (shout != null && player != null)
            FloatingText.Spawn(player.transform.position + Vector3.forward, shout, new Color(1f, 0.82f, 0.25f), 1.5f);
    }

    static string ComboShout(int combo)
    {
        switch (combo)
        {
            case 5: return "NICE!";
            case 10: return "GREAT!";
            case 15: return "SMASHING!";
            case 25: return "UNSTOPPABLE!";
            case 40: return "STORMBREAKER!";
            default: return null;
        }
    }

    public void AddShard(int points, Vector3 position)
    {
        Score.AddPoints(points);
    }

    public void AddBonus(int points, Vector3 position, string label)
    {
        Score.AddPoints(points);
        FloatingText.Spawn(position, label + " +" + points, new Color(0.5f, 1f, 0.8f), 0.9f);
    }

    // ------------------------------------------------------------------ player
    public void OnPlayerDamaged(int amount)
    {
        damageThisWave += amount;
        Score.BreakCombo();
        lastMultiplier = 1;
    }

    public void OnPlayerDeath()
    {
        Lives--;
        LivesLost++;
        lostLifeThisWave = true;
        Score.BreakCombo();

        if (Lives <= 0) StartCoroutine(GameOverRoutine());
        else StartCoroutine(RespawnRoutine());
    }

    IEnumerator RespawnRoutine()
    {
        TimeController.SlowMotion(0.3f, 0.8f);
        hud.ShowBanner("CORE LOST", Lives + (Lives == 1 ? " LIFE LEFT" : " LIVES LEFT"), new Color(1f, 0.25f, 0.4f));
        yield return new WaitForSecondsRealtime(1.2f);
        if (State == GameState.Playing || State == GameState.Intro) player.Respawn();
    }

    // ------------------------------------------------------------------ waves
    public void OnWaveStarted(int wave, int totalWaves)
    {
        damageThisWave = 0;
        lostLifeThisWave = false;
        string title = wave == totalWaves ? "FINAL WAVE" : "WAVE " + wave;
        hud.ShowBanner(title, wave + " / " + totalWaves, Level.accentColor);
        AudioManager.Play(Sfx.WaveStart, 0.8f);
    }

    public void OnWaveCleared(int wave)
    {
        int bonus = 250 * wave;
        Score.AddPoints(bonus);
        hud.ShowBanner("WAVE CLEARED", "+" + bonus + " BONUS", new Color(0.3f, 1f, 0.6f));
        AudioManager.Play(Sfx.WaveClear);

        spawner.director.AdjustAfterWave(damageThisWave, lostLifeThisWave);
        if (laserFence != null && laserFence.gameObject.activeInHierarchy) laserFence.Shrink();
    }

    public void OnBossIncoming()
    {
        hud.ShowBanner("WARNING", "THE CORE WARDEN APPROACHES", new Color(1f, 0.2f, 0.35f));
        AudioManager.Play(Sfx.BossRoar, 0.8f, 0.8f);
        CameraRig.Shake(0.4f);
    }

    public void OnBossSpawned(BossController boss)
    {
        hud.ShowBoss(boss);
        hud.ShowBanner("BREAK THE SHIELDS", "Smash the 4 plates to expose the core", new Color(0.6f, 0.4f, 1f));
    }

    public void OnBossDefeated(BossController boss)
    {
        Score.AddKill(boss.scoreValue);
        FloatingText.Spawn(boss.transform.position, "+" + boss.scoreValue, new Color(1f, 0.85f, 0.2f), 2f);
        hud.HideBoss();
        OnAllWavesCleared();
    }

    public void OnAllWavesCleared()
    {
        if (State != GameState.Playing) return;
        StartCoroutine(LevelClearRoutine());
    }

    // ------------------------------------------------------------------ win / lose
    IEnumerator LevelClearRoutine()
    {
        State = GameState.LevelClear;
        TimerRunning = false;

        // End-of-level bonuses
        int lifeBonus = Lives * 1000;
        int timeBonus = Mathf.Max(0, Mathf.RoundToInt((Level.parTime - LevelTime) * 20f));
        Score.AddPoints(lifeBonus + timeBonus);

        TimeController.SlowMotion(0.25f, 1.2f);
        AudioManager.Play(Sfx.LevelClear);
        hud.ShowBanner("LEVEL CLEAR", "+" + (lifeBonus + timeBonus) + " BONUS", new Color(0.3f, 1f, 0.6f));
        if (player != null) player.inputEnabled = false;

        FinishLevel(true);
        yield return new WaitForSecondsRealtime(2.8f);
        SceneFader.LoadScene("GameOver");
    }

    IEnumerator GameOverRoutine()
    {
        State = GameState.GameOver;
        TimerRunning = false;

        TimeController.SlowMotion(0.25f, 1.5f);
        AudioManager.Play(Sfx.GameOver);
        hud.ShowBanner("SYSTEM FAILURE", "ALL LIVES LOST", new Color(1f, 0.2f, 0.35f));

        FinishLevel(false);
        yield return new WaitForSecondsRealtime(2.8f);
        SceneFader.LoadScene("GameOver");
    }

    // Saves the result and passes it to the GameOver scene
    void FinishLevel(bool won)
    {
        int stars = StarRating.Calculate(won, LivesLost, LevelTime, Level.parTime);

        GameSession.lastWon = won;
        GameSession.lastScore = Score.Score;
        GameSession.lastKills = Score.Kills;
        GameSession.lastBestCombo = Score.BestCombo;
        GameSession.lastLivesLeft = Lives;
        GameSession.lastTime = LevelTime;
        GameSession.lastStars = stars;
        GameSession.lastNewHighScore = SaveSystem.RecordLevelResult(LevelIndex, Score.Score, stars, won);
    }

    // Test / debug helper: instantly wins the level
    public void DebugWinLevel()
    {
        if (State == GameState.Intro)
        {
            StopAllCoroutines();
            State = GameState.Playing;
        }
        OnAllWavesCleared();
    }
}
