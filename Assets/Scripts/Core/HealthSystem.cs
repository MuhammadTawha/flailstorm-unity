using UnityEngine;

// Simple health counter used by the player, enemies and the boss.
// It is a plain C# class so it can be unit tested without a scene.
public class HealthSystem
{
    public int Max { get; private set; }
    public int Current { get; private set; }

    public bool IsDead { get { return Current <= 0; } }
    public float Percent { get { return Max > 0 ? (float)Current / Max : 0f; } }

    public HealthSystem(int max)
    {
        Max = Mathf.Max(1, max);
        Current = Max;
    }

    // Returns how much damage was really taken (health never goes below 0)
    public int TakeDamage(int amount)
    {
        if (amount <= 0 || IsDead) return 0;
        int before = Current;
        Current = Mathf.Max(0, Current - amount);
        return before - Current;
    }

    public void Heal(int amount)
    {
        if (amount <= 0 || IsDead) return;
        Current = Mathf.Min(Max, Current + amount);
    }

    public void Reset()
    {
        Current = Max;
    }
}
