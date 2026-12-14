"""
Flailstorm sound generator.

Every sound effect and music track in the game is synthesised by this script
from simple waveforms (sine, saw, square, noise) - no recorded or downloaded
audio is used.

Usage (from the project root):
    python3 Tools/AudioGenerator/generate_audio.py

Needs: Python 3, numpy, scipy
Output: Assets/Audio/SFX/*.wav and Assets/Audio/Music/*.wav (16-bit, 44.1 kHz)
"""

import os
import wave

import numpy as np
from scipy.signal import butter, lfilter

SR = 44100
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SFX_DIR = os.path.join(ROOT, "Assets", "Audio", "SFX")
MUSIC_DIR = os.path.join(ROOT, "Assets", "Audio", "Music")
RNG = np.random.default_rng(7)


# ----------------------------------------------------------------- helpers
def t_axis(seconds):
    return np.arange(int(SR * seconds)) / SR


def osc(kind, freq, seconds, phase=0.0):
    """Oscillator. freq may be a number or an array (for pitch sweeps)."""
    n = int(SR * seconds)
    if np.isscalar(freq):
        f = np.full(n, float(freq))
    else:
        f = np.asarray(freq, dtype=float)[:n]
        if len(f) < n:  # hold the last value if the sweep is shorter than the sound
            f = np.concatenate([f, np.full(n - len(f), f[-1])])
    ph = 2 * np.pi * np.cumsum(f) / SR + phase
    if kind == "sine":
        return np.sin(ph)
    if kind == "square":
        return np.sign(np.sin(ph))
    if kind == "saw":
        return 2.0 * ((ph / (2 * np.pi)) % 1.0) - 1.0
    if kind == "tri":
        return 2.0 * np.abs(2.0 * ((ph / (2 * np.pi)) % 1.0) - 1.0) - 1.0
    raise ValueError(kind)


def noise(seconds):
    return RNG.uniform(-1, 1, int(SR * seconds))


def sweep(f0, f1, seconds, curve="exp"):
    n = int(SR * seconds)
    if curve == "exp":
        return f0 * (f1 / f0) ** np.linspace(0, 1, n)
    return np.linspace(f0, f1, n)


def env(seconds, attack=0.005, decay=None, sustain=1.0, release=0.05, power=1.0):
    """Simple attack / decay / sustain / release envelope."""
    n = int(SR * seconds)
    e = np.ones(n) * sustain
    a = max(1, int(SR * attack))
    e[:a] = np.linspace(0, 1, a)
    if decay is not None:
        d = max(1, int(SR * decay))
        end = min(n, a + d)
        e[a:end] = np.linspace(1, sustain, end - a)
    r = max(1, int(SR * release))
    r = min(r, n)
    e[n - r:] *= np.linspace(1, 0, r)
    return e ** power


def exp_decay(seconds, rate):
    return np.exp(-t_axis(seconds) * rate)


def lowpass(x, cutoff, order=2):
    b, a = butter(order, min(cutoff, SR * 0.45) / (SR / 2), btype="low")
    return lfilter(b, a, x)


def highpass(x, cutoff, order=2):
    b, a = butter(order, cutoff / (SR / 2), btype="high")
    return lfilter(b, a, x)


def bandpass(x, low, high, order=2):
    b, a = butter(order, [low / (SR / 2), high / (SR / 2)], btype="band")
    return lfilter(b, a, x)


def fit(x, n):
    out = np.zeros(n)
    out[: min(n, len(x))] = x[:n]
    return out


def mix(*parts):
    n = max(len(p) for p in parts)
    out = np.zeros(n)
    for p in parts:
        out[: len(p)] += p
    return out


def normalize(x, peak=0.9):
    m = np.max(np.abs(x))
    return x if m == 0 else x / m * peak


def fade(x, fin=0.002, fout=0.01):
    x = x.copy()
    a, b = int(SR * fin), int(SR * fout)
    if a > 0:
        x[:a] *= np.linspace(0, 1, a)
    if b > 0:
        x[-b:] *= np.linspace(1, 0, b)
    return x


