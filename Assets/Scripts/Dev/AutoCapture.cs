using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// Developer tool for documentation. When the game is started with
//     -autocapture <folder>
// on the command line, it plays through the menus and levels by itself, saves
// screenshots (and optionally video frames with -captureframes) into the
// folder, then quits. Normal players never see it.
public class AutoCapture : MonoBehaviour
{
    string folder;
    bool captureFrames;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CheckCommandLine()
    {
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-autocapture")
            {
                GameObject go = new GameObject("AutoCapture");
                DontDestroyOnLoad(go);
                AutoCapture capture = go.AddComponent<AutoCapture>();
                capture.folder = args[i + 1];
                capture.captureFrames = System.Array.IndexOf(args, "-captureframes") >= 0;
                return;
            }
        }
    }

    void Start()
    {
        Directory.CreateDirectory(folder);
        // Use a separate save file so real progress is never touched
        SaveSystem.fileName = "autocapture_save.json";
        SaveSystem.DeleteSave();
        SaveSystem.Data.unlockedLevels = 3;
        SaveSystem.Data.levelStars[0] = 3;
        SaveSystem.Data.levelStars[1] = 2;
        SaveSystem.Data.levelBestScores[0] = 18450;
        SaveSystem.Data.levelBestScores[1] = 27310;
        SaveSystem.Data.highScore = 27310;
        StartCoroutine(Tour());
    }

    IEnumerator Tour()
    {
        // Main menu
        SceneManager.LoadScene("MainMenu");
        yield return new WaitForSecondsRealtime(3f);
        yield return Shot("01_main_menu");

        MainMenu menu = FindFirstObjectByType<MainMenu>();
        menu.OpenLevelSelect();
        yield return new WaitForSecondsRealtime(1.5f);
        yield return Shot("02_level_select");

        menu.OpenHowToPlay();
        yield return new WaitForSecondsRealtime(1.5f);
        yield return Shot("03_how_to_play");

        // Level 1 tutorial prompt
        GameSession.tutorialShownThisSession = false;
        yield return PlayLevel(0, false);
        yield return new WaitForSecondsRealtime(3f);
        yield return Shot("04_tutorial");

        // Level 2 action with the bot playing
        GameSession.tutorialShownThisSession = true;
        yield return PlayLevel(1, true);
        yield return new WaitForSecondsRealtime(9f);
        yield return Shot("05_level2_action");
        if (captureFrames) yield return RecordFrames("video_level2", 360);
        yield return new WaitForSecondsRealtime(5f);
        yield return Shot("06_level2_combo");

        // Level 3 with hazards
        yield return PlayLevel(2, true);
        yield return new WaitForSecondsRealtime(12f);
        yield return Shot("07_level3_hazards");

        // Pause menu
        FindFirstObjectByType<PauseMenu>().TogglePause();
        yield return new WaitForSecondsRealtime(1f);
        yield return Shot("08_pause_menu");
        FindFirstObjectByType<PauseMenu>().Resume();

        // Boss fight
        WaveSpawnerSkip = true;
        yield return PlayLevel(3, true);
        yield return new WaitForSecondsRealtime(10f);
        yield return Shot("09_boss_fight");
        if (captureFrames) yield return RecordFrames("video_boss", 300);
        WaveSpawnerSkip = false;

        // Results screens
        GameSession.selectedLevel = 1;
        GameSession.lastWon = true;
        GameSession.lastScore = 27310;
        GameSession.lastKills = 64;
        GameSession.lastBestCombo = 23;
        GameSession.lastLivesLeft = 3;
        GameSession.lastStars = 3;
        GameSession.lastTime = 151f;
        GameSession.lastNewHighScore = true;
        SceneManager.LoadScene("GameOver");
        yield return new WaitForSecondsRealtime(4f);
        yield return Shot("10_level_clear");

        GameSession.lastWon = false;
        GameSession.lastStars = 0;
        GameSession.lastNewHighScore = false;
        GameSession.lastLivesLeft = 0;
        SceneManager.LoadScene("GameOver");
        yield return new WaitForSecondsRealtime(4f);
        yield return Shot("11_game_over");

        SaveSystem.DeleteSave();
        Debug.Log("AutoCapture finished");
        Application.Quit();
    }

    static bool WaveSpawnerSkip;

    IEnumerator PlayLevel(int index, bool bot)
    {
        GameSession.selectedLevel = index;
        SceneManager.LoadScene("Gameplay");
        yield return null;
        yield return null;
        GameManager gm = FindFirstObjectByType<GameManager>();
        if (gm != null)
        {
            gm.spawner.skipToBoss = WaveSpawnerSkip;
            if (bot) gm.player.gameObject.AddComponent<AutoPilot>();
            // The bot is not as good as a person, so it cannot be hurt during the tour
            gm.player.godMode = true;
        }
    }

    // Saves a fixed number of frames at 30 fps game time (turned into a video later)
    IEnumerator RecordFrames(string name, int frames)
    {
        string dir = Path.Combine(folder, name);
        Directory.CreateDirectory(dir);
        Time.captureFramerate = 30;
        for (int i = 0; i < frames; i++)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "frame_" + i.ToString("0000") + ".png"));
            yield return null;
        }
        Time.captureFramerate = 0;
    }

    // Takes the screenshot, then waits a couple of frames so the file is written
    // before the next step changes what is on screen
    IEnumerator Shot(string name)
    {
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
        Debug.Log("AutoCapture: " + name);
        yield return null;
        yield return null;
        yield return null;
    }
}
