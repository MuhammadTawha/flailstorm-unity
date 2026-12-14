using System.Collections.Generic;
using UnityEngine;

// One script for every normal enemy. The "type" field picks the behaviour:
//   Chaser / Mini - run straight at the player
//   Shooter       - keeps its distance, circles, and fires slow energy orbs
//   Splitter      - splits into two Minis when destroyed
//   Bomber        - rushes in, lights a fuse and explodes (hurts enemies too!)
//   Brute         - big and armoured, only fast hits hurt it; charges the player
//
// Movement uses "steering": the enemy adds up several wishes (go to the player,
// keep away from other enemies, dodge the ball) and blends its velocity toward
// the result. Hits knock it back with real physics for a short "stun".
[RequireComponent(typeof(Rigidbody))]
public class Enemy : MonoBehaviour
{
    // Every living enemy, so others can find them without searching the scene
    public static readonly List<Enemy> All = new List<Enemy>();

    [Header("Type & stats")]
    public EnemyType type = EnemyType.Chaser;
    public int maxHealth = 20;
    public float moveSpeed = 4f;
    public float acceleration = 20f;
    public int contactDamage = 12;
    public int scoreValue = 100;
    public int shardDrops = 2;
    public Color glowColor = new Color(1f, 0.2f, 0.4f);
    [Range(0f, 1f)] public float knockbackTaken = 1f;  // lower = heavier

    [Header("Steering")]
    public float separationRadius = 1.6f;
    [Range(0f, 1f)] public float dodgeSkill = 0f;      // how hard it tries to avoid the ball

    [Header("Brute")]
    public float armourBreakSpeed = 0f;   // ball must be faster than this to hurt it
    public float chargeSpeed = 14f;
    public float chargeCooldown = 4f;

    [Header("Shooter")]
    public EnemyBullet bulletPrefab;
    public float shootInterval = 2.6f;
    public float preferredDistance = 9f;

    [Header("Bomber")]
    public float fuseTime = 0.9f;
    public float triggerDistance = 2.4f;
    public float explosionRadius = 3.4f;
    public int explosionDamage = 30;
    public GameObject explosionEffect;

    [Header("Splitter")]
    public int splitCount = 2;

    [Header("References")]
    public Transform body;
    public Renderer[] bodyRenderers;
    public Animator animator;
    public GameObject deathEffect;
    public Pickup shardPrefab;

    public HealthSystem Health { get; private set; }
    public bool IsDead { get { return dead; } }

    Rigidbody rb;
    Transform target;
    Material[] materials;
    float flashTimer;
    float stunTimer;
    float shootTimer;
    float fuseTimer = -1f;
    float beepTimer;
    float chargeTimer;
    float windupTimer;
    float chargingTimer;
    Vector3 chargeDirection;
    float strafeSign = 1f;
    float hazardCooldown;
    bool dead;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        Health = new HealthSystem(maxHealth);

        materials = new Material[bodyRenderers.Length];
        for (int i = 0; i < bodyRenderers.Length; i++)
        {
            materials[i] = bodyRenderers[i].material;
            materials[i].EnableKeyword("_EMISSION");   // make sure the glow can be changed
        }
        SetGlow(glowColor * 1.2f);
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Start()
    {
        if (GameManager.Instance != null && GameManager.Instance.player != null)
            target = GameManager.Instance.player.transform;
        else
        {
            PlayerController p = FindFirstObjectByType<PlayerController>();
            if (p != null) target = p.transform;
        }

        shootTimer = shootInterval * Random.Range(0.6f, 1.1f);
        chargeTimer = chargeCooldown * Random.Range(0.5f, 1f);
        strafeSign = Random.value < 0.5f ? -1f : 1f;
    }

    // Called by the spawner so later levels have faster / tougher enemies
    public void ApplyLevelMultipliers(float speedMultiplier, float healthMultiplier)
    {
        moveSpeed *= speedMultiplier;
        chargeSpeed *= speedMultiplier;
        Health = new HealthSystem(Mathf.RoundToInt(maxHealth * healthMultiplier));
    }

