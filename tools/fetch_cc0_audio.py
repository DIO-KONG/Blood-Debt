#!/usr/bin/env python3
"""
Fetches verified CC0 / Public Domain dark-horror BGM loops and foley SFX from
open GitHub repositories into unity/Assets/_Project/Audio/, removes superseded
synthetic WAVs, and writes AUDIO_CREDITS_CC0.md.
"""

from pathlib import Path
import time
import urllib.parse
import urllib.request
import wave
import numpy as np

REPO_ROOT = Path(__file__).resolve().parent.parent
AUDIO_DIR = REPO_ROOT / "unity" / "Assets" / "_Project" / "Audio"
BGM_DIR = AUDIO_DIR / "BGM"
SFX_DIR = AUDIO_DIR / "SFX"

BGM_ASSETS = [
    (
        "BGM_Hunter_Ambience.wav",
        "jonjonsson/SoundMonster",
        "main",
        "Public domain/bg ambient scary sinister dramatic atmospheric loop.wav",
        "CC0 1.0 / Public Domain",
    ),
    (
        "BGM_Viego_Frenzy.wav",
        "jonjonsson/SoundMonster",
        "main",
        "Public domain/bg music scary dramatic atmospheric ambient loop.wav",
        "CC0 1.0 / Public Domain",
    ),
]

SFX_ASSETS = [
    (
        "sfx_flintlock_cock.ogg",
        "lavenderdotpet/CC0-Public-Domain-Sounds",
        "main",
        "kenney_rpgaudio/Audio/metalLatch.ogg",
        "CC0 1.0 (Kenney RPG Audio)",
    ),
    (
        "sfx_flintlock_blast.ogg",
        "lavenderdotpet/CC0-Public-Domain-Sounds",
        "main",
        "warfork-cc0/sounds/weapons/riotgun_fire_strong.ogg",
        "CC0 1.0 (Warfork CC0)",
    ),
    (
        "sfx_piercing_silver.ogg",
        "lavenderdotpet/CC0-Public-Domain-Sounds",
        "main",
        "warfork-cc0/sounds/weapons/ric1.ogg",
        "CC0 1.0 (Warfork CC0)",
    ),
    (
        "sfx_sword_slash.ogg",
        "lavenderdotpet/CC0-Public-Domain-Sounds",
        "main",
        "warfork-cc0/sounds/weapons/blade_strike1.ogg",
        "CC0 1.0 (Warfork CC0)",
    ),
    (
        "sfx_shield_clang.ogg",
        "lavenderdotpet/CC0-Public-Domain-Sounds",
        "main",
        "100-CC0-wood-metal-SFX/metal_hit_02.ogg",
        "CC0 1.0",
    ),
    (
        "sfx_blood_claw.ogg",
        "lavenderdotpet/CC0-Public-Domain-Sounds",
        "main",
        "80-CC0-RPG-SFX/blade_02.ogg",
        "CC0 1.0",
    ),
    (
        "sfx_bloodwave_cast.ogg",
        "lavenderdotpet/CC0-Public-Domain-Sounds",
        "main",
        "80-CC0-RPG-SFX/spell_fire_03.ogg",
        "CC0 1.0",
    ),
    (
        "sfx_lantern_shatter.ogg",
        "lavenderdotpet/CC0-Public-Domain-Sounds",
        "main",
        "75-cc0-breaking-falling-hit-sfx/bfh1_glass_breaking_02.ogg",
        "CC0 1.0",
    ),
    (
        "sfx_hit_flesh.ogg",
        "lavenderdotpet/CC0-Public-Domain-Sounds",
        "main",
        "warfork-cc0/sounds/weapons/blade_hitflsh2.ogg",
        "CC0 1.0 (Warfork CC0)",
    ),
    (
        "sfx_kill_burst.ogg",
        "lavenderdotpet/CC0-Public-Domain-Sounds",
        "main",
        "40-cc0-water-splash-slime-sfx/splash_04.ogg",
        "CC0 1.0",
    ),
    (
        "sfx_door_breach_slowmo.ogg",
        "Robj1925/free-sfx-library",
        "main",
        "sounds/barty-motion-graphics/impact/fs-177242-cinematic-impact.ogg",
        "CC0 1.0",
    ),
    (
        "sfx_chest_open.ogg",
        "lavenderdotpet/CC0-Public-Domain-Sounds",
        "main",
        "100-CC0-wood-metal-SFX/lock_open_01.ogg",
        "CC0 1.0",
    ),
    (
        "sfx_chest_smash.ogg",
        "lavenderdotpet/CC0-Public-Domain-Sounds",
        "main",
        "75-cc0-breaking-falling-hit-sfx/bfh1_breaking_01.ogg",
        "CC0 1.0",
    ),
    (
        "sfx_altar_rekindle.ogg",
        "lavenderdotpet/CC0-Public-Domain-Sounds",
        "main",
        "100-CC0-SFX/gong_01.ogg",
        "CC0 1.0",
    ),
    (
        "sfx_thunder_distant.ogg",
        "lavenderdotpet/CC0-Public-Domain-Sounds",
        "main",
        "100-cc0-sfx-2/sfx100v2_thunder_01.ogg",
        "CC0 1.0",
    ),
    (
        "sfx_ui_click.ogg",
        "lavenderdotpet/CC0-Public-Domain-Sounds",
        "main",
        "kenney_rpgaudio/Audio/bookPlace1.ogg",
        "CC0 1.0 (Kenney RPG Audio)",
    ),
]

