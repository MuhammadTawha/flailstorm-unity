using UnityEngine;

// Top-down camera that gently follows the player and can shake.
// Shake uses "trauma": every impact adds trauma, which fades away over time.
// The shake strength is trauma squared, so small hits shake a little and big
// hits shake a lot.
public class CameraRig : MonoBehaviour
{
    public static CameraRig Instance;

    public Transform target;                         // the player
    public Vector3 offset = new Vector3(0f, 20f, -13.5f);
    public float pitch = 60f;                        // how steeply the camera looks down
    [Range(0f, 1f)] public float followAmount = 0.3f; // 0 = fixed camera, 1 = locked to the player
    public float smoothing = 4f;

    [Header("Shake")]
    public float maxShakeOffset = 0.7f;
    public float maxShakeAngle = 2.5f;
    public float traumaFadeSpeed = 1.6f;

    float trauma;
    Vector3 basePosition;
    Quaternion baseRotation;

    void Awake()
    {
        Instance = this;
        baseRotation = Quaternion.Euler(pitch, 0f, 0f);
        basePosition = offset;
        transform.SetPositionAndRotation(basePosition, baseRotation);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Call from anywhere: CameraRig.Shake(0.3f);
    public static void Shake(float amount)
    {
        if (Instance == null || !SaveSystem.Data.screenShake) return;
        Instance.trauma = Mathf.Clamp01(Instance.trauma + amount);
    }

    void LateUpdate()
    {
        // Follow part of the player's position so the whole arena stays in view
        Vector3 focus = target != null ? target.position * followAmount : Vector3.zero;
        focus.y = 0f;
        Vector3 wanted = focus + offset;
        float k = 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime);
        basePosition = Vector3.Lerp(basePosition, wanted, k);

        // Shake with smooth random noise (Perlin) so it feels like a rumble
        float shake = trauma * trauma;
        float time = Time.unscaledTime * 25f;
        Vector3 shakeOffset = new Vector3(
            (Mathf.PerlinNoise(time, 0f) - 0.5f) * 2f,
            0f,
            (Mathf.PerlinNoise(0f, time) - 0.5f) * 2f) * maxShakeOffset * shake;
        float roll = (Mathf.PerlinNoise(time, time) - 0.5f) * 2f * maxShakeAngle * shake;

        transform.position = basePosition + shakeOffset;
        transform.rotation = baseRotation * Quaternion.Euler(0f, 0f, roll);

        trauma = Mathf.Max(0f, trauma - traumaFadeSpeed * Time.unscaledDeltaTime);
    }
}
