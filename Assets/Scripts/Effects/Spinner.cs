using UnityEngine;

// Spins and gently bobs an object. Used for background decorations and
// the menu showcase. Uses unscaled time so it keeps moving when paused.
public class Spinner : MonoBehaviour
{
    public Vector3 degreesPerSecond = new Vector3(0f, 30f, 0f);
    public float bobHeight = 0f;
    public float bobSpeed = 1f;

    Vector3 startPosition;
    float offset;

    void Start()
    {
        startPosition = transform.localPosition;
        offset = Random.Range(0f, 10f);
    }

    void Update()
    {
        transform.Rotate(degreesPerSecond * Time.unscaledDeltaTime, Space.Self);
        if (bobHeight > 0f)
        {
            float y = Mathf.Sin((Time.unscaledTime + offset) * bobSpeed) * bobHeight;
            transform.localPosition = startPosition + Vector3.up * y;
        }
    }
}