HEARTBEAT_SRC = (
    "lavenderdotpet/CC0-Public-Domain-Sounds",
    "main",
    "BB_2HTC Samples Vol 4/Drums/2022-04-16 Triple-C THICCC - Big Kick.wav",
    "CC0 1.0",
)


def download_bytes(repo: str, branch: str, rel_path: str, retries: int = 3) -> bytes:
    quoted = "/".join(urllib.parse.quote(seg) for seg in rel_path.split("/"))
    url = f"https://raw.githubusercontent.com/{repo}/{branch}/{quoted}"
    last_err = None
    for attempt in range(retries):
        try:
            req = urllib.request.Request(url, headers={"User-Agent": "BloodDebtAudioFetcher/1.0"})
            with urllib.request.urlopen(req, timeout=30) as resp:
                if resp.status != 200:
                    raise RuntimeError(f"HTTP {resp.status} for {url}")
                return resp.read()
        except Exception as exc:
            last_err = exc
            time.sleep(1.0 * (attempt + 1))
    raise RuntimeError(f"Failed downloading {url}: {last_err}")


def lowpass_onepole(sig: np.ndarray, passes: int = 3, alpha: float = 0.14) -> np.ndarray:
    out = sig.copy()
    for _ in range(passes):
        acc = np.empty_like(out)
        val = float(out[0]) if len(out) > 0 else 0.0
        for i in range(len(out)):
            val = val + alpha * (float(out[i]) - val)
            acc[i] = val
        out = acc
    return out


