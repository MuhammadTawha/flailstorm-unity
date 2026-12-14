using System.Collections;
using UnityEngine;

// Every sound effect in the game. The order must match the "sfxClips" array.
public enum Sfx
{
    UIHover, UIClick, UIBack,
    BallHit, BallHitHeavy, Clang, EnemyDie, Explosion,
    PlayerHurt, LifeLost, Dash,
    Shard, PowerUp, Heal,
    EnemyShoot, Deflect,
    WaveStart, WaveClear, ComboUp, LevelClear, GameOver, StarPop,
    BossRoar, ShieldBreak, FuseBeep, Zap, Tick, Go, Swing
}

// Plays music and sound effects.
// One AudioManager lives for the whole game (DontDestroyOnLoad), so the music
// can fade smoothly from one scene to the next instead of cutting out.
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Sound effects (same order as the Sfx enum)")]
    public AudioClip[] sfxClips;

    [Header("Music")]
    public AudioClip menuMusic;
    public AudioClip gameMusic;
    public AudioClip bossMusic;
    public AudioClip sceneMusic;          // the music this scene wants to play

    [Header("Mix")]
    public float musicLevel = 0.55f;      // music is kept a bit quieter than effects
    public int voices = 16;               // how many effects can play at once

    AudioSource musicA;
    AudioSource musicB;
    AudioSource[] sfxSources;
    AudioLowPassFilter lowPassA, lowPassB;
    int nextVoice;
    float[] lastPlayTime;
    Coroutine fadeRoutine;

    void Awake()
    {
        // If an AudioManager already exists (we came from another scene),
        // just ask it to play this scene's music and remove this copy.
        if (Instance != null && Instance != this)
        {
            Instance.PlayMusic(sceneMusic);
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        musicA = CreateMusicSource(out lowPassA);
        musicB = CreateMusicSource(out lowPassB);

        sfxSources = new AudioSource[voices];
        for (int i = 0; i < voices; i++)
        {
            sfxSources[i] = gameObject.AddComponent<AudioSource>();
            sfxSources[i].playOnAwake = false;
        }
        lastPlayTime = new float[System.Enum.GetValues(typeof(Sfx)).Length];

        SettingsMenu.ApplySavedDisplaySettings();
        PlayMusic(sceneMusic);
    }

    AudioSource CreateMusicSource(out AudioLowPassFilter filter)
    {
        GameObject child = new GameObject("MusicSource");
        child.transform.SetParent(transform);
        AudioSource source = child.AddComponent<AudioSource>();
        source.loop = true;
        source.playOnAwake = false;
        source.volume = 0f;
        filter = child.AddComponent<AudioLowPassFilter>();
        filter.cutoffFrequency = 22000f;
        return source;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ---------------------------------------------------------------- effects

    // Short way to play a sound from any script: AudioManager.Play(Sfx.Dash);
    public static void Play(Sfx sound, float volume = 1f, float pitch = 1f, float pitchRandom = 0.06f)
    {
        if (Instance != null) Instance.PlaySound(sound, volume, pitch, pitchRandom);
    }

    void PlaySound(Sfx sound, float volume, float pitch, float pitchRandom)
    {
        int index = (int)sound;
        if (sfxClips == null || index >= sfxClips.Length || sfxClips[index] == null) return;

        // Do not stack the same sound many times in one instant (e.g. 10 shards)
        if (Time.unscaledTime - lastPlayTime[index] < 0.03f) return;
        lastPlayTime[index] = Time.unscaledTime;

        AudioSource source = sfxSources[nextVoice];
        nextVoice = (nextVoice + 1) % sfxSources.Length;

        source.clip = sfxClips[index];
        source.volume = volume * SaveSystem.Data.sfxVolume;
        source.pitch = pitch + Random.Range(-pitchRandom, pitchRandom);
        source.Play();
    }

    // ---------------------------------------------------------------- music

    // Cross-fades from the current track to a new one
    public void PlayMusic(AudioClip clip)
    {
        if (clip == null) return;
        if (musicA.clip == clip && musicA.isPlaying) return;

        // swap the two sources: B becomes the old track that fades out
        AudioSource old = musicA;
        musicA = musicB;
        musicB = old;
        AudioLowPassFilter oldFilter = lowPassA;
        lowPassA = lowPassB;
        lowPassB = oldFilter;

        musicA.clip = clip;
        musicA.volume = 0f;
        musicA.Play();

        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(CrossFade(1.2f));
    }

    IEnumerator CrossFade(float duration)
    {
        float startB = musicB.volume;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float k = t / duration;
            musicA.volume = Mathf.Lerp(0f, TargetMusicVolume(), k);
            musicB.volume = Mathf.Lerp(startB, 0f, k);
            yield return null;
        }
        musicA.volume = TargetMusicVolume();
        musicB.Stop();
        fadeRoutine = null;
    }

    float TargetMusicVolume()
    {
        return SaveSystem.Data.musicVolume * musicLevel;
    }

    // Called by the settings menu when the sliders move
    public void ApplyVolumes()
    {
        if (fadeRoutine == null && musicA != null) musicA.volume = TargetMusicVolume();
    }

    // Makes the music sound "underwater" while the game is paused
    public void SetMuffled(bool muffled)
    {
        float cutoff = muffled ? 900f : 22000f;
        if (lowPassA != null) lowPassA.cutoffFrequency = cutoff;
        if (lowPassB != null) lowPassB.cutoffFrequency = cutoff;
    }
}
