using UnityEngine;

// Controls Time.timeScale for game-feel effects:
//   - Hit stop: the game freezes for a split second on a heavy hit
//   - Slow motion: big moments (boss kill, level clear) play in slow motion
//   - Pause: time stops completely
// Only this script changes timeScale, so the effects never fight each other.
public class TimeController : MonoBehaviour
{
    public static TimeController Instance;

    public bool Paused;

    float hitStopTimer;
    float slowTimer;
    float slowScale = 1f;
    float baseFixedDeltaTime;

    void Awake()
    {
        Instance = this;
        baseFixedDeltaTime = 1f / 60f;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = baseFixedDeltaTime;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 1f / 60f;
    }

    public static void HitStop(float seconds)
    {
        if (Instance != null) Instance.hitStopTimer = Mathf.Max(Instance.hitStopTimer, seconds);
    }

    public static void SlowMotion(float scale, float seconds)
    {
        if (Instance == null) return;
        Instance.slowScale = scale;
        Instance.slowTimer = Mathf.Max(Instance.slowTimer, seconds);
    }

    void Update()
    {
        if (Paused)
        {
            Time.timeScale = 0f;
            return;
        }

        // These timers use unscaled time, so they still count down in slow motion
        hitStopTimer -= Time.unscaledDeltaTime;
        slowTimer -= Time.unscaledDeltaTime;

        float scale = 1f;
        if (slowTimer > 0f) scale = slowScale;
        if (hitStopTimer > 0f) scale = 0.03f;

        Time.timeScale = scale;
        // Keep physics smooth in slow motion by stepping it more often
        Time.fixedDeltaTime = baseFixedDeltaTime * Mathf.Max(scale, 0.1f);
    }
}
