using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Adds short post-processing pulses on top of the normal neon look:
//   - heavy hits briefly add chromatic aberration (colour split)
//   - getting hurt flashes a red vignette around the screen
public class PostFXController : MonoBehaviour
{
    public static PostFXController Instance;

    public Volume volume;
    public Color hurtColor = new Color(1f, 0.1f, 0.25f);

    ChromaticAberration chromatic;
    Vignette vignette;
    float baseChromatic;
    float baseVignette;
    Color baseVignetteColor;
    float hitPulse;
    float hurtPulse;

    void Awake()
    {
        Instance = this;
        if (volume == null) volume = GetComponent<Volume>();
        if (volume == null) return;

        // volume.profile makes a copy, so the asset on disk is never changed
        VolumeProfile profile = volume.profile;
        if (profile.TryGet(out chromatic)) baseChromatic = chromatic.intensity.value;
        if (profile.TryGet(out vignette))
        {
            baseVignette = vignette.intensity.value;
            baseVignetteColor = vignette.color.value;
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static void HitPulse(float amount)
    {
        if (Instance != null) Instance.hitPulse = Mathf.Clamp01(Instance.hitPulse + amount);
    }

    public static void HurtPulse()
    {
        if (Instance != null) Instance.hurtPulse = 1f;
    }

    void Update()
    {
        hitPulse = Mathf.MoveTowards(hitPulse, 0f, Time.unscaledDeltaTime * 3f);
        hurtPulse = Mathf.MoveTowards(hurtPulse, 0f, Time.unscaledDeltaTime * 2f);

        if (chromatic != null)
            chromatic.intensity.value = Mathf.Lerp(baseChromatic, 1f, hitPulse);

        if (vignette != null)
        {
            vignette.intensity.value = baseVignette + hurtPulse * 0.25f;
            vignette.color.value = Color.Lerp(baseVignetteColor, hurtColor, hurtPulse);
        }
    }
}
