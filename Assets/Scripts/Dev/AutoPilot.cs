using UnityEngine;

// Developer tool: a simple bot that plays the game.
// It circles around the nearest enemy so the swinging ball sweeps into it,
// dashes away when an enemy gets too close, and collects shards.
// Used by the automated play tests and the screenshot / video capture.
[RequireComponent(typeof(PlayerController))]
public class AutoPilot : MonoBehaviour
{
    public float orbitDistance = 3.5f;
    public float circleDirection = 1f;

    PlayerController player;
    float dashCheckTimer;
    float flipTimer;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        player.useBotInput = true;
    }

    void OnDestroy()
    {
        if (player != null) player.useBotInput = false;
    }

    void Update()
    {
        Vector3 me = transform.position;
        Enemy nearest = null;
        float nearestDistance = float.MaxValue;
        foreach (Enemy e in Enemy.All)
        {
            float d = Vector3.Distance(me, e.transform.position);
            if (d < nearestDistance) { nearestDistance = d; nearest = e; }
        }

        Vector3 move;
        if (nearest == null && BossController.Instance != null)
        {
            nearest = null;
            Vector3 toBoss = BossController.Instance.transform.position - me;
            toBoss.y = 0f;
            move = Circle(toBoss, 5f);
        }
        else if (nearest != null)
        {
            Vector3 toEnemy = nearest.transform.position - me;
            toEnemy.y = 0f;
            move = Circle(toEnemy, orbitDistance);
        }
        else
        {
            // No enemies: wander in a big circle around the middle of the arena
            Vector3 toCentre = -me;
            toCentre.y = 0f;
            move = Circle(toCentre, 5f);
        }

        // Keep away from the walls
        if (Mathf.Abs(me.x) > 13f) move.x -= Mathf.Sign(me.x);
        if (Mathf.Abs(me.z) > 7.5f) move.z -= Mathf.Sign(me.z);

        // Change circling direction now and then so the ball whips around
        flipTimer -= Time.deltaTime;
        if (flipTimer <= 0f)
        {
            flipTimer = Random.Range(2.5f, 4.5f);
            circleDirection = -circleDirection;
        }

        player.botMove = new Vector2(move.x, move.z).normalized;

        // Dash out of trouble
        dashCheckTimer -= Time.deltaTime;
        if (nearest != null && nearestDistance < 1.8f && dashCheckTimer <= 0f)
        {
            player.botDash = true;
            dashCheckTimer = 1f;
        }
    }

    // Circle around a point at the given distance
    Vector3 Circle(Vector3 toTarget, float distance)
    {
        Vector3 side = Vector3.Cross(Vector3.up, toTarget.normalized) * circleDirection;
        float inOut = Mathf.Clamp((toTarget.magnitude - distance) * 0.5f, -1f, 1f);
        return side + toTarget.normalized * inOut;
    }
}