def build_heartbeat_wav_from_kick(raw_wav: bytes, out_path: Path) -> None:
    tmp_path = out_path.with_suffix(".src_tmp.wav")
    tmp_path.write_bytes(raw_wav)
    try:
        with wave.open(str(tmp_path), "rb") as wf:
            n_channels = wf.getnchannels()
            sampwidth = wf.getsampwidth()
            framerate = wf.getframerate()
            frames = wf.readframes(wf.getnframes())
    finally:
        if tmp_path.exists():
            tmp_path.unlink()

    if sampwidth == 2:
        data = np.frombuffer(frames, dtype=np.int16).astype(np.float64) / 32768.0
    elif sampwidth == 3:
        raw_u8 = np.frombuffer(frames, dtype=np.uint8).reshape(-1, 3)
        signed = (
            raw_u8[:, 0].astype(np.int32)
            | (raw_u8[:, 1].astype(np.int32) << 8)
            | (raw_u8[:, 2].astype(np.int32) << 16)
        )
        signed = np.where(signed >= 0x800000, signed - 0x1000000, signed)
        data = signed.astype(np.float64) / 8388608.0
    elif sampwidth == 4:
        data = np.frombuffer(frames, dtype=np.int32).astype(np.float64) / 2147483648.0
    else:
        raise RuntimeError(f"Unsupported sample width {sampwidth} in heartbeat source WAV")

    if n_channels > 1:
        data = data.reshape(-1, n_channels).mean(axis=1)

    target_sr = 44100
    if framerate != target_sr and len(data) > 1:
        new_len = int(round(len(data) * (target_sr / float(framerate))))
        x_old = np.linspace(0.0, 1.0, len(data), endpoint=False)
        x_new = np.linspace(0.0, 1.0, new_len, endpoint=False)
        data = np.interp(x_new, x_old, data)

    # Trim & shape into a warm organic muffled chest thud (0.22s beat kernel)
    beat_len = min(len(data), int(target_sr * 0.22))
    beat = data[:beat_len].copy()
    beat = beat - np.mean(beat)
    beat = lowpass_onepole(beat, passes=3, alpha=0.14)
    t_beat = np.arange(beat_len, dtype=np.float64) / target_sr
    fade_in = np.minimum(1.0, t_beat / 0.004)
    damping = np.exp(-t_beat * 14.0)
    beat = beat * fade_in * damping
    peak = float(np.max(np.abs(beat)))
    if peak > 1e-8:
        beat = beat / peak

    total_len = int(round(target_sr * 0.94))
    out = np.zeros(total_len, dtype=np.float64)

    # First beat ("lub") at t=0.00s
    out[:beat_len] += beat * 1.0
    # Second beat ("dub") at t=0.24s
    s2 = int(round(target_sr * 0.24))
    n2 = min(beat_len, total_len - s2)
    out[s2:s2 + n2] += beat[:n2] * 0.72

    # Smooth boundary micro-fade to avoid loop click
    fade_n = max(1, int(target_sr * 0.006))
    out[:fade_n] *= np.linspace(0.0, 1.0, fade_n)
    out[-fade_n:] *= np.linspace(1.0, 0.0, fade_n)

    out_peak = float(np.max(np.abs(out)))
    if out_peak > 1e-8:
        out = out * ((10.0 ** (-1.5 / 20.0)) / out_peak)

    pcm = np.clip(out * 32767.0, -32768, 32767).astype(np.int16)
    with wave.open(str(out_path), "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(target_sr)
        wf.writeframes(pcm.tobytes())


def remove_superseded_wav(stem: str) -> None:
    for ext in (".wav", ".wav.meta"):
        p = SFX_DIR / f"{stem}{ext}"
        if p.exists():
            p.unlink()


def main() -> None:
    BGM_DIR.mkdir(parents=True, exist_ok=True)
    SFX_DIR.mkdir(parents=True, exist_ok=True)

    credits_lines = [
        "# Blood Debt — CC0 / Public Domain Audio Credits",
        "",
        "All BGM tracks and SFX clips below were sourced under **CC0 1.0 Universal (Public Domain)**.",
        "",
        "## Background Music (`BGM/`)",
        "",
    ]

    for fname, repo, br, rel, lic in BGM_ASSETS:
        data = download_bytes(repo, br, rel)
        dest = BGM_DIR / fname
        dest.write_bytes(data)
        print(f"  [BGM] {fname:28s} {len(data):8d}B <- {repo}/{rel}")
        credits_lines.append(f"- `{fname}`: `{repo}` (`{rel}`) — {lic}")

    credits_lines.extend(["", "## Sound Effects (`SFX/`)", ""])

    for fname, repo, br, rel, lic in SFX_ASSETS:
        stem = Path(fname).stem
        remove_superseded_wav(stem)
        data = download_bytes(repo, br, rel)
        dest = SFX_DIR / fname
        dest.write_bytes(data)
        print(f"  [SFX] {fname:28s} {len(data):8d}B <- {repo}/{rel}")
        credits_lines.append(f"- `{fname}`: `{repo}` (`{rel}`) — {lic}")

    # Heartbeat derived from real CC0 Big Kick WAV sample
    hb_repo, hb_br, hb_rel, hb_lic = HEARTBEAT_SRC
    hb_raw = download_bytes(hb_repo, hb_br, hb_rel)
    hb_dest = SFX_DIR / "sfx_heartbeat_lowhp.wav"
    build_heartbeat_wav_from_kick(hb_raw, hb_dest)
    print(f"  [SFX] {'sfx_heartbeat_lowhp.wav':28s} {hb_dest.stat().st_size:8d}B <- {hb_repo}/{hb_rel} (lub-dub)")
    credits_lines.append(
        f"- `sfx_heartbeat_lowhp.wav`: derived from `{hb_repo}` (`{hb_rel}`, 3-pass lowpass lub-dub loop) — {hb_lic}"
    )

    # Also clean stale .ogg/.meta duplicates if wav replaced, or vice versa
    expected_stems = {Path(x[0]).stem: Path(x[0]).name for x in SFX_ASSETS}
    expected_stems["sfx_heartbeat_lowhp"] = "sfx_heartbeat_lowhp.wav"
    for f in SFX_DIR.iterdir():
        if f.name.endswith(".meta"):
            asset_name = f.name[:-5]
            if not (SFX_DIR / asset_name).exists():
                f.unlink()
        elif f.suffix in (".wav", ".ogg"):
            if f.stem in expected_stems and f.name != expected_stems[f.stem]:
                f.unlink()

    credits_path = AUDIO_DIR / "AUDIO_CREDITS_CC0.md"
    credits_path.write_text("\n".join(credits_lines) + "\n", encoding="utf-8")
    print(f"[fetch_cc0_audio] Downloaded 2 BGM + 17 SFX into {AUDIO_DIR}")


if __name__ == "__main__":
    main()
