using UnityEngine;

// Keeps the score, kill count and combo.
// A combo grows every time an enemy dies within "comboWindow" seconds of the
// last kill. Every 4 kills in a combo raise the score multiplier by 1 (max x5).
// This is a plain C# class (not a MonoBehaviour) so it is easy to unit test.
public class ScoreSystem
{
    public const int MaxMultiplier = 5;
    public const int KillsPerMultiplier = 4;

    public int Score { get; private set; }
    public int Kills { get; private set; }
    public int Combo { get; private set; }
    public int BestCombo { get; private set; }

    public float comboWindow = 2.5f;
    float comboTimer;

    // x1 for kills 1-3, x2 for 4-7, x3 for 8-11 ... up to x5
    public int Multiplier
    {
        get { return Mathf.Min(1 + Combo / KillsPerMultiplier, MaxMultiplier); }
    }

    // 1 = combo just refreshed, 0 = combo about to end
    public float ComboTimeLeft01
    {
        get { return Combo > 0 ? Mathf.Clamp01(comboTimer / comboWindow) : 0f; }
    }

    // Adds a kill and returns how many points it was worth after the multiplier
    public int AddKill(int basePoints)
    {
        Kills++;
        Combo++;
        if (Combo > BestCombo) BestCombo = Combo;
        comboTimer = comboWindow;

        int points = basePoints * Multiplier;
        Score += points;
        return points;
    }

    // Adds points that do not count as a kill (shards, bonuses)
    public int AddPoints(int points)
    {
        if (points < 0) points = 0;
        Score += points;
        return points;
    }

    // Call every frame: the combo ends when the timer runs out
    public void Tick(float deltaTime)
    {
        if (Combo == 0) return;
        comboTimer -= deltaTime;
        if (comboTimer <= 0f) BreakCombo();
    }

    // Getting hit or the timer running out resets the combo
    public void BreakCombo()
    {
        Combo = 0;
        comboTimer = 0f;
    }
}