def write_wav(path, data, stereo=False):
    data = np.clip(data, -1, 1)
    pcm = (data * 32767).astype(np.int16)
    with wave.open(path, "wb") as w:
        w.setnchannels(2 if stereo else 1)
        w.setsampwidth(2)
        w.setframerate(SR)
        if stereo:
            w.writeframes(pcm.T.reshape(-1).tobytes() if pcm.ndim == 2 else pcm.tobytes())
        else:
            w.writeframes(pcm.tobytes())


def save_sfx(name, data, peak=0.85):
    write_wav(os.path.join(SFX_DIR, name + ".wav"), fade(normalize(data, peak)))
    print("  sfx  ", name)


def note_hz(n):
    """MIDI note number to frequency."""
    return 440.0 * 2 ** ((n - 69) / 12.0)


# ----------------------------------------------------------------- sound effects
def make_sfx():
    os.makedirs(SFX_DIR, exist_ok=True)

    # UI
    d = 0.06
    save_sfx("UIHover", osc("sine", 1800, d) * exp_decay(d, 60) + 0.3 * osc("sine", 3600, d) * exp_decay(d, 90), 0.45)
    d = 0.12
    save_sfx("UIClick", mix(osc("square", sweep(900, 1400, d), d) * exp_decay(d, 35) * 0.4,
                            osc("sine", 2200, d) * exp_decay(d, 50)), 0.6)
    save_sfx("UIBack", osc("tri", sweep(900, 500, d), d) * exp_decay(d, 30), 0.55)

    # Ball hits an enemy (light) - punchy thud + click
    d = 0.18
    thud = osc("sine", sweep(220, 70, d), d) * exp_decay(d, 22)
    click = highpass(noise(d), 2500) * exp_decay(d, 90)
    save_sfx("BallHit", mix(thud, click * 0.6))

    # Heavy hit - bigger, distorted, with crunch
    d = 0.35
    body = np.tanh(3 * osc("sine", sweep(180, 40, d), d)) * exp_decay(d, 9)
    crunch = lowpass(noise(d), 3000) * exp_decay(d, 25)
    save_sfx("BallHitHeavy", mix(body, crunch * 0.7), 0.95)

    # Metal clang (armour / walls)
    d = 0.45
    partials = [523, 1187, 1903, 2711]
    clang = sum(osc("sine", f, d) * exp_decay(d, 6 + i * 4) / (i + 1) for i, f in enumerate(partials))
    save_sfx("Clang", mix(clang, highpass(noise(d), 4000) * exp_decay(d, 60) * 0.4), 0.6)

    # Enemy destroyed - bright shatter
    d = 0.5
    glass = sum(osc("sine", f * RNG.uniform(0.98, 1.02), d) * exp_decay(d, 12 + i * 3)
                for i, f in enumerate([1320, 1760, 2349, 2960, 3520]))
    burst = bandpass(noise(d), 800, 6000) * exp_decay(d, 14)
    drop = osc("square", sweep(600, 80, d), d) * exp_decay(d, 10) * 0.3
    save_sfx("EnemyDie", mix(glass * 0.4, burst, lowpass(drop, 2000)))

    # Explosion - low boom with rumble tail
    d = 1.1
    boom = osc("sine", sweep(110, 30, d), d) * exp_decay(d, 4)
    rumble = lowpass(noise(d), 600) * exp_decay(d, 3.5)
    crack = highpass(noise(d), 1500) * exp_decay(d, 30)
    save_sfx("Explosion", np.tanh(1.8 * mix(boom * 1.2, rumble * 1.5, crack * 0.5)), 0.95)

    # Player hurt - harsh buzz down
    d = 0.3
    hurt = np.tanh(4 * osc("saw", sweep(420, 140, d), d)) * env(d, 0.003, release=0.1)
    save_sfx("PlayerHurt", lowpass(hurt, 3000) + highpass(noise(d), 3000) * exp_decay(d, 40) * 0.3)

    # Life lost - descending tones
    d = 1.0
    seq = np.zeros(int(SR * d))
    for i, n in enumerate([64, 60, 57, 52]):
        part = osc("square", note_hz(n), 0.25) * env(0.25, 0.005, release=0.1) * 0.5
        start = int(SR * i * 0.18)
        seq[start:start + len(part)] += part[: len(seq) - start]
    save_sfx("LifeLost", lowpass(seq, 2500) + osc("sine", sweep(200, 40, d), d) * exp_decay(d, 3) * 0.6)

    # Dash - filtered noise whoosh
    d = 0.28
    wh = noise(d) * env(d, 0.03, release=0.18)
    wh = np.concatenate([lowpass(wh[:len(wh) // 2], 1200), lowpass(wh[len(wh) // 2:], 3500)])
    save_sfx("Dash", mix(wh, osc("sine", sweep(300, 900, d), d) * env(d, 0.02, release=0.15) * 0.3), 0.7)

    # Shard pickup - bright blip
    d = 0.14
    save_sfx("Shard", mix(osc("sine", 1568, d) * exp_decay(d, 30), osc("sine", 2349, d) * exp_decay(d, 25) * 0.6,
                          osc("square", 3136, d) * exp_decay(d, 60) * 0.1), 0.5)

    # Power-up - rising arpeggio
    d = 0.6
    seq = np.zeros(int(SR * d))
    for i, n in enumerate([72, 76, 79, 84, 88]):
        part = osc("square", note_hz(n), 0.18) * exp_decay(0.18, 14) * 0.5
        s = int(SR * i * 0.07)
        seq[s:s + len(part)] += part[: len(seq) - s]
    save_sfx("PowerUp", lowpass(seq, 5000), 0.6)

    # Heal - soft chord swell
    d = 0.6
    chord = sum(osc("sine", note_hz(n), d) for n in [72, 76, 79, 84]) * env(d, 0.05, release=0.3)
    save_sfx("Heal", chord, 0.55)

    # Enemy shot - laser pew
    d = 0.2
    save_sfx("EnemyShoot", lowpass(osc("square", sweep(1400, 300, d), d), 3500) * exp_decay(d, 18), 0.45)

    # Bullet deflected by the ball
    d = 0.25
    save_sfx("Deflect", mix(osc("sine", sweep(800, 2400, d), d) * exp_decay(d, 16),
                            highpass(noise(d), 5000) * exp_decay(d, 50) * 0.3), 0.55)

    # Wave start - rising riser + hit
    d = 1.2
    riser = bandpass(noise(d), 300, 5000) * np.linspace(0, 1, int(SR * d)) ** 2
    tone = osc("saw", sweep(110, 440, d), d) * np.linspace(0, 1, int(SR * d)) ** 2
    hit = np.zeros(int(SR * d))
    save_sfx("WaveStart", mix(riser * 0.5, lowpass(tone, 2500) * 0.4, hit), 0.6)

    # Wave clear - happy major arpeggio
    d = 0.8
    seq = np.zeros(int(SR * d))
    for i, n in enumerate([67, 71, 74, 79]):
        part = osc("tri", note_hz(n), 0.4) * exp_decay(0.4, 7) * 0.6
        s = int(SR * i * 0.09)
        seq[s:s + len(part)] += part[: len(seq) - s]
    save_sfx("WaveClear", seq, 0.65)

    # Combo up - short sparkle
    d = 0.2
    save_sfx("ComboUp", mix(osc("sine", sweep(1200, 2400, d), d) * exp_decay(d, 15),
                            osc("sine", sweep(1800, 3600, d), d) * exp_decay(d, 20) * 0.5), 0.45)

    # Level clear fanfare
    d = 2.0
    seq = np.zeros(int(SR * d))
    for i, (n, dur) in enumerate([(72, 0.15), (76, 0.15), (79, 0.15), (84, 1.2)]):
        part = (osc("saw", note_hz(n), dur + 0.4) + osc("saw", note_hz(n) * 1.005, dur + 0.4)) * env(dur + 0.4, 0.01, release=0.4) * 0.3
        s = int(SR * i * 0.15)
        seq[s:s + len(part)] += part[: len(seq) - s]
    pad = sum(osc("sine", note_hz(n), d) for n in [60, 64, 67]) * env(d, 0.4, release=0.8) * 0.25
    save_sfx("LevelClear", lowpass(seq, 4000) + pad, 0.75)

    # Game over - slow minor descent
    d = 2.2
    seq = np.zeros(int(SR * d))
    for i, n in enumerate([69, 65, 62, 57]):
        part = osc("saw", note_hz(n), 0.7) * env(0.7, 0.02, release=0.4) * 0.35
        s = int(SR * i * 0.38)
        seq[s:s + len(part)] += part[: len(seq) - s]
    save_sfx("GameOver", lowpass(seq, 1800) + osc("sine", 55, d) * env(d, 0.5, release=1.0) * 0.4, 0.75)

    # Star pop on results screen
    d = 0.35
    save_sfx("StarPop", mix(osc("sine", sweep(880, 1760, 0.08), d) * exp_decay(d, 10),
                            osc("tri", 2637, d) * exp_decay(d, 14) * 0.4), 0.6)

    # Boss roar - growling detuned saws
    d = 1.6
    f = sweep(70, 45, d)
    roar = osc("saw", f, d) + osc("saw", f * 1.03, d) + osc("saw", f * 0.5, d)
    roar = lowpass(np.tanh(2 * roar), 900) * env(d, 0.15, release=0.6)
    save_sfx("BossRoar", roar + lowpass(noise(d), 400) * env(d, 0.1, release=0.6) * 0.6, 0.9)

    # Boss shield plate breaks
    d = 0.7
    save_sfx("ShieldBreak", mix(clang * 0.5 if len(clang) else 0, bandpass(noise(d), 1500, 8000) * exp_decay(d, 9),
                                osc("sine", sweep(400, 60, d), d) * exp_decay(d, 6)), 0.85)

    # Bomber fuse beep
    d = 0.08
    save_sfx("FuseBeep", osc("square", 1760, d) * env(d, 0.002, release=0.02), 0.35)

    # Electric hazard zap
    d = 0.4
    zap = np.sign(np.sin(2 * np.pi * np.cumsum(120 + 80 * RNG.standard_normal(int(SR * d))) / SR))
    save_sfx("Zap", lowpass(zap, 4000) * env(d, 0.005, release=0.15) + highpass(noise(d), 4000) * exp_decay(d, 10) * 0.4, 0.5)

    # Countdown tick and "GO"
    d = 0.15
    save_sfx("Tick", osc("sine", 1046, d) * exp_decay(d, 25), 0.5)
    d = 0.5
    save_sfx("Go", (osc("square", 1568, d) + osc("square", 1572, d)) * exp_decay(d, 6) * 0.5, 0.55)

    # Fast ball swing whoosh
    d = 0.3
    save_sfx("Swing", bandpass(noise(d), 600, 2200) * np.sin(np.linspace(0, np.pi, int(SR * d))) ** 2, 0.35)


# ----------------------------------------------------------------- music
def kick(seconds=0.35):
    return osc("sine", sweep(150, 42, seconds), seconds) * exp_decay(seconds, 9) + \
        lowpass(noise(seconds), 800) * exp_decay(seconds, 80) * 0.3


def snare(seconds=0.25):
    return bandpass(noise(seconds), 1200, 7000) * exp_decay(seconds, 18) * 0.7 + \
        osc("tri", 190, seconds) * exp_decay(seconds, 25) * 0.5


def hat(seconds=0.05, open_=False):
    s = 0.25 if open_ else seconds
    return highpass(noise(s), 7000) * exp_decay(s, 12 if open_ else 70) * 0.5


def place(track, sound, at_sec, gain=1.0):
    s = int(SR * at_sec) % len(track)
    end = s + len(sound)
    if end <= len(track):
        track[s:end] += sound * gain
    else:  # wrap the tail around so the loop is seamless
        first = len(track) - s
        track[s:] += sound[:first] * gain
        track[: end - len(track)] += sound[first:] * gain


def synth_note(kind, midi, dur, detune=0.0, cutoff=3000, attack=0.005, release=0.08):
    f = note_hz(midi)
    x = osc(kind, f, dur)
    if detune:
        x = 0.5 * (x + osc(kind, f * (1 + detune), dur, phase=1.3))
    return lowpass(x * env(dur, attack, release=release), cutoff)


def make_track(name, bpm, bars, chords, intensity):
    """
    Build one seamless looping synthwave track.
    chords: list of (root_midi, minor?) one per bar (repeated as needed)
    intensity: 0 = menu (soft), 1 = gameplay, 2 = boss
    """
    beat = 60.0 / bpm
    bar = beat * 4
    total = bar * bars
    n = int(SR * total)
    drums = np.zeros(n)
    bass = np.zeros(n)
    arp = np.zeros(n)
    pad = np.zeros(n)
    lead = np.zeros(n)

    for b in range(bars):
        root, minor = chords[b % len(chords)]
        third = 3 if minor else 4
        t0 = b * bar
        # drums
        for q in range(4):
            if intensity == 0 and q % 2 == 1:
                pass
            else:
                place(drums, kick(), t0 + q * beat, 0.9)
            if intensity >= 1 and q in (1, 3):
                place(drums, snare(), t0 + q * beat, 0.65)
            if intensity == 0 and q == 2 and b % 2 == 1:
                place(drums, snare(), t0 + q * beat, 0.35)
            for e in range(2 if intensity < 2 else 4):
                step = beat / (2 if intensity < 2 else 4)
                place(drums, hat(), t0 + q * beat + e * step + (step / 2 if intensity < 2 else 0), 0.35)
        if b % 4 == 3 and intensity >= 1:
            place(drums, hat(open_=True), t0 + 3.5 * beat, 0.35)

        # bass: eighth notes, octave bounce
        for e in range(8):
            midi = root - 24 + (12 if e % 2 == 1 and intensity >= 1 else 0)
            place(bass, synth_note("saw", midi, beat / 2 * 0.95, detune=0.004, cutoff=500 + 300 * intensity, release=0.03),
                  t0 + e * beat / 2, 0.55)

        # arpeggio: 16ths over the chord tones
        tones = [root, root + third, root + 7, root + 12]
        if intensity >= 1 or b % 2 == 0:
            for s in range(16):
                midi = tones[s % 4] + (12 if (s // 4) % 2 == 1 else 0)
                place(arp, synth_note("square", midi, beat / 4 * 0.8, cutoff=1800 + 600 * intensity, release=0.02),
                      t0 + s * beat / 4, 0.18)

        # pad: whole-bar chord
        chord = sum(synth_note("saw", m, bar, detune=0.006, cutoff=1200, attack=0.25, release=0.3)
                    for m in [root - 12, root - 12 + third, root - 12 + 7])
        place(pad, chord, t0, 0.22)

        # simple lead melody on the busier tracks, 2nd half of the loop
        if intensity >= 1 and b >= bars // 2:
            pattern = [12, 10, 7, 3] if minor else [12, 11, 7, 4]
            for i, step in enumerate(pattern):
                place(lead, synth_note("saw", root + step, beat * 0.9, detune=0.008, cutoff=2600, attack=0.01, release=0.15),
                      t0 + i * beat, 0.16 if intensity == 1 else 0.2)

    # feedback echo on the arp for space (wraps around for a seamless loop)
    delay = int(SR * beat * 0.75)
    echo = arp.copy()
    for k in range(1, 4):
        echo += np.roll(arp, delay * k) * (0.35 ** k)

    music = drums * (0.6 if intensity == 0 else 0.85) + bass + echo + pad + lead
    music = np.tanh(1.2 * music)
    music = normalize(music, 0.8)

    # small stereo width: offset pad/echo a few ms in the right channel
    left = music
    right = np.roll(music, int(SR * 0.006)) * 0.5 + music * 0.5
    stereo = np.vstack([left, right])
    write_wav(os.path.join(MUSIC_DIR, name + ".wav"), stereo, stereo=True)
    print("  music", name, f"{total:.1f}s")


def make_music():
    os.makedirs(MUSIC_DIR, exist_ok=True)
    A, F, C, G, D, E = 57, 53, 60, 55, 62, 64
    # Menu: calm Am - F - C - G
    make_track("Music_Menu", 100, 8, [(A, True), (F, False), (C, False), (G, False)], 0)
    # Gameplay: driving Am - F - G - Em
    make_track("Music_Game", 124, 16, [(A, True), (F, False), (G, False), (E, True)], 1)
    # Boss: tense Dm - Bb - C - A
    make_track("Music_Boss", 138, 16, [(D, True), (58, False), (C, False), (A, False)], 2)


if __name__ == "__main__":
    print("Generating Flailstorm audio...")
    make_sfx()
    make_music()
    print("Done.")
