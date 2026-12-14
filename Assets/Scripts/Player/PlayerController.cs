using UnityEngine;
using UnityEngine.InputSystem;

// The player's hover-core.
//  - Moves with the "Move" input action (WASD / arrow keys / left stick)
//  - Dashes with the "Dash" action (Space / Shift / gamepad A): very fast and
//    invincible for a moment
//  - Has health; reaching 0 costs a life (handled by GameManager)
// Movement uses a Rigidbody, so the player collides with walls and enemies,
// and the chain (a physics joint) drags the wrecking ball behind it.
[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [Header("Input")]
    public InputActionAsset controls;

    [Header("Movement")]
    public float moveSpeed = 9f;
    public float acceleration = 70f;

    [Header("Dash")]
    public float dashSpeed = 24f;
    public float dashTime = 0.16f;
    public float dashCooldown = 0.9f;

    [Header("Health")]
    public int maxHealth = 100;
    public float invincibleTime = 1f;          // after being hit
    public float respawnInvincibleTime = 2.5f; // after losing a life

    [Header("Visuals")]
    public Transform body;
    public Renderer[] bodyRenderers;
    public Animator animator;
    public GameObject shieldBubble;
    public ParticleSystem dashParticles;
    public GameObject hurtEffect;
    public GameObject deathEffect;
    public GameObject shockwaveEffect;

    // Values other scripts can read
    public HealthSystem Health { get; private set; }
    public Vector2 MoveInput { get; private set; }
    public bool IsDashing { get; private set; }
    public bool Dead { get; private set; }
    public float DashReady01 { get { return 1f - Mathf.Clamp01(cooldownTimer / dashCooldown); } }
    public float ShieldTimer { get; private set; }
    public float MagnetTimer { get; private set; }
    public float TotalDistanceMoved { get; private set; }
    public int DashCount { get; private set; }

    [HideInInspector] public bool inputEnabled = true;
    [HideInInspector] public bool godMode;   // developer tool: cannot take damage

    // Used by the AutoPilot (demo / automated tests) instead of the keyboard
    [HideInInspector] public bool useBotInput;
    [HideInInspector] public Vector2 botMove;
    [HideInInspector] public bool botDash;

    InputAction moveAction;
    InputAction dashAction;
    Rigidbody rb;
    float dashTimer;
    float cooldownTimer;
    float invincibleTimer;
    Vector3 dashDirection;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        Health = new HealthSystem(maxHealth);

        moveAction = controls.FindAction("Player/Move", true);
        dashAction = controls.FindAction("Player/Dash", true);
    }

    void OnEnable()
    {
        controls.FindActionMap("Player", true).Enable();
    }

    void Update()
    {
        // 1. Read input
        Vector2 move = useBotInput ? botMove : moveAction.ReadValue<Vector2>();
        if (!inputEnabled || Dead) move = Vector2.zero;
        MoveInput = Vector2.ClampMagnitude(move, 1f);

        bool dashPressed = useBotInput ? botDash : dashAction.WasPressedThisFrame();
        botDash = false;
        if (dashPressed && cooldownTimer <= 0f && inputEnabled && !Dead && Time.timeScale > 0f)
        {
            StartDash();
        }

        // 2. Timers
        cooldownTimer -= Time.deltaTime;
        invincibleTimer -= Time.deltaTime;
        ShieldTimer = Mathf.Max(0f, ShieldTimer - Time.deltaTime);
        MagnetTimer = Mathf.Max(0f, MagnetTimer - Time.deltaTime);

        // 3. Visuals: blink while invincible, tilt toward movement, shield bubble
        bool visible = !Dead && (invincibleTimer <= 0f || Mathf.Repeat(Time.time * 14f, 1f) > 0.35f);
        foreach (Renderer r in bodyRenderers) r.enabled = visible;

        if (body != null)
        {
            Quaternion tilt = Quaternion.Euler(MoveInput.y * 18f, 0f, -MoveInput.x * 18f);
            body.localRotation = Quaternion.Slerp(body.localRotation, tilt, 10f * Time.deltaTime);
        }
        if (shieldBubble != null) shieldBubble.SetActive(ShieldTimer > 0f && !Dead);
    }

    void FixedUpdate()
    {
        if (Dead)
        {
            rb.linearVelocity = Vector3.zero;
            return;
        }

        if (dashTimer > 0f)
        {
            dashTimer -= Time.fixedDeltaTime;
            rb.linearVelocity = dashDirection * dashSpeed;
            if (dashTimer <= 0f) IsDashing = false;
            return;
        }

        // Smoothly speed up / slow down toward the wanted velocity
        Vector3 target = new Vector3(MoveInput.x, 0f, MoveInput.y) * moveSpeed;
        rb.linearVelocity = Vector3.MoveTowards(rb.linearVelocity, target, acceleration * Time.fixedDeltaTime);
        TotalDistanceMoved += rb.linearVelocity.magnitude * Time.fixedDeltaTime;
    }

    void StartDash()
    {
        Vector3 direction = new Vector3(MoveInput.x, 0f, MoveInput.y);
        if (direction.sqrMagnitude < 0.01f) direction = rb.linearVelocity;
        if (direction.sqrMagnitude < 0.01f) direction = Vector3.forward;
        dashDirection = direction.normalized;

        dashTimer = dashTime;
        cooldownTimer = dashCooldown;
        IsDashing = true;
        DashCount++;

        if (dashParticles != null) dashParticles.Play();
        if (animator != null) animator.SetTrigger("Dash");
        AudioManager.Play(Sfx.Dash, 0.8f);
        CameraRig.Shake(0.12f);
    }

    // Called by enemies, bullets, explosions and hazards
    public void TakeDamage(int amount, Vector3 sourcePosition)
    {
        if (Dead || IsDashing || invincibleTimer > 0f || godMode) return;
        if (GameManager.Instance != null && !GameManager.Instance.CanPlayerBeHurt) return;

        // A shield blocks one hit completely
        if (ShieldTimer > 0f)
        {
            ShieldTimer = 0f;
            invincibleTimer = 0.6f;
            AudioManager.Play(Sfx.Deflect);
            FloatingText.Spawn(transform.position, "SHIELD BROKEN", new Color(0.4f, 0.9f, 1f), 0.8f);
            Shockwave(4f, 14f);
            return;
        }

        Health.TakeDamage(amount);
        invincibleTimer = invincibleTime;

        // Knock the player away from what hit it
        Vector3 away = transform.position - sourcePosition;
        away.y = 0f;
        if (away.sqrMagnitude > 0.001f) rb.linearVelocity = away.normalized * 12f;

        AudioManager.Play(Sfx.PlayerHurt);
        CameraRig.Shake(0.45f);
        PostFXController.HurtPulse();
        if (animator != null) animator.SetTrigger("Hurt");
        if (hurtEffect != null) Instantiate(hurtEffect, transform.position, Quaternion.identity);

        if (GameManager.Instance != null) GameManager.Instance.OnPlayerDamaged(amount);

        if (Health.IsDead) Die();
    }

    void Die()
    {
        Dead = true;
        IsDashing = false;
        dashTimer = 0f;
        if (deathEffect != null) Instantiate(deathEffect, transform.position, Quaternion.identity);
        AudioManager.Play(Sfx.LifeLost);
        CameraRig.Shake(0.8f);
        if (GameManager.Instance != null) GameManager.Instance.OnPlayerDeath();
    }

    // Brings the player back after losing a life
    public void Respawn()
    {
        Dead = false;
        Health.Reset();
        invincibleTimer = respawnInvincibleTime;
        Shockwave(7f, 20f);
    }

    // Pushes every nearby enemy away (used on respawn and when a shield breaks)
    public void Shockwave(float radius, float force)
    {
        if (shockwaveEffect != null) Instantiate(shockwaveEffect, transform.position, Quaternion.identity);
        foreach (Enemy enemy in Enemy.All.ToArray())
        {
            if (enemy == null) continue;
            Vector3 away = enemy.transform.position - transform.position;
            away.y = 0f;
            if (away.magnitude < radius) enemy.Knockback(away.normalized * force, 0.5f);
        }
    }

    public void Heal(int amount)
    {
        Health.Heal(amount);
    }

    public void AddShield(float seconds)
    {
        ShieldTimer = seconds;
    }

    public void AddMagnet(float seconds)
    {
        MagnetTimer = seconds;
    }
}
