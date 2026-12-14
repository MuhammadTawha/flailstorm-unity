// GameSession remembers information while the game is running, so it can be
// passed from one scene to the next (for example which level was picked on the
// main menu, and the result that the GameOver scene should show).
// It is a static class, so its values stay alive when scenes change.
public static class GameSession
{
    public const int LevelCount = 4;

    // Which level to play (0 = Level 1 ... 3 = Level 4)
    public static int selectedLevel = 0;

    // Result of the last level that was played
    public static bool lastWon;
    public static int lastScore;
    public static int lastKills;
    public static int lastBestCombo;
    public static int lastLivesLeft;
    public static int lastStars;
    public static float lastTime;
    public static bool lastNewHighScore;

    // The tutorial is shown once per play session, so retrying Level 1 is quick
    public static bool tutorialShownThisSession;

    public static void ClearResult()
    {
        lastWon = false;
        lastScore = 0;
        lastKills = 0;
        lastBestCombo = 0;
        lastLivesLeft = 0;
        lastStars = 0;
        lastTime = 0f;
        lastNewHighScore = false;
    }
}
