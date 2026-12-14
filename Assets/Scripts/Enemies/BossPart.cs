using UnityEngine;

// A hittable piece of the boss: either the core or one of its shield plates.
// The wrecking ball calls TakeHit; plates break on their own, the core passes
// the damage to the BossController.
public class BossPart : MonoBehaviour
{
    [HideInInspector] public BossController boss;
    public bool isCore = false;
    public int health = 60;
    public Renderer partRenderer;
    public Color glowColor = new Color(0.55f, 0.35f, 1f);
    public GameObject breakEffect;

    Material material;
    float flashTimer;

    void Awake()
    {
        if (boss == null) boss = GetComponentInParent<BossController>();
        if (partRenderer != null) { material = partRenderer.material; material.EnableKeyword("_EMISSION"); }
    }

    public void TakeHit(int damage, float impactSpeed, Vector3 point)
    {
        if (boss == null) return;

        if (isCore)
        {
            boss.CoreHit(damage, impactSpeed, point);
            return;
        }

        health -= damage;
        FloatingText.Spawn(point, damage.ToString(), Color.white, 1f);
        AudioManager.Play(Sfx.Clang, 0.8f);
        flashTimer = 0.08f;
        if (material != null) material.SetColor("_EmissionColor", Color.white * 6f);

        if (health <= 0)
        {
            if (breakEffect != null) Instantiate(breakEffect, transform.position, Quaternion.identity);
            boss.PlateDestroyed(this);
            Destroy(gameObject);
        }
    }

    void Update()
    {
        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f && material != null) material.SetColor("_EmissionColor", glowColor * 1.5f);
        }
    }
}
