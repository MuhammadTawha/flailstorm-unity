using System.Collections;
using UnityEngine;

// Runs the waves of a level.
// For each wave it asks the WaveDirector which enemies to send, opens a spawn
// portal for each one (so the player sees where it will appear), waits until
// the wave is cleared, then moves on. After the last wave it brings in the boss
// (if the level has one) and finally tells the GameManager the level is done.
public class WaveSpawner : MonoBehaviour
{
    [Header("Enemy prefabs")]
    public Enemy chaserPrefab;
    public Enemy shooterPrefab;
    public Enemy splitterPrefab;
    public Enemy bomberPrefab;
    public Enemy brutePrefab;
    public Enemy miniPrefab;
    public BossController bossPrefab;

    [Header("Spawning")]
    public SpawnPortal portalPrefab;
    public Vector2 arenaHalfSize = new Vector2(15f, 9f);
    public float minDistanceFromPlayer = 7f;

    [Header("Power-ups dropped between waves")]
    public Pickup[] powerUpPrefabs;
    public Pickup heartPrefab;

    [Header("Developer")]
    public bool skipToBoss = false;    // used by the screenshot tool

    public WaveDirector director = new WaveDirector();
    public int CurrentWave { get; private set; }
    public int TotalWaves { get; private set; }
    public bool Finished { get; private set; }
    public int PendingSpawns { get; private set; }   // portals still opening

    LevelData level;
    System.Random random = new System.Random();

    public int EnemiesRemaining { get { return Enemy.All.Count + PendingSpawns; } }

    public void Begin(LevelData data)
    {
        level = data;
        TotalWaves = data.waveCount;
        StartCoroutine(RunLevel());
    }

    IEnumerator RunLevel()
    {
        GameManager gm = GameManager.Instance;
        int firstWave = skipToBoss && level.bossFight ? level.waveCount : 0;

        for (int wave = firstWave; wave < level.waveCount; wave++)
        {
            CurrentWave = wave + 1;
            if (gm != null) gm.OnWaveStarted(CurrentWave, TotalWaves);
            yield return new WaitForSeconds(1.6f);

            // Ask the director what to spawn this wave
            int budget = director.BudgetForWave(wave, level.startBudget, level.budgetPerWave);
            var plan = director.PlanWave(budget, level.enemyTypes, random);

            // Spawns get quicker in later waves
            float progress = level.waveCount > 1 ? wave / (float)(level.waveCount - 1) : 0f;
            float interval = level.spawnInterval * Mathf.Lerp(1f, 0.65f, progress);

            foreach (EnemyType type in plan)
            {
                // Never more than maxAliveEnemies at once
                while (EnemiesRemaining >= level.maxAliveEnemies) yield return null;
                SpawnWithPortal(type, RandomSpawnPoint());
                yield return new WaitForSeconds(interval);
            }

            // Wait for the wave to be cleared
            while (EnemiesRemaining > 0) yield return null;

            if (gm != null) gm.OnWaveCleared(CurrentWave);
            yield return new WaitForSeconds(1.2f);

            // Reward between waves (not after the very last wave)
            bool moreToCome = wave < level.waveCount - 1 || level.bossFight;
            if (moreToCome) SpawnRewardPickup();
            yield return new WaitForSeconds(1.2f);
        }

        if (level.bossFight && bossPrefab != null)
        {
            if (gm != null) gm.OnBossIncoming();
            yield return new WaitForSeconds(2.5f);
            BossController boss = Instantiate(bossPrefab, BossSpawnPoint(), Quaternion.identity);
            if (gm != null) gm.OnBossSpawned(boss);
            while (boss != null && !boss.IsDead) yield return null;
            yield break;   // GameManager.OnBossDefeated finishes the level
        }

        Finished = true;
        if (gm != null) gm.OnAllWavesCleared();
    }

