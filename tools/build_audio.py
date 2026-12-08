#!/usr/bin/env python3
"""
Procedural Dark Medieval / Black-Powder Audio Synthesizer (44100 Hz, 16-bit PCM WAV) for Blood Debt (M4).
Generates 2 harmonically-locked seamless BGM loops (Mordecai Ambience vs Viego Frenzy)
and 17 punchy dark-combat / UI SFX clips directly into unity/Assets/_Project/Audio/.
"""

from pathlib import Path
import wave
import numpy as np

SAMPLE_RATE = 44100
REPO_ROOT = Path(__file__).resolve().parent.parent
AUDIO_DIR = REPO_ROOT / "unity" / "Assets" / "_Project" / "Audio"
BGM_DIR = AUDIO_DIR / "BGM"
SFX_DIR = AUDIO_DIR / "SFX"


def save_wav_mono(path: Path, samples: np.ndarray, peak_db: float = -1.5, fade_ms: float = 4.0) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    x = np.asarray(samples, dtype=np.float64)
    # Remove DC offset
    x = x - np.mean(x)

    # Apply subtle micro-fade to avoid boundary clicks
    fade_n = max(1, int(SAMPLE_RATE * (fade_ms / 1000.0)))
    if len(x) > fade_n * 2:
        env = np.ones_like(x)
        env[:fade_n] = np.linspace(0.0, 1.0, fade_n)
        env[-fade_n:] = np.linspace(1.0, 0.0, fade_n)
        x = x * env

    peak = float(np.max(np.abs(x)))
    if peak > 1e-8:
        target = 10.0 ** (peak_db / 20.0)
        x = x * (target / peak)

    pcm = np.clip(x * 32767.0, -32768, 32767).astype(np.int16)
    with wave.open(str(path), "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SAMPLE_RATE)
        wf.writeframes(pcm.tobytes())


def save_wav_stereo_loop(path: Path, left: np.ndarray, right: np.ndarray, peak_db: float = -3.0) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    l = np.asarray(left, dtype=np.float64)
    r = np.asarray(right, dtype=np.float64)

    # Smooth 40ms loop crossfade so seam is sample-accurate clickless
    fade_n = int(SAMPLE_RATE * 0.04)
    w = np.linspace(0.0, 1.0, fade_n)
    l[:fade_n] = l[:fade_n] * w + l[-fade_n:] * (1.0 - w)
    l[-fade_n:] = l[-fade_n:] * (1.0 - w) + l[:fade_n] * w
    r[:fade_n] = r[:fade_n] * w + r[-fade_n:] * (1.0 - w)
    r[-fade_n:] = r[-fade_n:] * (1.0 - w) + r[:fade_n] * w

    peak = max(float(np.max(np.abs(l))), float(np.max(np.abs(r))))
    if peak > 1e-8:
        target = 10.0 ** (peak_db / 20.0)
        l = l * (target / peak)
        r = r * (target / peak)

    stereo = np.empty(len(l) * 2, dtype=np.int16)
    stereo[0::2] = np.clip(l * 32767.0, -32768, 32767).astype(np.int16)
    stereo[1::2] = np.clip(r * 32767.0, -32768, 32767).astype(np.int16)
    with wave.open(str(path), "wb") as wf:
        wf.setnchannels(2)
        wf.setsampwidth(2)
        wf.setframerate(SAMPLE_RATE)
        wf.writeframes(stereo.tobytes())


def lowpass_simple(sig: np.ndarray, passes: int = 2, alpha: float = 0.22) -> np.ndarray:
    out = sig.copy()
    for _ in range(passes):
        acc = np.empty_like(out)
        val = out[0]
        for i in range(len(out)):
            val = val + alpha * (out[i] - val)
            acc[i] = val
        out = acc
    return out


def gen_bgm_hunter() -> tuple[np.ndarray, np.ndarray]:
    dur = 16.0
    n = int(SAMPLE_RATE * dur)
    t = np.arange(n, dtype=np.float64) / SAMPLE_RATE
    rng = np.random.default_rng(11)

    # D minor brooding cello drone (D2=73.42, A2=110, F3=174.61) - exact integer harmonic multiples of 1/16Hz for clean loop!
    f_d2 = round(73.416 * 16.0) / 16.0
    f_a2 = round(110.0 * 16.0) / 16.0
    f_f3 = round(174.614 * 16.0) / 16.0

    vibrato = 0.0025 * np.sin(2.0 * np.pi * (4.0 / 16.0) * t * 12.0)
    cello = (
        0.55 * np.sin(2.0 * np.pi * f_d2 * t + vibrato)
        + 0.25 * np.sin(2.0 * np.pi * f_d2 * 2.0 * t)
        + 0.12 * np.sin(2.0 * np.pi * f_d2 * 3.0 * t)
        + 0.28 * np.sin(2.0 * np.pi * f_a2 * t)
        + 0.16 * np.sin(2.0 * np.pi * f_f3 * t) * (0.5 + 0.5 * np.sin(2.0 * np.pi * (2.0 / 16.0) * t))
    )

    # Rainy night wind noise bed
    wind_raw = rng.normal(0.0, 1.0, n)
    wind = lowpass_simple(wind_raw, passes=4, alpha=0.05) * (0.28 + 0.14 * np.sin(2.0 * np.pi * (3.0 / 16.0) * t))

    # Sparse solemn watchtower bell chimes at t = 0.5, 4.5, 8.5, 12.5
    bells = np.zeros(n)
    bell_freqs = [round(293.66 * 16) / 16, round(349.23 * 16) / 16, round(329.63 * 16) / 16, round(261.63 * 16) / 16]
    for idx, bt in enumerate((0.5, 4.5, 8.5, 12.5)):
        s0 = int(bt * SAMPLE_RATE)
        length = int(3.2 * SAMPLE_RATE)
        lt = np.arange(length) / SAMPLE_RATE
        f0 = bell_freqs[idx]
        hit = (
            np.sin(2.0 * np.pi * f0 * lt)
            + 0.45 * np.sin(2.0 * np.pi * f0 * 2.0 * lt)
            + 0.25 * np.sin(2.0 * np.pi * f0 * 2.756 * lt)
        ) * np.exp(-lt * 1.45) * 0.22
        bells[s0:s0 + length] += hit

    # Subtle solemn 75 BPM pulse
    beat_period = 0.80
    pulse = np.zeros(n)
    for b in range(20):
        s0 = int(b * beat_period * SAMPLE_RATE)
        ln = int(0.18 * SAMPLE_RATE)
        lt = np.arange(ln) / SAMPLE_RATE
        pulse[s0:s0 + ln] += np.sin(2.0 * np.pi * 54.0 * lt) * np.exp(-lt * 18.0) * (0.26 if b % 2 == 0 else 0.14)

    left = cello * 0.48 + wind * 0.55 + bells * 0.90 + pulse * 0.55
    right = cello * 0.48 + np.roll(wind, 800) * 0.55 + np.roll(bells, 140) * 0.85 + pulse * 0.55
    return left, right


def gen_bgm_viego() -> tuple[np.ndarray, np.ndarray]:
    dur = 16.0
    n = int(SAMPLE_RATE * dur)
    t = np.arange(n, dtype=np.float64) / SAMPLE_RATE
    rng = np.random.default_rng(22)

    # Gothic driving D-minor organ arpeggio at 150 BPM (eighth note = 0.20s -> 80 notes in 16s)
    pattern = [146.83, 220.0, 293.66, 349.23, 329.63, 293.66, 220.0, 261.63]  # D3 A3 D4 F4 E4 D4 A3 C4
    organ = np.zeros(n)
    step_s = 0.20
    step_n = int(step_s * SAMPLE_RATE)
    for idx in range(80):
        f0 = pattern[idx % len(pattern)]
        if (idx // 16) == 2:
            f0 *= 1.1892  # Minor third tension bar (F)
        elif (idx // 16) == 3:
            f0 *= 1.1225  # Second bar (E dim feel)
        s0 = idx * step_n
        s1 = min(n, s0 + step_n)
        lt = np.arange(s1 - s0) / SAMPLE_RATE
        env = np.minimum(1.0, lt / 0.008) * np.exp(-lt * 6.5)
        voice = (
            np.sin(2.0 * np.pi * f0 * lt)
            + 0.6 * np.sin(2.0 * np.pi * f0 * 2.0 * lt)
            + 0.35 * np.sin(2.0 * np.pi * f0 * 3.0 * lt)
            + 0.25 * np.sin(2.0 * np.pi * f0 * 4.0 * lt)
        )
        organ[s0:s1] += np.tanh(voice * 1.4) * env * 0.32

    # Aggressive distorted sub-bass & industrial kick/snare every 0.40s (150 BPM quarter)
    drums = np.zeros(n)
    bass_line = np.tanh(
        1.9 * (np.sin(2.0 * np.pi * 73.416 * t) + 0.5 * np.sin(2.0 * np.pi * 146.83 * t))
    ) * (0.28 + 0.22 * np.sin(2.0 * np.pi * 2.5 * t))

    for b in range(40):
        s0 = int(b * 0.40 * SAMPLE_RATE)
        ln = int(0.16 * SAMPLE_RATE)
        lt = np.arange(ln) / SAMPLE_RATE
        f_sweep = 130.0 * np.exp(-lt * 22.0) + 46.0
        kick = np.sin(2.0 * np.pi * f_sweep * lt) * np.exp(-lt * 16.0) * 0.65
        drums[s0:min(n, s0 + ln)] += kick[:min(ln, n - s0)]
        if b % 2 == 1:
            sn_ln = int(0.14 * SAMPLE_RATE)
            slt = np.arange(sn_ln) / SAMPLE_RATE
            snare = (
                rng.normal(0.0, 1.0, sn_ln) * np.exp(-slt * 22.0) * 0.42
                + np.sin(2.0 * np.pi * 210.0 * slt) * np.exp(-slt * 28.0) * 0.28
            )
            drums[s0:min(n, s0 + sn_ln)] += snare[:min(sn_ln, n - s0)]

    mix_l = organ + bass_line + drums
    mix_r = np.roll(organ, 110) * 0.96 + bass_line + np.roll(drums, 25)
    return mix_l, mix_r


def build_all_sfx() -> dict[str, np.ndarray]:
    rng = np.random.default_rng(999)
    sfx: dict[str, np.ndarray] = {}

    # 1. Flintlock cock click (0.22s)
    t = np.linspace(0, 0.22, int(SAMPLE_RATE * 0.22), endpoint=False)
    click1 = (rng.normal(0, 1, len(t)) * 0.5 + np.sin(2 * np.pi * 2600 * t) * 0.7) * np.exp(-t * 95)
    t2 = np.maximum(0.0, t - 0.085)
    click2 = np.where(t >= 0.085, (rng.normal(0, 1, len(t)) * 0.4 + np.sin(2 * np.pi * 3400 * t2) * 0.8) * np.exp(-t2 * 85), 0.0)
    sfx["sfx_flintlock_cock"] = click1 + click2

    # 2. Flintlock black-powder blast (0.48s)
    t = np.linspace(0, 0.48, int(SAMPLE_RATE * 0.48), endpoint=False)
    noise = rng.normal(0, 1, len(t))
    boom = np.sin(2 * np.pi * (160 * np.exp(-t * 16) + 48) * t) * np.exp(-t * 9.5)
    crack = lowpass_simple(noise, 1, 0.45) * np.exp(-t * 11.5)
    tail = lowpass_simple(noise, 3, 0.12) * np.exp(-t * 4.5) * 0.55
    sfx["sfx_flintlock_blast"] = np.tanh(1.8 * (boom * 0.9 + crack * 0.85 + tail))

    # 3. Piercing silver whistle + crystal chime (0.45s)
    t = np.linspace(0, 0.45, int(SAMPLE_RATE * 0.45), endpoint=False)
    whistle = np.sin(2 * np.pi * (3200 * np.exp(-t * 3.8) + 980) * t) * np.exp(-t * 9.0) * 0.5
    ring = (np.sin(2 * np.pi * 1760 * t) + 0.5 * np.sin(2 * np.pi * 2637 * t)) * np.exp(-t * 7.0) * 0.45
    transient = rng.normal(0, 1, len(t)) * np.exp(-t * 45) * 0.5
    sfx["sfx_piercing_silver"] = whistle + ring + transient

    # 4. Sword slash metallic whoosh (0.20s)
    t = np.linspace(0, 0.20, int(SAMPLE_RATE * 0.20), endpoint=False)
    whoosh = lowpass_simple(rng.normal(0, 1, len(t)), 2, 0.32) * np.sin(np.pi * (t / 0.20)) ** 0.7
    edge = np.sin(2 * np.pi * (950 + 420 * np.exp(-t * 12)) * t) * np.exp(-t * 16) * 0.28
    sfx["sfx_sword_slash"] = whoosh + edge

    # 5. Shield clang metallic deflection (0.28s)
    t = np.linspace(0, 0.28, int(SAMPLE_RATE * 0.28), endpoint=False)
    modes = (
        np.sin(2 * np.pi * 1180 * t) * 0.6
        + np.sin(2 * np.pi * 1890 * t) * 0.5
        + np.sin(2 * np.pi * 3140 * t) * 0.4
    ) * np.exp(-t * 12.5)
    hit_spike = rng.normal(0, 1, len(t)) * np.exp(-t * 80) * 0.65
    sfx["sfx_shield_clang"] = modes + hit_spike

    # 6. Viego blood claw high-frequency tear (0.22s)
    t = np.linspace(0, 0.22, int(SAMPLE_RATE * 0.22), endpoint=False)
    sweep = np.sin(2 * np.pi * (2400 * np.exp(-t * 8.0) + 420) * t) * 0.45
    rip = lowpass_simple(rng.normal(0, 1, len(t)), 1, 0.55) * np.exp(-t * 14.0) * 0.8
    sfx["sfx_blood_claw"] = np.tanh(1.6 * (sweep * np.exp(-t * 12) + rip))

    # 7. Boiling bloodwave cast (0.34s)
    t = np.linspace(0, 0.34, int(SAMPLE_RATE * 0.34), endpoint=False)
    boil = np.sin(2 * np.pi * (520 * np.exp(-t * 5.0) + 180) * t) * np.exp(-t * 7.0)
    hiss = lowpass_simple(rng.normal(0, 1, len(t)), 2, 0.28) * np.sin(np.pi * (t / 0.34)) ** 0.6
    sfx["sfx_bloodwave_cast"] = boil * 0.65 + hiss * 0.55

    # 8. Hit flesh thud (0.18s)
    t = np.linspace(0, 0.18, int(SAMPLE_RATE * 0.18), endpoint=False)
    thud = np.sin(2 * np.pi * (170 * np.exp(-t * 28) + 52) * t) * np.exp(-t * 22)
    slap = lowpass_simple(rng.normal(0, 1, len(t)), 1, 0.35) * np.exp(-t * 45) * 0.55
    sfx["sfx_hit_flesh"] = np.tanh(1.5 * (thud + slap))

    # 9. Kill burst (0.32s)
    t = np.linspace(0, 0.32, int(SAMPLE_RATE * 0.32), endpoint=False)
    burst = lowpass_simple(rng.normal(0, 1, len(t)), 1, 0.40) * np.exp(-t * 12)
    low_drop = np.sin(2 * np.pi * (220 * np.exp(-t * 11) + 55) * t) * np.exp(-t * 10)
    sfx["sfx_kill_burst"] = np.tanh(1.6 * (burst * 0.65 + low_drop * 0.75))

    # 10. Lantern glass shatter + blood-fire roar (0.65s)
    t = np.linspace(0, 0.65, int(SAMPLE_RATE * 0.65), endpoint=False)
    shards = np.zeros_like(t)
    for k, dt in enumerate((0.0, 0.028, 0.065, 0.11, 0.17)):
        mt = np.maximum(0.0, t - dt)
        f_sh = 2800 + k * 740
        shards += np.where(t >= dt, np.sin(2 * np.pi * f_sh * mt) * np.exp(-mt * 26) * 0.32, 0.0)
    glass_noise = rng.normal(0, 1, len(t)) * np.exp(-t * 18) * 0.55
    flame_roar = lowpass_simple(rng.normal(0, 1, len(t)), 3, 0.15) * np.exp(-t * 4.2) * 1.15
    sub_boom = np.sin(2 * np.pi * (140 * np.exp(-t * 8.0) + 48) * t) * np.exp(-t * 6.0) * 0.85
    sfx["sfx_lantern_shatter"] = np.tanh(1.4 * (shards + glass_noise + flame_roar + sub_boom))

    # 11. Door breach crack + time-slow sub-bass drop (0.85s)
    t = np.linspace(0, 0.85, int(SAMPLE_RATE * 0.85), endpoint=False)
    timber = (lowpass_simple(rng.normal(0, 1, len(t)), 1, 0.48) * np.exp(-t * 24)
              + np.sin(2 * np.pi * 240 * np.exp(-t * 18) * t) * np.exp(-t * 18))
    bass_drop = np.sin(2 * np.pi * (125 * np.exp(-t * 3.8) + 34) * t) * np.exp(-t * 2.6) * 1.1
    whoosh_slow = lowpass_simple(rng.normal(0, 1, len(t)), 4, 0.07) * np.sin(np.pi * (t / 0.85)) ** 0.7 * 0.7
    sfx["sfx_door_breach_slowmo"] = np.tanh(1.5 * (timber * 0.8 + bass_drop + whoosh_slow))

    # 12. Chest open (0.40s)
    t = np.linspace(0, 0.40, int(SAMPLE_RATE * 0.40), endpoint=False)
    latch = rng.normal(0, 1, len(t)) * np.exp(-t * 70) * 0.35
    chime = (
        np.sin(2 * np.pi * 587.33 * t) * np.exp(-t * 6.5) * 0.45
        + np.where(t >= 0.07, np.sin(2 * np.pi * 880.0 * np.maximum(0.0, t - 0.07)) * np.exp(-np.maximum(0.0, t - 0.07) * 6.0) * 0.45, 0.0)
    )
    sfx["sfx_chest_open"] = latch + chime

    # 13. Chest smash (0.35s)
    t = np.linspace(0, 0.35, int(SAMPLE_RATE * 0.35), endpoint=False)
    crunch = lowpass_simple(rng.normal(0, 1, len(t)), 1, 0.42) * np.exp(-t * 13)
    splinter = np.sin(2 * np.pi * 320 * np.exp(-t * 16) * t) * np.exp(-t * 16) * 0.7
    sfx["sfx_chest_smash"] = np.tanh(1.5 * (crunch + splinter))

    # 14. Altar rekindle sanctuary chord (0.75s)
    t = np.linspace(0, 0.75, int(SAMPLE_RATE * 0.75), endpoint=False)
    ignite = lowpass_simple(rng.normal(0, 1, len(t)), 2, 0.18) * np.exp(-t * 5.0) * 0.65
    chord = (
        np.sin(2 * np.pi * 293.66 * t) * 0.40
        + np.sin(2 * np.pi * 440.0 * t) * 0.35
        + np.sin(2 * np.pi * 587.33 * t) * 0.30
    ) * (1.0 - np.exp(-t * 25)) * np.exp(-t * 2.5)
    sfx["sfx_altar_rekindle"] = ignite + chord

    # 15. Distant thunder rumble (1.20s)
    t = np.linspace(0, 1.20, int(SAMPLE_RATE * 1.20), endpoint=False)
    rumble = lowpass_simple(rng.normal(0, 1, len(t)), 5, 0.05) * (1.0 - np.exp(-t * 18)) * np.exp(-t * 2.2)
    snap = lowpass_simple(rng.normal(0, 1, len(t)), 1, 0.30) * np.exp(-t * 24) * 0.45
    sfx["sfx_thunder_distant"] = np.tanh(1.4 * (rumble * 1.4 + snap))

    # 16. Low-HP heartbeat double-thump loop (0.90s)
    t = np.linspace(0, 0.90, int(SAMPLE_RATE * 0.90), endpoint=False)
    lub = np.sin(2 * np.pi * (82 * np.exp(-t * 18) + 38) * t) * np.exp(-t * 19)
    dt2 = np.maximum(0.0, t - 0.22)
    dub = np.where(t >= 0.22, np.sin(2 * np.pi * (74 * np.exp(-dt2 * 20) + 36) * dt2) * np.exp(-dt2 * 22) * 0.78, 0.0)
    sfx["sfx_heartbeat_lowhp"] = lub + dub

    # 17. UI click (0.10s)
    t = np.linspace(0, 0.10, int(SAMPLE_RATE * 0.10), endpoint=False)
    sfx["sfx_ui_click"] = (np.sin(2 * np.pi * 1350 * t) + 0.4 * np.sin(2 * np.pi * 2400 * t)) * np.exp(-t * 65)

    return sfx


def main() -> None:
    l_h, r_h = gen_bgm_hunter()
    save_wav_stereo_loop(BGM_DIR / "BGM_Hunter_Ambience.wav", l_h, r_h, peak_db=-4.0)

    l_v, r_v = gen_bgm_viego()
    save_wav_stereo_loop(BGM_DIR / "BGM_Viego_Frenzy.wav", l_v, r_v, peak_db=-3.5)

    sfx_map = build_all_sfx()
    for name, data in sfx_map.items():
        save_wav_mono(SFX_DIR / f"{name}.wav", data, peak_db=-1.5)

    print(f"[build_audio] Generated 2 BGM loops + {len(sfx_map)} SFX WAVs -> {AUDIO_DIR}")


if __name__ == "__main__":
    main()