    // ------------------------------------------------------------------ movement
    void FixedUpdate()
    {
        if (dead || target == null) return;

        // While stunned, physics (the knockback) moves the enemy, not the AI
        if (stunTimer > 0f)
        {
            stunTimer -= Time.fixedDeltaTime;
            return;
        }

        Vector3 toPlayer = target.position - transform.position;
        toPlayer.y = 0f;
        float distance = toPlayer.magnitude;
        Vector3 desired = DesiredVelocity(toPlayer, distance);

        // Steering extras: spread out from other enemies and dodge the ball
        desired += Separation() * moveSpeed;
        desired += DodgeBall() * moveSpeed * 1.5f * dodgeSkill;
        desired.y = 0f;

        float limit = chargingTimer > 0f ? chargeSpeed : moveSpeed * 1.3f;
        desired = Vector3.ClampMagnitude(desired, limit);
        rb.linearVelocity = Vector3.MoveTowards(rb.linearVelocity, desired, acceleration * Time.fixedDeltaTime);

        // Turn the body to face where it is going
        if (body != null && rb.linearVelocity.sqrMagnitude > 0.5f)
        {
            Quaternion look = Quaternion.LookRotation(rb.linearVelocity.normalized, Vector3.up);
            body.rotation = Quaternion.Slerp(body.rotation, look, 8f * Time.fixedDeltaTime);
        }
    }

    Vector3 DesiredVelocity(Vector3 toPlayer, float distance)
    {
        Vector3 direction = distance > 0.01f ? toPlayer / distance : Vector3.zero;

        switch (type)
        {
            case EnemyType.Shooter:
                {
                    // Move in or out to stay at the preferred distance, while circling
                    float inOut = Mathf.Clamp((distance - preferredDistance) * 0.5f, -1f, 1f);
                    Vector3 side = Vector3.Cross(Vector3.up, direction) * strafeSign * 0.7f;
                    return (direction * inOut + side) * moveSpeed;
                }
            case EnemyType.Bomber:
                if (fuseTimer >= 0f) return direction * moveSpeed * 0.25f; // slows down while the fuse burns
                return direction * moveSpeed;

            case EnemyType.Brute:
                if (windupTimer > 0f) return Vector3.zero;          // stops to wind up
                if (chargingTimer > 0f) return chargeDirection * chargeSpeed;
                return direction * moveSpeed;

            default:
                return direction * moveSpeed;
        }
    }

    // Push away from enemies that are too close, so they do not stack up
    Vector3 Separation()
    {
        Vector3 push = Vector3.zero;
        foreach (Enemy other in All)
        {
            if (other == this) continue;
            Vector3 away = transform.position - other.transform.position;
            away.y = 0f;
            float d = away.magnitude;
            if (d > 0.01f && d < separationRadius) push += away / d * (1f - d / separationRadius);
        }
        return Vector3.ClampMagnitude(push, 1f);
    }

    // If the ball is flying toward us, step to the side
    Vector3 DodgeBall()
    {
        FlailBall ball = FlailBall.Instance;
        if (ball == null || ball.Speed < 7f) return Vector3.zero;

        Vector3 fromBall = transform.position - ball.transform.position;
        fromBall.y = 0f;
        if (fromBall.magnitude > 4.5f) return Vector3.zero;
        if (Vector3.Dot(ball.Velocity, fromBall) <= 0f) return Vector3.zero; // moving away from us

        Vector3 side = Vector3.Cross(Vector3.up, ball.Velocity.normalized);
        if (Vector3.Dot(side, fromBall) < 0f) side = -side;
        return side;
    }

