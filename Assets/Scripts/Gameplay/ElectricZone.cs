using UnityEngine;

// An electric floor trap. It cycles through three states:
//   Off     - dark, safe
//   Warning - blinks yellow, so the player knows it is about to turn on
//   Active  - bright and crackling: hurts the player AND enemies standing on it
// Smart players lure enemies onto it!
public class ElectricZone : MonoBehaviour
{
    public float offTime = 3.5f;
    public float warningTime = 1.2f;
    public float activeTime = 2f;
    public float startDelay = 0f;
    public int damage = 15;

    public Renderer zoneRenderer;
    public ParticleSystem sparks;
    public Color offColor = new Color(0.1f, 0.3f, 0.6f);
    public Color warningColor = new Color(1f, 0.85f, 0.1f);
    public Color activeColor = new Color(0.4f, 0.9f, 1f);

    public bool IsActive { get { return state == 2; } }

    Material material;
    int state;      // 0 = off, 1 = warning, 2 = active
    float timer;

    void Start()
    {
        if (zoneRenderer != null) { material = zoneRenderer.material; material.EnableKeyword("_EMISSION"); }
        timer = offTime + startDelay;
        SetState(0);
    }

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            if (state == 0) { SetState(1); timer = warningTime; }
            else if (state == 1) { SetState(2); timer = activeTime; }
            else { SetState(0); timer = offTime; }
        }

        if (material == null) return;
        if (state == 1)
        {
            bool on = Mathf.Repeat(Time.time * 6f, 1f) > 0.5f;
            material.SetColor("_EmissionColor", on ? warningColor * 0.9f : offColor * 0.12f);
        }
        else if (state == 2)
        {
            float flicker = 0.9f + Mathf.PerlinNoise(Time.time * 20f, 0f) * 0.7f;
            material.SetColor("_EmissionColor", activeColor * flicker);
        }
    }

    void SetState(int newState)
    {
        state = newState;
        if (material != null && state == 0) material.SetColor("_EmissionColor", offColor * 0.12f);

        if (sparks != null)
        {
            if (state == 2) sparks.Play();
            else sparks.Stop();
        }
        if (state == 2) AudioManager.Play(Sfx.Zap, 0.35f);
    }

    void OnTriggerStay(Collider other)
    {
        if (!IsActive) return;

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player != null) player.TakeDamage(damage, transform.position);

        Enemy enemy = other.GetComponentInParent<Enemy>();
        if (enemy != null) enemy.TakeHazardDamage(damage);
    }
}
