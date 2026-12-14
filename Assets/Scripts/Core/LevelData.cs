using UnityEngine;

// A LevelData asset describes one level: its name, which enemies it uses, how
// many waves it has and which hazards are switched on. There is one asset per
// level in Assets/Levels, so a level can be tuned without changing any code.
[CreateAssetMenu(fileName = "Level", menuName = "Flailstorm/Level Data")]
public class LevelData : ScriptableObject
{
    [Header("Info")]
    public string levelName = "Awakening";
    public string difficultyLabel = "EASY";
    [TextArea] public string description = "";
    public Color accentColor = new Color(0.13f, 0.9f, 1f);

    [Header("Waves")]
    public int waveCount = 3;
    public int startBudget = 5;          // threat budget of the first wave
    public int budgetPerWave = 3;        // extra budget each wave
    public EnemyType[] enemyTypes = { EnemyType.Chaser };
    public float spawnInterval = 1.2f;   // seconds between enemy spawns
    public int maxAliveEnemies = 6;
    public float enemySpeedMultiplier = 1f;
    public float enemyHealthMultiplier = 1f;

    [Header("Arena")]
    public int electricZones = 0;        // how many electric floor traps are active
    public bool laserFence = false;      // closing laser walls (Level 3)
    public bool bossFight = false;       // boss appears after the waves

    [Header("Scoring")]
    public float parTime = 120f;         // finish faster than this for the 3rd star

    [Header("Onboarding")]
    public bool showTutorial = false;
}
