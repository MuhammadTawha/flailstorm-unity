using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Play mode tests: they load the real scenes and check that the game works
// (scene loading, keyboard movement, collisions, scoring, win, lose, restart).
// InputTestFixture lets the tests press keys on a virtual keyboard.
public class GameplayTests : InputTestFixture
{
    Keyboard keyboard;
    string originalSaveName;

    public override void Setup()
    {
        base.Setup();
        keyboard = InputSystem.AddDevice<Keyboard>();
        originalSaveName = SaveSystem.fileName;
        SaveSystem.fileName = "playmode_test_save.json";
        SaveSystem.DeleteSave();
        GameSession.selectedLevel = 0;
        GameSession.tutorialShownThisSession = true;   // skip the tutorial unless a test wants it
        Time.timeScale = 1f;
    }

    public override void TearDown()
    {
        Time.timeScale = 1f;
        SaveSystem.DeleteSave();
        SaveSystem.fileName = originalSaveName;
        base.TearDown();
    }

    IEnumerator LoadScene(string name)
    {
        SceneManager.LoadScene(name);
        yield return null;
        yield return null;
        Assert.AreEqual(name, SceneManager.GetActiveScene().name);
    }

    IEnumerator WaitForScene(string name, float timeout)
    {
        float t = 0f;
        while (SceneManager.GetActiveScene().name != name && t < timeout)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        Assert.AreEqual(name, SceneManager.GetActiveScene().name, "scene " + name + " did not load in time");
        yield return null;
    }

    // ------------------------------------------------------------------ scenes
    [UnityTest]
    public IEnumerator MainMenu_Loads_WithButtonsAndFourLevelCards()
    {
        yield return LoadScene("MainMenu");
        MainMenu menu = Object.FindFirstObjectByType<MainMenu>();
        Assert.IsNotNull(menu);
        Assert.IsTrue(menu.mainPanel.activeSelf);
        Assert.AreEqual(4, menu.levelCards.Length);
        Assert.IsTrue(menu.levelCards[0].button.interactable, "level 1 is unlocked");
        Assert.IsFalse(menu.levelCards[1].button.interactable, "level 2 starts locked");

        menu.OpenLevelSelect();
        yield return null;
        Assert.IsTrue(menu.levelSelectPanel.activeSelf);
        Assert.IsFalse(menu.mainPanel.activeSelf);
    }

    [UnityTest]
    public IEnumerator Gameplay_Loads_WithPlayerBallHudAndManagers()
    {
        yield return LoadScene("Gameplay");
        GameManager gm = GameManager.Instance;
        Assert.IsNotNull(gm);
        Assert.IsNotNull(gm.player);
        Assert.IsNotNull(gm.ball);
        Assert.IsNotNull(gm.hud);
        Assert.AreEqual(3, gm.Lives);
        Assert.AreEqual(0, gm.Score.Score);
        Assert.AreEqual("Awakening", gm.Level.levelName);
    }

    // ------------------------------------------------------------------ input and movement
    [UnityTest]
    public IEnumerator PressingD_MovesThePlayerRight()
    {
        yield return LoadScene("Gameplay");
        PlayerController player = GameManager.Instance.player;
        float startX = player.transform.position.x;

        Press(keyboard.dKey);
        yield return new WaitForSeconds(0.6f);
        Release(keyboard.dKey);

        Assert.Greater(player.transform.position.x, startX + 2f, "player should have moved right");
    }

    [UnityTest]
    public IEnumerator PressingSpace_Dashes()
    {
        yield return LoadScene("Gameplay");
        PlayerController player = GameManager.Instance.player;
        Press(keyboard.wKey);
        yield return new WaitForSeconds(0.2f);
        Press(keyboard.spaceKey);
        yield return null;
        yield return new WaitForFixedUpdate();
        Assert.AreEqual(1, player.DashCount);
        Assert.Greater(player.GetComponent<Rigidbody>().linearVelocity.magnitude, player.moveSpeed + 1f, "dash is faster than running");
        Release(keyboard.spaceKey);
        Release(keyboard.wKey);
    }

    [UnityTest]
    public IEnumerator MovingInCircles_SwingsTheBallFastEnoughToHurt()
    {
        yield return LoadScene("Gameplay");
        PlayerController player = GameManager.Instance.player;
        FlailBall ball = GameManager.Instance.ball;
        player.useBotInput = true;

        float best = 0f;
        float t = 0f;
        while (t < 3f)
        {
            t += Time.deltaTime;
            player.botMove = new Vector2(Mathf.Cos(t * 3f), Mathf.Sin(t * 3f));
            best = Mathf.Max(best, ball.Speed);
            yield return null;
        }
        Assert.Greater(best, ball.minDamageSpeed * 2f, "circling should whip the ball well above damage speed");

        // The chain (joint) keeps the ball close to the player
        float distance = Vector3.Distance(ball.transform.position, player.transform.position);
        Assert.Less(distance, 3.2f + 0.5f);
    }

    // ------------------------------------------------------------------ collisions
    [UnityTest]
    public IEnumerator FastBall_HittingAnEnemy_KillsItAndScores()
    {
        yield return LoadScene("Gameplay");
        GameManager gm = GameManager.Instance;
        FlailBall ball = gm.ball;

        Enemy enemy = gm.spawner.SpawnEnemy(EnemyType.Chaser, ball.transform.position + new Vector3(2.5f, 0f, 0f));
        enemy.moveSpeed = 0f;
        yield return new WaitForFixedUpdate();
        ball.GetComponent<Rigidbody>().linearVelocity = new Vector3(25f, 0f, 0f);

        float t = 0f;
        while (enemy != null && t < 1.5f) { t += Time.deltaTime; yield return null; }

        Assert.IsTrue(enemy == null, "the enemy should be destroyed");
        Assert.Greater(gm.Score.Score, 0);
        Assert.AreEqual(1, gm.Score.Kills);
    }