    // ------------------------------------------------------------------ actions
    void Update()
    {
        if (dead) return;

        // White hit flash fades back to the normal glow
        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f) SetGlow(glowColor * 1.2f);
        }

        hazardCooldown -= Time.deltaTime;
        if (target == null || stunTimer > 0f) return;

        float distance = Vector3.Distance(target.position, transform.position);

        if (type == EnemyType.Shooter) UpdateShooter();
        if (type == EnemyType.Bomber) UpdateBomber(distance);
        if (type == EnemyType.Brute) UpdateBrute(distance);
    }

    void UpdateShooter()
    {
        shootTimer -= Time.deltaTime;
        // Glow brighter just before shooting, so the player can react
        if (shootTimer < 0.45f && flashTimer <= 0f) SetGlow(Color.Lerp(glowColor, Color.white, 0.5f) * 3f);
        if (shootTimer <= 0f)
        {
            shootTimer = shootInterval;
            SetGlow(glowColor * 1.2f);
            if (bulletPrefab != null)
            {
                Vector3 direction = target.position - transform.position;
                direction.y = 0f;
                EnemyBullet bullet = Instantiate(bulletPrefab, transform.position + direction.normalized * 0.9f, Quaternion.identity);
                bullet.Launch(direction.normalized);
                AudioManager.Play(Sfx.EnemyShoot, 0.5f);
            }
        }
    }

    void UpdateBomber(float distance)
    {
        if (fuseTimer < 0f)
        {
            if (distance < triggerDistance) fuseTimer = fuseTime;   // light the fuse
            return;
        }

        fuseTimer -= Time.deltaTime;
        beepTimer -= Time.deltaTime;
        if (beepTimer <= 0f)
        {
            beepTimer = 0.15f;
            AudioManager.Play(Sfx.FuseBeep, 0.5f, 1f + (1f - fuseTimer / fuseTime) * 0.5f);
        }
        // Blink faster and faster
        bool on = Mathf.Repeat(Time.time * Mathf.Lerp(6f, 20f, 1f - fuseTimer / fuseTime), 1f) > 0.5f;
        SetGlow(on ? Color.white * 4f : glowColor * 1.2f);

        if (fuseTimer <= 0f) Die(false);   // blew itself up: no points
    }

    void UpdateBrute(float distance)
    {
        if (chargingTimer > 0f)
        {
            chargingTimer -= Time.deltaTime;
            return;
        }
        if (windupTimer > 0f)
        {
            windupTimer -= Time.deltaTime;
            SetGlow(Color.Lerp(glowColor, Color.white, 0.6f) * 3f);
            if (windupTimer <= 0f)
            {
                chargingTimer = 0.55f;
                SetGlow(glowColor * 1.2f);
                CameraRig.Shake(0.1f);
            }
            return;
        }

        chargeTimer -= Time.deltaTime;
        if (chargeTimer <= 0f && distance < 11f)
        {
            chargeTimer = chargeCooldown;
            windupTimer = 0.6f;
            chargeDirection = target.position - transform.position;
            chargeDirection.y = 0f;
            chargeDirection.Normalize();
        }
    }

    // ------------------------------------------------------------------ damage

    // Hit by the wrecking ball
    public void TakeHit(int damage, Vector3 hitDirection, float impactSpeed)
    {
        if (dead) return;
        hitDirection.y = 0f;

        // Armour: slow hits just bounce off (teaches the player to swing harder)
        if (armourBreakSpeed > 0f && impactSpeed < armourBreakSpeed)
        {
            AudioManager.Play(Sfx.Clang, 0.7f);
            FloatingText.Spawn(transform.position, "ARMOUR", new Color(0.75f, 0.75f, 0.85f), 0.7f);
            Knockback(hitDirection.normalized * 4f, 0.15f);
            return;
        }

        Health.TakeDamage(damage);
        Flash();
        if (animator != null) animator.SetTrigger("Hit");

        bool heavy = damage >= 35;
        FloatingText.Spawn(transform.position, damage.ToString(), heavy ? new Color(1f, 0.85f, 0.2f) : Color.white, heavy ? 1.3f : 0.9f);
        AudioManager.Play(heavy ? Sfx.BallHitHeavy : Sfx.BallHit, 0.9f);

        Knockback(hitDirection.normalized * Mathf.Min(impactSpeed * 0.9f, 22f), 0.25f + impactSpeed * 0.01f);

        if (Health.IsDead) Die(true);
    }

    // Damage from explosions and hazards (not from the ball)
    public void TakeDirectDamage(int damage)
    {
        if (dead) return;
        Health.TakeDamage(damage);
        Flash();
        FloatingText.Spawn(transform.position, damage.ToString(), new Color(1f, 0.6f, 0.2f), 0.8f);
        if (Health.IsDead) Die(true);
    }

    // Electric floors call this every frame; the cooldown stops instant death
    public void TakeHazardDamage(int damage)
    {
        if (hazardCooldown > 0f) return;
        hazardCooldown = 0.5f;
        TakeDirectDamage(damage);
    }

    public void Knockback(Vector3 velocity, float stunSeconds)
    {
        if (dead) return;
        rb.linearVelocity = velocity * knockbackTaken;
        stunTimer = Mathf.Max(stunTimer, stunSeconds * knockbackTaken);
        chargingTimer = 0f;
        windupTimer = 0f;
    }

    void Flash()
    {
        flashTimer = 0.08f;
        SetGlow(Color.white * 8f);
    }

    void SetGlow(Color emission)
    {
        foreach (Material m in materials) m.SetColor("_EmissionColor", emission);
    }

    // Touching the player hurts the player
    void OnCollisionStay(Collision collision)
    {
        if (dead || contactDamage <= 0) return;
        PlayerController player = collision.collider.GetComponentInParent<PlayerController>();
        if (player != null) player.TakeDamage(contactDamage, transform.position);
    }

    // ------------------------------------------------------------------ death
    void Die(bool killedByPlayer)
    {
        if (dead) return;
        dead = true;

        if (killedByPlayer && GameManager.Instance != null) GameManager.Instance.OnEnemyKilled(this);

        if (deathEffect != null)
        {
            GameObject fx = Instantiate(deathEffect, transform.position, Quaternion.identity);
            foreach (ParticleSystem ps in fx.GetComponentsInChildren<ParticleSystem>())
            {
                ParticleSystem.MainModule main = ps.main;
                main.startColor = glowColor;
            }
        }
        AudioManager.Play(Sfx.EnemyDie, 0.8f);
        CameraRig.Shake(0.12f);

        if (killedByPlayer) DropShards();

        if (type == EnemyType.Bomber) Explode();
        if (type == EnemyType.Splitter) Split();

        Destroy(gameObject);
    }

    void DropShards()
    {
        if (shardPrefab == null) return;
        for (int i = 0; i < shardDrops; i++)
        {
            Pickup shard = Instantiate(shardPrefab, transform.position, Quaternion.identity);
            Vector2 r = Random.insideUnitCircle.normalized * Random.Range(3f, 6f);
            shard.Launch(new Vector3(r.x, 0f, r.y));
        }
    }

    void Split()
    {
        if (GameManager.Instance == null || GameManager.Instance.spawner == null) return;
        for (int i = 0; i < splitCount; i++)
        {
            Vector3 offset = Quaternion.Euler(0f, 360f / splitCount * i, 0f) * Vector3.right * 0.8f;
            Enemy mini = GameManager.Instance.spawner.SpawnEnemy(EnemyType.Mini, transform.position + offset);
            if (mini != null) mini.Knockback(offset.normalized * 8f, 0.3f);
        }
    }

    // The bomber's explosion damages the player AND other enemies (chain reactions!)
    void Explode()
    {
        if (explosionEffect != null) Instantiate(explosionEffect, transform.position, Quaternion.identity);
        AudioManager.Play(Sfx.Explosion);
        CameraRig.Shake(0.6f);
        PostFXController.HitPulse(0.8f);

        foreach (Collider hit in Physics.OverlapSphere(transform.position, explosionRadius))
        {
            Vector3 away = hit.transform.position - transform.position;
            away.y = 0f;

            PlayerController player = hit.GetComponentInParent<PlayerController>();
            if (player != null) player.TakeDamage(explosionDamage, transform.position);

            Enemy other = hit.GetComponentInParent<Enemy>();
            if (other != null && other != this)
            {
                other.Knockback(away.normalized * 15f, 0.4f);
                other.TakeDirectDamage(explosionDamage * 2);
            }

            if (hit.attachedRigidbody != null && hit.GetComponentInParent<FlailBall>() != null)
                hit.attachedRigidbody.AddForce(away.normalized * 12f, ForceMode.VelocityChange);
        }
    }
}
