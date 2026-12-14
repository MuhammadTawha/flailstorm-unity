// Works out how many stars (0-3) the player earned on a level.
//   1 star  - the level was cleared
//   2 stars - ... and no lives were lost
//   3 stars - ... and it was finished faster than the par time
public static class StarRating
{
    public static int Calculate(bool won, int livesLost, float timeTaken, float parTime)
    {
        if (!won) return 0;

        int stars = 1;
        if (livesLost == 0) stars++;
        if (timeTaken <= parTime) stars++;
        return stars;
    }

    // Formats seconds as m:ss (used for the par time label)
    public static string FormatTime(float seconds)
    {
        if (seconds < 0f) seconds = 0f;
        int total = (int)seconds;
        return (total / 60) + ":" + (total % 60).ToString("00");
    }
}
