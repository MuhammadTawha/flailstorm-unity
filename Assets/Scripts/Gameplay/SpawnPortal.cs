using UnityEngine;

// A glowing ring that opens on the floor just before an enemy appears.
// It warns the player where the enemy will come from (fair difficulty).
public class SpawnPortal : MonoBehaviour
{
    public float openTime = 0.9f;
    public Transform ring;
    public Renderer ringRenderer;
    public ParticleSystem particles;

    WaveSpawner spawner;
    EnemyType enemyType;
    float timer;
    bool opened;

    public void Open(WaveSpawner owner, EnemyType type, Color color)
    {
        spawner = owner;
        enemyType = type;
        opened = true;

        if (ringRenderer != null)
        {
            ringRenderer.material.EnableKeyword("_EMISSION");
            ringRenderer.material.SetColor("_EmissionColor", color * 3f);
        }
        if (particles != null)
        {
            ParticleSystem.MainModule main = particles.main;
            main.startColor = color;
        }
    }

    void Update()
    {
        if (!opened) return;
        timer += Time.deltaTime;
        float t = Mathf.Clamp01(timer / openTime);

        if (ring != null)
        {
            ring.localScale = Vector3.one * Mathf.SmoothStep(0.1f, 1.6f, t);
            ring.Rotate(0f, 300f * Time.deltaTime, 0f);
        }

        if (timer >= openTime)
        {
            opened = false;
            if (spawner != null) spawner.PortalFinished(enemyType, transform.position);
            Destroy(gameObject, 0.05f);
        }
    }
}
