using System.Collections.Generic;
using UnityEngine;

// The kinds of enemy in the game
public enum EnemyType { Chaser, Shooter, Splitter, Bomber, Brute, Mini }

// WaveDirector decides WHICH enemies appear in each wave.
//
// Every wave gets a "threat budget". Each enemy type has a cost (a Brute
// costs more than a Chaser). The director keeps buying random enemies that the
// level allows until the budget is spent. This keeps waves different every
// time while their difficulty stays under control.
//
// It also adapts to the player (dynamic difficulty): playing well raises the
// difficulty slightly, and losing a life lowers it.
public class WaveDirector
{
    public const float MinDifficulty = 0.75f;
    public const float MaxDifficulty = 1.35f;

    public float difficulty = 1f;

    public static int Cost(EnemyType type)
    {
        switch (type)
        {
            case EnemyType.Shooter: return 2;
            case EnemyType.Splitter: return 2;
            case EnemyType.Bomber: return 2;
            case EnemyType.Brute: return 4;
            default: return 1;   // Chaser and Mini
        }
    }

    // Budget grows each wave, then is scaled by the current difficulty
    public int BudgetForWave(int waveIndex, int startBudget, int budgetPerWave)
    {
        float raw = startBudget + budgetPerWave * waveIndex;
        return Mathf.Max(1, Mathf.RoundToInt(raw * difficulty));
    }

    // Spends the budget on random allowed enemies and returns the list
    public List<EnemyType> PlanWave(int budget, EnemyType[] allowed, System.Random random)
    {
        List<EnemyType> plan = new List<EnemyType>();
        if (allowed == null || allowed.Length == 0) return plan;

        int remaining = budget;
        List<EnemyType> affordable = new List<EnemyType>();

        while (remaining > 0)
        {
            affordable.Clear();
            foreach (EnemyType type in allowed)
            {
                if (Cost(type) <= remaining) affordable.Add(type);
            }
            if (affordable.Count == 0) break;

            EnemyType pick = affordable[random.Next(affordable.Count)];
            plan.Add(pick);
            remaining -= Cost(pick);
        }
        return plan;
    }

    // Called after each wave: adjusts the difficulty for the next wave
    public void AdjustAfterWave(int damageTaken, bool lostLife)
    {
        if (lostLife) difficulty -= 0.15f;        // struggling: make it easier
        else if (damageTaken == 0) difficulty += 0.1f;  // perfect wave: push harder
        else if (damageTaken < 30) difficulty += 0.05f; // doing well

        difficulty = Mathf.Clamp(difficulty, MinDifficulty, MaxDifficulty);
    }
}
