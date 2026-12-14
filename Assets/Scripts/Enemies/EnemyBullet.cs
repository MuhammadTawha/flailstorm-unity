using UnityEngine;

// A slow energy orb fired by Shooters and the boss.
// It hurts the player, and the wrecking ball can smash it out of the air.
[RequireComponent(typeof(Rigidbody))]
public class EnemyBullet : MonoBehaviour
{
    public float speed = 9f;
    public int damage = 12;
    public float lifeTime = 6f;
    public GameObject popEffect;

    public void Launch(Vector3 direction, float speedMultiplier = 1f)
    {
        direction.y = 0f;
        GetComponent<Rigidbody>().linearVelocity = direction.normalized * speed * speedMultiplier;
        Destroy(gameObject, lifeTime);
    }

    void OnTriggerEnter(Collider other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player != null)
        {
            player.TakeDamage(damage, transform.position);
            Pop();
            return;
        }

        if (other.GetComponentInParent<FlailBall>() != null)
        {
            // Deflected by the ball: small reward
            AudioManager.Play(Sfx.Deflect, 0.7f);
            if (GameManager.Instance != null) GameManager.Instance.AddBonus(10, transform.position, "BLOCK");
            Pop();
            return;
        }

        // Walls (solid, non-trigger colliders that are not enemies)
        if (!other.isTrigger && other.GetComponentInParent<Enemy>() == null && other.GetComponentInParent<BossController>() == null)
        {
            Pop();
        }
    }

    void Pop()
    {
        if (popEffect != null) Instantiate(popEffect, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }
}