    [UnityTest]
    public IEnumerator BruteArmour_BlocksSlowHits_ButNotFastOnes()
    {
        yield return LoadScene("Gameplay");
        GameManager gm = GameManager.Instance;
        Enemy brute = gm.spawner.SpawnEnemy(EnemyType.Brute, new Vector3(10f, 0.6f, 6f));
        brute.moveSpeed = 0f;
        yield return null;
        int before = brute.Health.Current;

        brute.TakeHit(gm.ball.DamageFor(6f), Vector3.right, 6f);       // slower than armourBreakSpeed
        Assert.AreEqual(before, brute.Health.Current, "slow hits bounce off the armour");

        brute.TakeHit(gm.ball.DamageFor(16f), Vector3.right, 16f);     // a proper swing
        Assert.Less(brute.Health.Current, before, "fast hits break through");
    }

    [UnityTest]
    public IEnumerator EnemyTouchingThePlayer_ReducesHealth()
    {
        yield return LoadScene("Gameplay");
        GameManager gm = GameManager.Instance;
        PlayerController player = gm.player;
        gm.ball.gameObject.SetActive(false);   // keep the ball out of the way

        gm.spawner.SpawnEnemy(EnemyType.Chaser, player.transform.position + new Vector3(1.5f, 0f, 0f));
        float t = 0f;
        while (player.Health.Current == player.Health.Max && t < 3f) { t += Time.deltaTime; yield return null; }

        Assert.Less(player.Health.Current, player.Health.Max, "contact with an enemy should hurt");
    }

    [UnityTest]
    public IEnumerator CollectingAShard_AddsScore()
    {
        yield return LoadScene("Gameplay");
        GameManager gm = GameManager.Instance;
        Pickup shardPrefab = gm.spawner.chaserPrefab.shardPrefab;
        Object.Instantiate(shardPrefab, gm.player.transform.position, Quaternion.identity);
        float t = 0f;
        while (gm.Score.Score == 0 && t < 2f) { t += Time.deltaTime; yield return null; }
        Assert.AreEqual(shardPrefab.scoreValue, gm.Score.Score);
    }

    // ------------------------------------------------------------------ game states
    [UnityTest]
    public IEnumerator Pause_StopsTime_AndResumeStartsItAgain()
    {
        yield return LoadScene("Gameplay");
        PauseMenu pause = Object.FindFirstObjectByType<PauseMenu>();
        pause.TogglePause();
        yield return null;
        Assert.IsTrue(PauseMenu.IsPaused);
        Assert.AreEqual(0f, Time.timeScale);
        Assert.IsTrue(pause.pausePanel.activeSelf);

        pause.Resume();
        yield return null;
        Assert.IsFalse(PauseMenu.IsPaused);
        Assert.AreEqual(1f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator LosingAllLives_ShowsGameOver_WithALoss()
    {
        yield return LoadScene("Gameplay");
        GameManager gm = GameManager.Instance;
        for (int life = 0; life < 3; life++)
        {
            gm.player.TakeDamage(1000, gm.player.transform.position + Vector3.right);
            yield return new WaitForSecondsRealtime(1.6f);
            if (life < 2)
            {
                Assert.AreEqual(2 - life, gm.Lives);
                yield return new WaitForSeconds(2.6f);   // wait out the respawn invincibility
            }
        }
        Assert.AreEqual(GameState.GameOver, gm.State);
        yield return WaitForScene("GameOver", 6f);
        Assert.IsFalse(GameSession.lastWon);
        Assert.AreEqual(0, GameSession.lastStars);
        Assert.IsNotNull(Object.FindFirstObjectByType<ResultsScreen>());
    }

    [UnityTest]
    public IEnumerator WinningALevel_ShowsResults_AndUnlocksTheNextLevel()
    {
        yield return LoadScene("Gameplay");
        GameManager.Instance.DebugWinLevel();
        yield return WaitForScene("GameOver", 6f);
        Assert.IsTrue(GameSession.lastWon);
        Assert.GreaterOrEqual(GameSession.lastStars, 1);
        Assert.AreEqual(2, SaveSystem.Data.unlockedLevels);
        ResultsScreen results = Object.FindFirstObjectByType<ResultsScreen>();
        Assert.IsTrue(results.nextButton.gameObject.activeSelf, "Next Level is offered after a win");
    }

    [UnityTest]
    public IEnumerator Restart_FromResults_StartsAFreshLevel()
    {
        GameSession.selectedLevel = 1;
        GameSession.lastWon = false;
        yield return LoadScene("GameOver");
        Object.FindFirstObjectByType<ResultsScreen>().Retry();
        yield return WaitForScene("Gameplay", 4f);

        GameManager gm = GameManager.Instance;
        Assert.AreEqual(0, gm.Score.Score);
        Assert.AreEqual(3, gm.Lives);
        Assert.AreEqual(1, gm.LevelIndex, "retry keeps the same level");
        Assert.AreEqual(gm.player.Health.Max, gm.player.Health.Current);
    }

    [UnityTest]
    public IEnumerator Tutorial_Starts_OnTheFirstPlayOfLevelOne()
    {
        GameSession.tutorialShownThisSession = false;
        yield return LoadScene("Gameplay");
        yield return new WaitForSeconds(2.3f);
        TutorialGuide tutorial = GameManager.Instance.tutorial;
        Assert.AreEqual(1, tutorial.Step, "the first tutorial step (move) is shown");
        Press(keyboard.dKey);
        yield return new WaitForSeconds(1.2f);
        Release(keyboard.dKey);
        Assert.GreaterOrEqual(tutorial.Step, 2, "moving completes the first step");
    }
}
