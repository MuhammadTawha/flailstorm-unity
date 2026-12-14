using System.Collections.Generic;
using NUnit.Framework;

// Unit tests for the pure game logic: score/combo, health, stars,
// the wave director and the save system.
public class ScoreSystemTests
{
    [Test]
    public void FirstKill_GivesBasePoints()
    {
        ScoreSystem s = new ScoreSystem();
        int points = s.AddKill(100);
        Assert.AreEqual(100, points);
        Assert.AreEqual(100, s.Score);
        Assert.AreEqual(1, s.Kills);
        Assert.AreEqual(1, s.Combo);
    }

    [Test]
    public void EveryFourKillsInACombo_RaisesMultiplier()
    {
        ScoreSystem s = new ScoreSystem();
        for (int i = 0; i < 3; i++) s.AddKill(10);
        Assert.AreEqual(1, s.Multiplier);
        s.AddKill(10);                 // 4th kill
        Assert.AreEqual(2, s.Multiplier);
        int points = s.AddKill(10);    // 5th kill is worth double
        Assert.AreEqual(20, points);
    }

    [Test]
    public void Multiplier_IsCappedAtFive()
    {
        ScoreSystem s = new ScoreSystem();
        for (int i = 0; i < 100; i++) s.AddKill(1);
        Assert.AreEqual(ScoreSystem.MaxMultiplier, s.Multiplier);
    }

    [Test]
    public void Combo_EndsWhenTimerRunsOut_ButBestComboIsKept()
    {
        ScoreSystem s = new ScoreSystem();
        s.AddKill(10);
        s.AddKill(10);
        s.Tick(s.comboWindow - 0.1f);
        Assert.AreEqual(2, s.Combo, "combo should still be alive");
        s.Tick(0.2f);
        Assert.AreEqual(0, s.Combo, "combo should have ended");
        Assert.AreEqual(2, s.BestCombo);
        Assert.AreEqual(1, s.Multiplier);
    }

    [Test]
    public void BreakCombo_ResetsCombo_NotScore()
    {
        ScoreSystem s = new ScoreSystem();
        s.AddKill(50);
        s.BreakCombo();
        Assert.AreEqual(0, s.Combo);
        Assert.AreEqual(50, s.Score);
    }

    [Test]
    public void AddPoints_IgnoresNegativeValues()
    {
        ScoreSystem s = new ScoreSystem();
        s.AddPoints(25);
        s.AddPoints(-100);
        Assert.AreEqual(25, s.Score);
    }
}

public class HealthSystemTests
{
    [Test]
    public void Damage_ReducesHealth_AndNeverGoesBelowZero()
    {
        HealthSystem h = new HealthSystem(100);
        Assert.AreEqual(30, h.TakeDamage(30));
        Assert.AreEqual(70, h.Current);
        Assert.AreEqual(70, h.TakeDamage(500));
        Assert.AreEqual(0, h.Current);
        Assert.IsTrue(h.IsDead);
    }

    [Test]
    public void Heal_IsClampedToMax()
    {
        HealthSystem h = new HealthSystem(100);
        h.TakeDamage(10);
        h.Heal(50);
        Assert.AreEqual(100, h.Current);
    }

    [Test]
    public void DeadTarget_CannotBeHealedOrDamaged()
    {
        HealthSystem h = new HealthSystem(10);
        h.TakeDamage(10);
        h.Heal(5);
        Assert.AreEqual(0, h.Current);
        Assert.AreEqual(0, h.TakeDamage(5));
    }

    [Test]
    public void Reset_RestoresFullHealth()
    {
        HealthSystem h = new HealthSystem(80);
        h.TakeDamage(80);
        h.Reset();
        Assert.AreEqual(80, h.Current);
        Assert.AreEqual(1f, h.Percent);
    }
}

public class StarRatingTests
{
    [Test]
    public void Loss_GivesZeroStars()
    {
        Assert.AreEqual(0, StarRating.Calculate(false, 0, 10f, 100f));
    }

    [TestCase(2, 200f, 1)]   // cleared, lost lives, slow
    [TestCase(0, 200f, 2)]   // no lives lost, slow
    [TestCase(1, 50f, 2)]    // lost a life, fast
    [TestCase(0, 50f, 3)]    // perfect
    public void Win_GivesOneToThreeStars(int livesLost, float time, int expected)
    {
        Assert.AreEqual(expected, StarRating.Calculate(true, livesLost, time, 100f));
    }

    [Test]
    public void FormatTime_UsesMinutesAndSeconds()
    {
        Assert.AreEqual("0:05", StarRating.FormatTime(5.7f));
        Assert.AreEqual("2:31", StarRating.FormatTime(151f));
        Assert.AreEqual("0:00", StarRating.FormatTime(-3f));
    }
}

