using TMPro;
using UnityEngine;

// A number or word that pops up in the world (damage, +points, "COMBO!")
// then floats upward and fades out.
public class FloatingText : MonoBehaviour
{
    public TextMeshPro label;
    public float lifeTime = 0.9f;
    public float riseSpeed = 2.5f;

    float age;
    float baseSize = 1f;
    Color color;

    // Creates a floating text using the prefab stored on the GameManager
    public static void Spawn(Vector3 position, string text, Color color, float size = 1f)
    {
        if (GameManager.Instance == null || GameManager.Instance.floatingTextPrefab == null) return;
        Vector3 jitter = new Vector3(Random.Range(-0.3f, 0.3f), 0f, Random.Range(-0.2f, 0.2f));
        FloatingText ft = Instantiate(GameManager.Instance.floatingTextPrefab, position + Vector3.up * 1.6f + jitter, Quaternion.identity);
        ft.Setup(text, color, size);
    }

    public void Setup(string text, Color textColor, float size)
    {
        label.text = text;
        color = textColor;
        label.color = color;
        baseSize = size;
        transform.localScale = Vector3.zero;
    }

    void Update()
    {
        age += Time.unscaledDeltaTime;
        float t = age / lifeTime;

        // Quick "pop" (grow past full size then settle)
        float pop = t < 0.15f ? Mathf.Lerp(0f, 1.35f, t / 0.15f) : Mathf.Lerp(1.35f, 1f, (t - 0.15f) / 0.2f);
        transform.localScale = Vector3.one * baseSize * pop;
        transform.position += Vector3.forward * riseSpeed * Time.unscaledDeltaTime;

        // Fade during the last 40% of its life
        Color c = color;
        c.a = t < 0.6f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.6f) / 0.4f);
        label.color = c;

        // Always face the camera
        if (Camera.main != null) transform.rotation = Camera.main.transform.rotation;

        if (age >= lifeTime) Destroy(gameObject);
    }
}
