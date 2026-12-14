using UnityEngine;

// The wrecking ball on the end of the player's chain.
//
// It is a real physics object: a Rigidbody joined to the player with a
// ConfigurableJoint whose "linear limit" is the chain length. When the player
// moves, the joint drags the ball, so turning sharply whips it around.
//
// Damage depends on how fast the ball hits (the collision's relative velocity):
// a slow tap does nothing, a fast swing smashes enemies.
[RequireComponent(typeof(Rigidbody))]
public class FlailBall : MonoBehaviour
{
    public static FlailBall Instance;

    [Header("Chain")]
    public PlayerController player;
    public Rigidbody playerBody;
    public LineRenderer chain;
    public float orbitAssist = 16f;      // extra push that keeps the ball circling while moving
    public float maxSpeed = 30f;

    [Header("Damage")]
    public float minDamageSpeed = 5f;    // slower hits do no damage
    public float damagePerSpeed = 2.2f;  // damage = speed x this
    public float heavyHitSpeed = 15f;    // hits faster than this are "heavy" (hit stop, big shake)

    [Header("Visuals")]
    public Renderer ballRenderer;
    public Color slowColor = new Color(0.6f, 0.2f, 1f);
    public Color fastColor = new Color(1f, 0.3f, 0.9f);
    public float slowGlow = 1.2f;
    public float fastGlow = 6f;
    public TrailRenderer trail;
    public GameObject hitSparkEffect;

    [Header("Mega Ball power-up")]
    public float megaScale = 1.6f;
    public float megaDamage = 1.5f;

    public float Speed { get { return rb.linearVelocity.magnitude; } }
    public Vector3 Velocity { get { return rb.linearVelocity; } }
    public bool IsMega { get { return megaTimer > 0f; } }
    public float MegaTimer { get { return megaTimer; } }

    Rigidbody rb;
    Material ballMaterial;
    Vector3 normalScale;
    float megaTimer;
    float damageMultiplier = 1f;
    float swingSoundCooldown;

    void Awake()
    {
        Instance = this;
        rb = GetComponent<Rigidbody>();
        normalScale = transform.localScale;
        if (ballRenderer != null) { ballMaterial = ballRenderer.material; ballMaterial.EnableKeyword("_EMISSION"); }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void FixedUpdate()
    {
        if (playerBody == null) return;

        // Orbit assist: while the player is moving, push the ball sideways in
        // the direction it is already circling, so it is easy to keep it spinning.
        Vector3 fromPlayer = rb.position - playerBody.position;
        fromPlayer.y = 0f;
        float input = player != null ? player.MoveInput.magnitude : 0f;
        if (fromPlayer.sqrMagnitude > 0.25f && input > 0.1f)
        {
            Vector3 relativeVelocity = rb.linearVelocity - playerBody.linearVelocity;
            float spinDirection = Mathf.Sign(Vector3.Cross(fromPlayer, relativeVelocity).y);
            if (spinDirection == 0f) spinDirection = 1f;
            Vector3 tangent = Vector3.Cross(Vector3.up, fromPlayer.normalized) * spinDirection;
            rb.AddForce(tangent * orbitAssist * input, ForceMode.Acceleration);
        }

        rb.linearVelocity = Vector3.ClampMagnitude(rb.linearVelocity, maxSpeed);
    }

    void Update()
    {
        // Mega Ball timer
        if (megaTimer > 0f)
        {
            megaTimer -= Time.deltaTime;
            if (megaTimer <= 0f) EndMegaBall();
        }

        // Glow brighter and leave a trail the faster the ball moves,
        // so the player can SEE when it is fast enough to do damage
        float power = Mathf.InverseLerp(minDamageSpeed * 0.6f, heavyHitSpeed, Speed);
        if (ballMaterial != null)
        {
            Color c = Color.Lerp(slowColor, fastColor, power) * Mathf.Lerp(slowGlow, fastGlow, power);
            ballMaterial.SetColor("_EmissionColor", c);
        }
        if (trail != null) trail.emitting = Speed > minDamageSpeed;

        // Whoosh sound when the ball is swinging fast
        swingSoundCooldown -= Time.deltaTime;
        if (Speed > heavyHitSpeed && swingSoundCooldown <= 0f)
        {
            AudioManager.Play(Sfx.Swing, 0.5f, 1f + power * 0.2f);
            swingSoundCooldown = 0.35f;
        }
    }

    void LateUpdate()
    {
        // Draw the chain between the player and the ball
        if (chain != null && playerBody != null)
        {
            chain.SetPosition(0, playerBody.position);
            chain.SetPosition(1, transform.position);
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        float impact = collision.relativeVelocity.magnitude;
        Vector3 point = collision.GetContact(0).point;

        // Hit an enemy?
        Enemy enemy = collision.collider.GetComponentInParent<Enemy>();
        if (enemy != null)
        {
            if (impact >= minDamageSpeed)
            {
                Vector3 direction = enemy.transform.position - transform.position;
                enemy.TakeHit(DamageFor(impact), direction, impact);
                HitFeedback(impact, point);
            }
            return;
        }

        // Hit part of the boss?
        BossPart bossPart = collision.collider.GetComponentInParent<BossPart>();
        if (bossPart != null)
        {
            if (impact >= minDamageSpeed)
            {
                bossPart.TakeHit(DamageFor(impact), impact, point);
                HitFeedback(impact, point);
            }
            return;
        }

        // Hit a wall
        if (impact > 9f)
        {
            AudioManager.Play(Sfx.Clang, 0.35f, 1.2f);
            if (hitSparkEffect != null) Instantiate(hitSparkEffect, point, Quaternion.identity);
            CameraRig.Shake(0.08f);
        }
    }

    public int DamageFor(float impactSpeed)
    {
        return Mathf.RoundToInt(impactSpeed * damagePerSpeed * damageMultiplier);
    }

    void HitFeedback(float impact, Vector3 point)
    {
        if (hitSparkEffect != null) Instantiate(hitSparkEffect, point, Quaternion.identity);

        if (impact >= heavyHitSpeed)
        {
            TimeController.HitStop(0.05f);
            CameraRig.Shake(0.35f);
            PostFXController.HitPulse(0.6f);
        }
        else
        {
            CameraRig.Shake(0.15f);
        }
    }

    // ---------------------------------------------------------------- power-up
    public void ActivateMegaBall(float seconds)
    {
        megaTimer = seconds;
        damageMultiplier = megaDamage;
        transform.localScale = normalScale * megaScale;
    }

    void EndMegaBall()
    {
        megaTimer = 0f;
        damageMultiplier = 1f;
        transform.localScale = normalScale;
    }
}