public class WaveDirectorTests
{
    [Test]
    public void Plan_NeverSpendsMoreThanTheBudget_AndUsesOnlyAllowedTypes()
    {
        WaveDirector d = new WaveDirector();
        EnemyType[] allowed = { EnemyType.Shooter, EnemyType.Brute, EnemyType.Bomber };
        System.Random random = new System.Random(1);
        for (int budget = 1; budget < 40; budget++)
        {
            List<EnemyType> plan = d.PlanWave(budget, allowed, random);
            int spent = 0;
            foreach (EnemyType t in plan)
            {
                CollectionAssert.Contains(allowed, t);
                spent += WaveDirector.Cost(t);
            }
            Assert.LessOrEqual(spent, budget);
        }
    }

    [Test]
    public void Plan_WithCheapEnemies_SpendsTheWholeBudget()
    {
        WaveDirector d = new WaveDirector();
        List<EnemyType> plan = d.PlanWave(9, new[] { EnemyType.Chaser }, new System.Random(3));
        Assert.AreEqual(9, plan.Count);
    }

    [Test]
    public void Budget_GrowsEveryWave()
    {
        WaveDirector d = new WaveDirector();
        Assert.Less(d.BudgetForWave(0, 5, 3), d.BudgetForWave(1, 5, 3));
        Assert.Less(d.BudgetForWave(1, 5, 3), d.BudgetForWave(2, 5, 3));
    }

    [Test]
    public void Difficulty_AdaptsToPlayer_AndStaysInRange()
    {
        WaveDirector d = new WaveDirector();
        d.AdjustAfterWave(0, false);
        Assert.Greater(d.difficulty, 1f, "a perfect wave should raise difficulty");

        for (int i = 0; i < 20; i++) d.AdjustAfterWave(0, false);
        Assert.AreEqual(WaveDirector.MaxDifficulty, d.difficulty, 0.001f);

        for (int i = 0; i < 20; i++) d.AdjustAfterWave(100, true);
        Assert.AreEqual(WaveDirector.MinDifficulty, d.difficulty, 0.001f);
    }
}

public class SaveSystemTests
{
    string originalName;

    [SetUp]
    public void SetUp()
    {
        originalName = SaveSystem.fileName;
        SaveSystem.fileName = "editmode_test_save.json";
        SaveSystem.DeleteSave();
    }

    [TearDown]
    public void TearDown()
    {
        SaveSystem.DeleteSave();
        SaveSystem.fileName = originalName;
        SaveSystem.Load();
    }

    [Test]
    public void NewSave_HasOnlyLevelOneUnlocked()
    {
        Assert.AreEqual(1, SaveSystem.Data.unlockedLevels);
        Assert.AreEqual(0, SaveSystem.Data.highScore);
    }

    [Test]
    public void WinningALevel_UnlocksTheNextOne_AndKeepsBestStars()
    {
        SaveSystem.RecordLevelResult(0, 1000, 2, true);
        Assert.AreEqual(2, SaveSystem.Data.unlockedLevels);
        Assert.AreEqual(2, SaveSystem.Data.levelStars[0]);

        SaveSystem.RecordLevelResult(0, 500, 1, true);   // worse run
        Assert.AreEqual(2, SaveSystem.Data.levelStars[0], "stars never go down");
        Assert.AreEqual(1000, SaveSystem.Data.levelBestScores[0]);
    }

    [Test]
    public void LosingALevel_DoesNotUnlock_ButCanSetHighScore()
    {
        bool newHigh = SaveSystem.RecordLevelResult(0, 700, 0, false);
        Assert.IsTrue(newHigh);
        Assert.AreEqual(1, SaveSystem.Data.unlockedLevels);
        Assert.AreEqual(700, SaveSystem.Data.highScore);
        Assert.IsFalse(SaveSystem.RecordLevelResult(0, 300, 0, false));
    }

    [Test]
    public void Data_SurvivesSaveAndLoad()
    {
        SaveSystem.Data.musicVolume = 0.25f;
        SaveSystem.RecordLevelResult(1, 4321, 3, true);
        SaveSystem.Load();   // read back from disk
        Assert.AreEqual(4321, SaveSystem.Data.highScore);
        Assert.AreEqual(3, SaveSystem.Data.levelStars[1]);
        Assert.AreEqual(0.25f, SaveSystem.Data.musicVolume, 0.0001f);
        StringAssert.Contains("editmode_test_save.json", SaveSystem.FilePath);
    }
}
