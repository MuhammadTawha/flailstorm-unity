using UnityEngine;

// The Level 4 boss: the CORE WARDEN.
//
// Phase 1 - Shielded: four armour plates orbit the core. The core cannot be
//           damaged until every plate has been smashed off.
// Phase 2 - Exposed:  the core chases the player, fires rings of orbs and
//           calls in Chasers.
// Phase 3 - Overdrive (below 50% health): faster, denser bullet rings.
//
// The boss uses a kinematic Rigidbody: it moves with MovePosition and cannot be
// pushed around, but the ball still collides with it normally.
[RequireComponent(typeof(Rigidbody))]
public class BossController : MonoBehaviour
{
    public static BossController Instance;

    [Header("Stats")]
    public string bossName = "CORE WARDEN";
    public int coreHealth = 600;
    public float moveSpeed = 2.4f;
    public float enragedSpeed = 3.6f;
    public int contactDamage = 20;
    public int scoreValue = 5000;

    [Header("Parts")]
    public BossPart[] shieldPlates;
    public Transform plateRing;
    public float ringSpinSpeed = 50f;
    public Renderer coreRenderer;
    public Color shieldedColor = new Color(0.55f, 0.35f, 1f);
    public Color exposedColor = new Color(1f, 0.15f, 0.35f);

    [Header("Attacks")]
    public EnemyBullet bulletPrefab;
    public float ringInterval = 3f;
    public int bulletsPerRing = 12;
    public float summonInterval = 9f;

    [Header("Effects")]
    public Animator animator;
    public GameObject deathEffect;

    public HealthSystem Health { get; private set; }
    public bool IsShielded { get { return platesLeft > 0; } }
    public bool IsDead { get; private set; }
    public bool IsEnraged { get; private set; }

    Rigidbody rb;
    Transform target;
    Material coreMaterial;
    int platesLeft;
    float ringTimer;
    float summonTimer;
    float ringAngleOffset;
    float flashTimer;

    void Awake()
    {
        Instance = this;
        rb = GetComponent<Rigidbody>();
        Health = new HealthSystem(coreHealth);
        if (coreRenderer != null) { coreMaterial = coreRenderer.material; coreMaterial.EnableKeyword("_EMISSION"); }
    }

    void Start()
    {
        if (GameManager.Instance != null && GameManager.Instance.player != null)
            target = GameManager.Instance.player.transform;

        platesLeft = 0;
        foreach (BossPart plate in shieldPlates)
        {
            if (plate == null) continue;
            plate.boss = this;
            platesLeft++;
        }

        ringTimer = 2.5f;
        summonTimer = summonInterval;
        SetCoreGlow();
        AudioManager.Play(Sfx.BossRoar);
        CameraRig.Shake(0.6f);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void FixedUpdate()
    {
        if (IsDead || target == null) return;

        // Drift toward the player but keep a little distance
        Vector3 toPlayer = target.position - rb.position;
        toPlayer.y = 0f;
        float speed = IsEnraged ? enragedSpeed : moveSpeed;
        if (toPlayer.magnitude > 4f)
            rb.MovePosition(rb.position + toPlayer.normalized * speed * Time.fixedDeltaTime);
    }

    void Update()
    {
        if (IsDead) return;

        if (plateRing != null)
            plateRing.Rotate(0f, (IsEnraged ? ringSpinSpeed * 1.6f : ringSpinSpeed) * Time.deltaTime, 0f);

        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f) SetCoreGlow();
        }

        // Bullet rings: slower while shielded, faster in overdrive
        ringTimer -= Time.deltaTime;
        if (ringTimer <= 0f)
        {
            int count = IsShielded ? 8 : (IsEnraged ? bulletsPerRing + 4 : bulletsPerRing);
            FireRing(count);
            ringTimer = IsShielded ? ringInterval * 1.4f : (IsEnraged ? ringInterval * 0.6f : ringInterval);
        }

