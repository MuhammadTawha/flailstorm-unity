using System.IO;
using UnityEngine;

// All the data we keep between play sessions.
[System.Serializable]
public class SaveData
{
    public int highScore = 0;
    public int unlockedLevels = 1;                 // how many levels can be played
    public int[] levelStars = new int[GameSession.LevelCount];
    public int[] levelBestScores = new int[GameSession.LevelCount];

    // Settings
    public float musicVolume = 0.7f;
    public float sfxVolume = 0.8f;
    public bool fullscreen = true;
    public bool screenShake = true;
}

// Saves and loads SaveData as a JSON file.
// Path.Combine + Application.persistentDataPath give the correct folder on
// both Windows and macOS, so no paths are hard coded.
public static class SaveSystem
{
    public static string fileName = "flailstorm_save.json";

    static SaveData data;

    public static string FilePath
    {
        get { return Path.Combine(Application.persistentDataPath, fileName); }
    }

    // Loads the save file the first time it is needed
    public static SaveData Data
    {
        get
        {
            if (data == null) Load();
            return data;
        }
    }

    public static void Load()
    {
        data = null;
        try
        {
            if (File.Exists(FilePath))
            {
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Could not read save file, starting fresh: " + e.Message);
        }

        if (data == null) data = new SaveData();

        // Make sure the arrays have the right size (e.g. an old or broken file)
        if (data.levelStars == null || data.levelStars.Length != GameSession.LevelCount)
            data.levelStars = new int[GameSession.LevelCount];
        if (data.levelBestScores == null || data.levelBestScores.Length != GameSession.LevelCount)
            data.levelBestScores = new int[GameSession.LevelCount];
        data.unlockedLevels = Mathf.Clamp(data.unlockedLevels, 1, GameSession.LevelCount);
    }

    public static void Save()
    {
        try
        {
            File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true));
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Could not write save file: " + e.Message);
        }
    }

    // Stores the result of a finished level.
    // Returns true when the score is a new overall high score.
    public static bool RecordLevelResult(int levelIndex, int score, int stars, bool won)
    {
        SaveData d = Data;
        bool newHighScore = score > d.highScore;
        if (newHighScore) d.highScore = score;

        if (levelIndex >= 0 && levelIndex < GameSession.LevelCount)
        {
            if (score > d.levelBestScores[levelIndex]) d.levelBestScores[levelIndex] = score;
            if (won && stars > d.levelStars[levelIndex]) d.levelStars[levelIndex] = stars;

            // Beating a level unlocks the next one
            if (won) d.unlockedLevels = Mathf.Clamp(Mathf.Max(d.unlockedLevels, levelIndex + 2), 1, GameSession.LevelCount);
        }

        Save();
        return newHighScore;
    }

    // Removes the save file (used by tests and the "reset progress" option)
    public static void DeleteSave()
    {
        if (File.Exists(FilePath)) File.Delete(FilePath);
        data = new SaveData();
    }
}
