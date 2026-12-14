using UnityEngine;

public enum PickupType { Shard, Heart, MegaBall, Shield, Magnet }

// Something the player collects by touching it (a trigger collider).
//   Shard    - points (enemies drop these; they fly to the player when close)
//   Heart    - restores health
//   MegaBall - the ball becomes huge and hits harder for a while
//   Shield   - blocks the next hit
//   Magnet   - pulls every shard on the map to the player
public class Pickup : MonoBehaviour
{
    public PickupType type = PickupType.Shard;
    public int scoreValue = 25;
    public float lifeTime = 12f;          // 0 = never disappears
    public float attractRadius = 2.8f;
    public float attractSpeed = 16f;
    public float powerUpSeconds = 10f;
    public int healAmount = 35;
    public Color color = new Color(0.3f, 1f, 0.9f);
    public GameObject visual;
    public GameObject collectEffect;

    // Collecting shards quickly raises their pitch (a satisfying "streak" sound)
    static float lastShardTime;
    static int shardStreak;

    float age;
    Vector3 velocity;
    bool collected;

    // Gives a dropped shard a little burst of movement
    public void Launch(Vector3 startVelocity)
    {
        velocity = startVelocity;
    }

    void Update()
    {
        age += Time.deltaTime;

        // Slide to a stop after being dropped
        transform.position += velocity * Time.deltaTime;
        velocity = Vector3.Lerp(velocity, Vector3.zero, 6f * Time.deltaTime);

        // Blink before disappearing
        if (lifeTime > 0f)
        {
            float left = lifeTime - age;
            if (visual != null) visual.SetActive(left > 3f || Mathf.Repeat(age * 8f, 1f) > 0.4f);
            if (left <= 0f) Destroy(gameObject);
        }

        // Shards fly toward the player when close (or anywhere with the magnet)
        PlayerController player = GameManager.Instance != null ? GameManager.Instance.player : null;
        if (type == PickupType.Shard && player != null && !player.Dead)
        {
            float radius = player.MagnetTimer > 0f ? 40f : attractRadius;
            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.magnitude < radius && age > 0.3f)
            {
                transform.position += toPlayer.normalized * attractSpeed * Time.deltaTime;
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (collected) return;
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null || player.Dead) return;
        Collect(player);
    }

    void Collect(PlayerController player)
    {
        collected = true;
        GameManager gm = GameManager.Instance;

        switch (type)
        {
            case PickupType.Shard:
                shardStreak = Time.time - lastShardTime < 0.8f ? shardStreak + 1 : 0;
                lastShardTime = Time.time;
                AudioManager.Play(Sfx.Shard, 0.6f, 1f + Mathf.Min(shardStreak, 12) * 0.06f, 0f);
                if (gm != null) gm.AddShard(scoreValue, transform.position);
                break;

            case PickupType.Heart:
                player.Heal(healAmount);
                AudioManager.Play(Sfx.Heal);
                FloatingText.Spawn(transform.position, "+" + healAmount + " HP", color, 1f);
                break;

            case PickupType.MegaBall:
                if (FlailBall.Instance != null) FlailBall.Instance.ActivateMegaBall(powerUpSeconds);
                AudioManager.Play(Sfx.PowerUp);
                if (gm != null) gm.hud.ShowPowerUp("MEGA BALL", color, powerUpSeconds);
                FloatingText.Spawn(transform.position, "MEGA BALL!", color, 1.2f);
                break;

            case PickupType.Shield:
                player.AddShield(powerUpSeconds);
                AudioManager.Play(Sfx.PowerUp);
                if (gm != null) gm.hud.ShowPowerUp("SHIELD", color, powerUpSeconds);
                FloatingText.Spawn(transform.position, "SHIELD!", color, 1.2f);
                break;

            case PickupType.Magnet:
                player.AddMagnet(powerUpSeconds);
                AudioManager.Play(Sfx.PowerUp);
                if (gm != null) gm.hud.ShowPowerUp("MAGNET", color, powerUpSeconds);
                FloatingText.Spawn(transform.position, "MAGNET!", color, 1.2f);
                break;
        }

        if (collectEffect != null)
        {
            GameObject fx = Instantiate(collectEffect, transform.position, Quaternion.identity);
            foreach (ParticleSystem ps in fx.GetComponentsInChildren<ParticleSystem>())
            {
                ParticleSystem.MainModule main = ps.main;
                main.startColor = color;
            }
        }
        Destroy(gameObject);
    }
}
