using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Long "smoke" tests: the AutoPilot bot plays real levels from start to
// finish. This proves the waves, the flail physics, the boss and the win flow
// all work together. The bot cannot be hurt (godMode) so the test is about the
// level systems, not about how well the bot plays.
public class LevelPlaythroughTests
{
    string originalSaveName;

    [SetUp]
    public void SetUp()
    {
        originalSaveName = SaveSystem.fileName;
        SaveSystem.fileName = "playthrough_test_save.json";
        SaveSystem.DeleteSave();
        GameSession.tutorialShownThisSession = true;
    }

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        SaveSystem.DeleteSave();
        SaveSystem.fileName = originalSaveName;
    }

    IEnumerator PlayLevel(int level, bool bossOnly, float timeout)
    {
        GameSession.selectedLevel = level;
        SceneManager.LoadScene("Gameplay");
        yield return null;
        yield return null;

        GameManager gm = GameManager.Instance;
        gm.player.godMode = true;
        gm.player.gameObject.AddComponent<AutoPilot>();
        gm.spawner.skipToBoss = bossOnly;

        // Run the game 3x faster so the test finishes sooner
        TimeController.Instance.enabled = false;
        Time.timeScale = 3f;

        float t = 0f;
        while (SceneManager.GetActiveScene().name != "GameOver" && t < timeout)
        {
            t += Time.unscaledDeltaTime;
            if (TimeController.Instance != null && TimeController.Instance.enabled) TimeController.Instance.enabled = false;
            if (Time.timeScale != 3f && gm != null && gm.State == GameState.Playing) Time.timeScale = 3f;
            yield return null;
        }
        Debug.Log("[Playthrough] Level " + (level + 1) + " finished in " + t.ToString("0.0") + "s real time, score " + GameSession.lastScore + ", kills " + GameSession.lastKills);
        Assert.AreEqual("GameOver", SceneManager.GetActiveScene().name, "the level did not finish in time");
        Assert.IsTrue(GameSession.lastWon);
    }

    [UnityTest, Timeout(400000)]
    public IEnumerator Bot_ClearsLevel1()
    {
        yield return PlayLevel(0, false, 240f);
        Assert.GreaterOrEqual(GameSession.lastKills, 15);
    }

    [UnityTest, Timeout(400000)]
    public IEnumerator Bot_ClearsLevel2()
    {
        yield return PlayLevel(1, false, 300f);
        Assert.GreaterOrEqual(GameSession.lastKills, 20);
    }

    [UnityTest, Timeout(400000)]
    public IEnumerator Bot_DefeatsTheBoss()
    {
        yield return PlayLevel(3, true, 300f);
        Assert.Greater(GameSession.lastScore, 5000, "the boss is worth 5000 points");
    }
}