    // ------------------------------------------------------------------ spawning
    public void SpawnWithPortal(EnemyType type, Vector3 position)
    {
        if (portalPrefab == null)
        {
            SpawnEnemy(type, position);
            return;
        }
        PendingSpawns++;
        Enemy prefab = PrefabFor(type);
        SpawnPortal portal = Instantiate(portalPrefab, position, Quaternion.identity);
        portal.Open(this, type, prefab != null ? prefab.glowColor : Color.white);
    }

    // Called by a portal when it has finished opening
    public void PortalFinished(EnemyType type, Vector3 position)
    {
        PendingSpawns = Mathf.Max(0, PendingSpawns - 1);
        SpawnEnemy(type, position);
    }

    public Enemy SpawnEnemy(EnemyType type, Vector3 position)
    {
        Enemy prefab = PrefabFor(type);
        if (prefab == null) return null;
        position.y = 0.6f;
        Enemy enemy = Instantiate(prefab, position, Quaternion.identity);
        if (level != null) enemy.ApplyLevelMultipliers(level.enemySpeedMultiplier, level.enemyHealthMultiplier);
        return enemy;
    }

    // Used by the boss to call in help from the edges of the arena
    public void SpawnNearArenaEdge(EnemyType type, int count)
    {
        for (int i = 0; i < count; i++) SpawnWithPortal(type, RandomSpawnPoint());
    }

    Enemy PrefabFor(EnemyType type)
    {
        switch (type)
        {
            case EnemyType.Shooter: return shooterPrefab;
            case EnemyType.Splitter: return splitterPrefab;
            case EnemyType.Bomber: return bomberPrefab;
            case EnemyType.Brute: return brutePrefab;
            case EnemyType.Mini: return miniPrefab;
            default: return chaserPrefab;
        }
    }

    // A random point inside the arena that is not too close to the player
    public Vector3 RandomSpawnPoint()
    {
        Vector2 half = CurrentSafeHalfSize() - Vector2.one * 1.5f;
        Vector3 playerPos = GameManager.Instance != null && GameManager.Instance.player != null
            ? GameManager.Instance.player.transform.position : Vector3.zero;

        Vector3 best = Vector3.zero;
        float bestDistance = -1f;
        for (int i = 0; i < 20; i++)
        {
            Vector3 p = new Vector3(Random.Range(-half.x, half.x), 0.6f, Random.Range(-half.y, half.y));
            float d = Vector3.Distance(p, playerPos);
            if (d >= minDistanceFromPlayer) return p;
            if (d > bestDistance) { bestDistance = d; best = p; }
        }
        return best;   // the furthest point we found
    }

    Vector3 BossSpawnPoint()
    {
        Vector3 playerPos = GameManager.Instance != null && GameManager.Instance.player != null
            ? GameManager.Instance.player.transform.position : Vector3.zero;
        // Opposite side of the arena from the player
        return new Vector3(0f, 1.2f, playerPos.z > 0f ? -4f : 4f);
    }

    Vector2 CurrentSafeHalfSize()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.laserFence != null && gm.laserFence.gameObject.activeInHierarchy)
            return Vector2.Min(arenaHalfSize, gm.laserFence.SafeHalfSize);
        return arenaHalfSize;
    }

    void SpawnRewardPickup()
    {
        Vector3 position = new Vector3(Random.Range(-6f, 6f), 0.6f, Random.Range(-4f, 4f));

        // A heart when the player is hurt, otherwise a random power-up
        PlayerController player = GameManager.Instance != null ? GameManager.Instance.player : null;
        if (heartPrefab != null && player != null && player.Health.Percent < 0.6f)
        {
            Instantiate(heartPrefab, position, Quaternion.identity);
        }
        else if (powerUpPrefabs != null && powerUpPrefabs.Length > 0)
        {
            Instantiate(powerUpPrefabs[Random.Range(0, powerUpPrefabs.Length)], position, Quaternion.identity);
        }
    }
}