        // Call in Chasers once the shield is gone
        if (!IsShielded)
        {
            summonTimer -= Time.deltaTime;
            if (summonTimer <= 0f)
            {
                summonTimer = summonInterval;
                Summon();
            }
        }
    }

    void FireRing(int count)
    {
        if (bulletPrefab == null) return;
        ringAngleOffset += 360f / count / 2f; // rotate each ring so there are always gaps to slip through
        for (int i = 0; i < count; i++)
        {
            Vector3 direction = Quaternion.Euler(0f, ringAngleOffset + 360f / count * i, 0f) * Vector3.forward;
            EnemyBullet bullet = Instantiate(bulletPrefab, transform.position + direction * 2.6f, Quaternion.identity);
            bullet.Launch(direction, IsEnraged ? 1.2f : 1f);
        }
        AudioManager.Play(Sfx.EnemyShoot, 0.8f, 0.7f);
    }

    void Summon()
    {
        if (GameManager.Instance == null || GameManager.Instance.spawner == null) return;
        GameManager.Instance.spawner.SpawnNearArenaEdge(EnemyType.Chaser, 2);
    }

    // ------------------------------------------------------------------ damage
    public void PlateDestroyed(BossPart plate)
    {
        platesLeft--;
        AudioManager.Play(Sfx.ShieldBreak);
        CameraRig.Shake(0.5f);
        TimeController.HitStop(0.08f);
        if (GameManager.Instance != null) GameManager.Instance.AddBonus(500, plate.transform.position, "PLATE SMASHED");

        if (platesLeft <= 0)
        {
            SetCoreGlow();
            AudioManager.Play(Sfx.BossRoar, 1f, 1.15f);
            if (GameManager.Instance != null) GameManager.Instance.hud.ShowBanner("CORE EXPOSED", "SMASH IT!", exposedColor);
        }
    }

    public void CoreHit(int damage, float impactSpeed, Vector3 point)
    {
        if (IsDead) return;

        if (IsShielded)
        {
            AudioManager.Play(Sfx.Clang, 0.8f, 0.8f);
            FloatingText.Spawn(point, "SHIELDED", shieldedColor, 0.9f);
            return;
        }

        Health.TakeDamage(damage);
        flashTimer = 0.08f;
        if (coreMaterial != null) coreMaterial.SetColor("_EmissionColor", Color.white * 8f);
        FloatingText.Spawn(point, damage.ToString(), new Color(1f, 0.85f, 0.2f), 1.4f);
        AudioManager.Play(Sfx.BallHitHeavy);
        if (animator != null) animator.SetTrigger("Hit");

        if (!IsEnraged && Health.Percent <= 0.5f) Enrage();
        if (Health.IsDead) Die();
    }

    void Enrage()
    {
        IsEnraged = true;
        if (animator != null) animator.SetBool("Enraged", true);
        AudioManager.Play(Sfx.BossRoar, 1f, 1.3f);
        CameraRig.Shake(0.7f);
        if (GameManager.Instance != null) GameManager.Instance.hud.ShowBanner("OVERDRIVE", "THE WARDEN IS ENRAGED", exposedColor);
    }

    void Die()
    {
        IsDead = true;
        if (deathEffect != null) Instantiate(deathEffect, transform.position, Quaternion.identity);
        AudioManager.Play(Sfx.Explosion, 1f, 0.7f);
        CameraRig.Shake(1f);
        PostFXController.HitPulse(1f);
        TimeController.SlowMotion(0.2f, 1.5f);

        // Clear all remaining enemies and bullets
        foreach (Enemy enemy in Enemy.All.ToArray()) if (enemy != null) enemy.TakeDirectDamage(9999);
        foreach (EnemyBullet bullet in FindObjectsByType<EnemyBullet>(FindObjectsSortMode.None)) Destroy(bullet.gameObject);

        if (GameManager.Instance != null) GameManager.Instance.OnBossDefeated(this);
        Destroy(gameObject);
    }

    void SetCoreGlow()
    {
        if (coreMaterial != null) coreMaterial.SetColor("_EmissionColor", (IsShielded ? shieldedColor : exposedColor) * 1.6f);
    }

    // Touching the boss hurts
    void OnCollisionStay(Collision collision)
    {
        PlayerController player = collision.collider.GetComponentInParent<PlayerController>();
        if (player != null) player.TakeDamage(contactDamage, transform.position);
    }
}
