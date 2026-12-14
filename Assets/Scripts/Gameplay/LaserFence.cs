using UnityEngine;

// Level 3's closing laser walls. Four laser beams form a rectangle around the
// arena. After every wave they move inward, so the safe space gets smaller.
// Touching a laser hurts the player.
public class LaserFence : MonoBehaviour
{
    public Transform north, south, east, west;   // the four laser beams
    public Vector2 startHalfSize = new Vector2(15.5f, 9.5f);
    public float shrinkPerWave = 1.2f;
    public float minHalfHeight = 6f;
    public float moveSpeed = 1.5f;
    public int damage = 10;

    Vector2 currentHalfSize;
    Vector2 targetHalfSize;

    // The area that is still safe (the spawner uses this)
    public Vector2 SafeHalfSize { get { return targetHalfSize; } }

    void Awake()
    {
        currentHalfSize = startHalfSize;
        targetHalfSize = startHalfSize;
        UpdateBeams();
    }

    // Called by GameManager when a wave is cleared
    public void Shrink()
    {
        float amount = shrinkPerWave;
        targetHalfSize = new Vector2(
            Mathf.Max(minHalfHeight * 1.6f, targetHalfSize.x - amount * 1.6f),
            Mathf.Max(minHalfHeight, targetHalfSize.y - amount));
    }

    void Update()
    {
        currentHalfSize = Vector2.MoveTowards(currentHalfSize, targetHalfSize, moveSpeed * Time.deltaTime);
        UpdateBeams();
    }

    void UpdateBeams()
    {
        if (north == null) return;
        float w = currentHalfSize.x;
        float h = currentHalfSize.y;

        north.localPosition = new Vector3(0f, 0f, h);
        south.localPosition = new Vector3(0f, 0f, -h);
        east.localPosition = new Vector3(w, 0f, 0f);
        west.localPosition = new Vector3(-w, 0f, 0f);

        north.localScale = new Vector3(w * 2f, north.localScale.y, north.localScale.z);
        south.localScale = new Vector3(w * 2f, south.localScale.y, south.localScale.z);
        east.localScale = new Vector3(east.localScale.x, east.localScale.y, h * 2f);
        west.localScale = new Vector3(west.localScale.x, west.localScale.y, h * 2f);
    }

    // The beams are trigger colliders on child objects; a kinematic Rigidbody
    // on this object collects their trigger messages here.
    void OnTriggerStay(Collider other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        // The "source" is placed outside the player, so the knockback pushes them back toward the centre
        if (player != null) player.TakeDamage(damage, player.transform.position * 1.5f);
    }
}
