#!/usr/bin/env python3
"""
Procedural HD Pixel VFX Strip Generator (PPU=64, FilterMode.Point) for Blood Debt (M4).
Generates dual-palette hard-quantized pixel art VFX strips and vfx_manifest.json directly into
unity/Assets/_Project/Art/VFX/.
"""

import json
import math
from pathlib import Path
import numpy as np
from PIL import Image

REPO_ROOT = Path(__file__).resolve().parent.parent
OUT_DIR = REPO_ROOT / "unity" / "Assets" / "_Project" / "Art" / "VFX"

# Dual-palette contract (GDD Vol.4 §5.1)
BP_CORE = (255, 252, 245, 255)
BP_AMBER = (255, 184, 72, 255)
BP_ORANGE = (232, 98, 36, 255)
BP_SMOKE = (118, 126, 140, 255)
BP_SMOKE_DARK = (72, 78, 90, 255)
BP_SMOKE_LIGHT = (168, 176, 190, 255)

SILVER_CORE = (245, 252, 255, 255)
SILVER_MID = (182, 226, 255, 255)
SILVER_DEEP = (104, 148, 196, 255)

BLOOD_CORE = (255, 224, 232, 255)
BLOOD_NEON = (236, 28, 58, 255)
BLOOD_MID = (168, 14, 36, 255)
BLOOD_DARK = (58, 8, 24, 255)


def make_grid(w: int, h: int) -> np.ndarray:
    return np.zeros((h, w, 4), dtype=np.uint8)


def put_px(buf: np.ndarray, x: int, y: int, col: tuple[int, int, int, int]) -> None:
    h, w, _ = buf.shape
    if 0 <= x < w and 0 <= y < h:
        # Preserve higher priority bright pixels when compositing
        if buf[y, x, 3] == 0 or sum(col[:3]) >= sum(int(c) for c in buf[y, x, :3]) * 0.7:
            buf[y, x] = col


def draw_disk(buf: np.ndarray, cx: float, cy: float, r: float, col: tuple[int, int, int, int], dither: bool = False) -> None:
    h, w, _ = buf.shape
    x0 = max(0, int(math.floor(cx - r - 1)))
    x1 = min(w - 1, int(math.ceil(cx + r + 1)))
    y0 = max(0, int(math.floor(cy - r - 1)))
    y1 = min(h - 1, int(math.ceil(cy + r + 1)))
    r2 = r * r
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            dx = x + 0.5 - cx
            dy = y + 0.5 - cy
            d2 = dx * dx + dy * dy
            if d2 <= r2:
                if dither and d2 > r2 * 0.55 and ((x + y) & 1) == 1:
                    continue
                put_px(buf, x, y, col)


def draw_thick_line(buf: np.ndarray, x0: float, y0: float, x1: float, y1: float, radius: float, col: tuple[int, int, int, int]) -> None:
    steps = max(4, int(math.hypot(x1 - x0, y1 - y0) * 1.5))
    for s in range(steps + 1):
        t = s / steps
        px = x0 + (x1 - x0) * t
        py = y0 + (y1 - y0) * t
        if radius <= 0.6:
            put_px(buf, int(round(px)), int(round(py)), col)
        else:
            draw_disk(buf, px, py, radius, col)


def build_muzzle_flash() -> tuple[Image.Image, dict]:
    cw, ch, frames = 96, 64, 6
    sheet = make_grid(cw * frames, ch)
    ox = int(cw * 0.15)
    oy = ch // 2
    rng = np.random.default_rng(101)

    for f in range(frames):
        cell = make_grid(cw, ch)
        t = f / (frames - 1)
        cone_len = (1.0 - t * 0.65) * 68 + 10
        spread = (0.35 + t * 0.25) * 24

        # Jagged star spikes
        for spike_idx in range(7):
            ang = -0.58 + spike_idx * (1.16 / 6.0) + (0.06 if spike_idx % 2 else -0.04)
            s_len = cone_len * (1.05 if spike_idx == 3 else (0.72 if spike_idx % 2 == 0 else 0.52))
            ex = ox + math.cos(ang) * s_len
            ey = oy + math.sin(ang) * s_len
            if f < 4:
                draw_thick_line(cell, ox, oy, ex, ey, max(0.8, 3.2 * (1.0 - t)), BP_ORANGE)
            if f < 3:
                draw_thick_line(cell, ox, oy, ox + math.cos(ang) * s_len * 0.68, oy + math.sin(ang) * s_len * 0.68, max(0.6, 2.2 * (1.0 - t)), BP_AMBER)
            if f < 2:
                draw_thick_line(cell, ox, oy, ox + math.cos(ang) * s_len * 0.36, oy + math.sin(ang) * s_len * 0.36, 1.4, BP_CORE)

        # Flying ember pixels
        ember_count = 14 - f * 2
        for _ in range(max(3, ember_count)):
            ex = int(ox + rng.uniform(8, 80) * (0.4 + 0.6 * t))
            ey = int(oy + rng.uniform(-spread, spread))
            col = BP_CORE if f == 0 else (BP_AMBER if rng.random() > 0.45 else BP_ORANGE)
            put_px(cell, ex, ey, col)
            if rng.random() > 0.5:
                put_px(cell, ex + 1, ey, col)

        sheet[:, f * cw:(f + 1) * cw] = cell

    return Image.fromarray(sheet, "RGBA"), {
        "file": "vfx_muzzle_flash.png",
        "cols": frames, "rows": 1, "cell_w": cw, "cell_h": ch,
        "pivot": [0.15, 0.5], "prefix": "vfx_muzzle_flash",
    }


def build_gunsmoke_puff() -> tuple[Image.Image, dict]:
    cw, ch, frames = 96, 64, 6
    sheet = make_grid(cw * frames, ch)
    ox = int(cw * 0.20)
    oy = ch // 2
    rng = np.random.default_rng(202)

    blobs = [(0, 0, 9), (12, -5, 10), (20, 4, 11), (32, -2, 8), (44, 2, 6)]
    for f in range(frames):
        cell = make_grid(cw, ch)
        t = f / (frames - 1)
        for bx, by, br in blobs:
            cx = ox + bx * (0.35 + 1.05 * t)
            cy = oy + by * (0.4 + 0.9 * t) - t * 6
            r = br * (0.55 + 0.85 * t) * (1.0 if f < 4 else 0.72)
            col = BP_SMOKE_LIGHT if f <= 1 else (BP_SMOKE if f <= 3 else BP_SMOKE_DARK)
            draw_disk(cell, cx, cy, r, col, dither=(f >= 2))
            if f == 0:
                draw_disk(cell, cx - 2, cy, r * 0.45, BP_AMBER, dither=True)
        for _ in range(10):
            px = int(ox + rng.uniform(4, 72) * (0.3 + 0.8 * t))
            py = int(oy + rng.uniform(-16, 16))
            put_px(cell, px, py, BP_SMOKE_DARK if f >= 3 else BP_SMOKE)
        sheet[:, f * cw:(f + 1) * cw] = cell

    return Image.fromarray(sheet, "RGBA"), {
        "file": "vfx_gunsmoke_puff.png",
        "cols": frames, "rows": 1, "cell_w": cw, "cell_h": ch,
        "pivot": [0.20, 0.5], "prefix": "vfx_gunsmoke_puff",
    }


def build_sword_slash() -> tuple[Image.Image, dict]:
    cw, ch, frames = 128, 96, 5
    sheet = make_grid(cw * frames, ch)
    cx = cw * 0.32
    cy = ch * 0.50

    for f in range(frames):
        cell = make_grid(cw, ch)
        t = f / (frames - 1)
        start_deg = -78 + t * 42
        end_deg = 74 + t * 18
        r_outer = 48 + t * 14
        thickness = max(2.0, 14.0 * (1.0 - t * 0.78))

        steps = 120
        for s in range(steps + 1):
            u = s / steps
            ang = math.radians(start_deg + (end_deg - start_deg) * u)
            # Taper at ends
            taper = math.sin(u * math.pi) ** 0.75
            local_thick = thickness * taper
            if local_thick < 0.7:
                continue
            rx = math.cos(ang) * r_outer * 1.15
            ry = math.sin(ang) * r_outer * 0.76
            px = cx + rx
            py = cy + ry
            # Outer silver edge, mid blue-silver, bright tip core
            draw_disk(cell, px, py, local_thick * 0.5, SILVER_DEEP, dither=(f >= 3))
            if local_thick > 2.2:
                draw_disk(cell, px + math.cos(ang) * 1.5, py + math.sin(ang) * 1.5, local_thick * 0.33, SILVER_MID)
            if f <= 2 and u > 0.25 and u < 0.92 and local_thick > 3.2:
                draw_disk(cell, px + math.cos(ang) * 2.5, py + math.sin(ang) * 2.5, local_thick * 0.18, SILVER_CORE)

        # Glint sparks along outer tip
        for k in range(4 - min(3, f)):
            ang = math.radians(start_deg + (end_deg - start_deg) * (0.4 + k * 0.16))
            gx = int(cx + math.cos(ang) * (r_outer * 1.18 + 4 + f * 3))
            gy = int(cy + math.sin(ang) * (r_outer * 0.78))
            put_px(cell, gx, gy, SILVER_CORE)
            put_px(cell, gx + 1, gy, SILVER_MID)

        sheet[:, f * cw:(f + 1) * cw] = cell

    return Image.fromarray(sheet, "RGBA"), {
        "file": "vfx_sword_slash.png",
        "cols": frames, "rows": 1, "cell_w": cw, "cell_h": ch,
        "pivot": [0.35, 0.5], "prefix": "vfx_sword_slash",
    }


def build_blood_claw() -> tuple[Image.Image, dict]:
    cw, ch, frames = 160, 112, 5
    sheet = make_grid(cw * frames, ch)
    cx = cw * 0.30
    cy = ch * 0.50
    rng = np.random.default_rng(303)

    for f in range(frames):
        cell = make_grid(cw, ch)
        t = f / (frames - 1)
        for claw_idx, y_off in enumerate((-20, 0, 20)):
            start_deg = -68 + t * 35 + claw_idx * 4
            end_deg = 62 + t * 22 - claw_idx * 3
            r_outer = (56 + (2 if claw_idx == 1 else -4)) + t * 16
            base_thick = (11.0 if claw_idx == 1 else 8.0) * (1.0 - t * 0.72)
            for s in range(110):
                u = s / 109.0
                ang = math.radians(start_deg + (end_deg - start_deg) * u)
                taper = math.sin(u * math.pi) ** 0.7
                lt = base_thick * taper
                if lt < 0.7:
                    continue
                px = cx + math.cos(ang) * r_outer * 1.25
                py = cy + y_off * 0.55 + math.sin(ang) * r_outer * 0.68
                draw_disk(cell, px, py, lt * 0.52, BLOOD_DARK if f >= 3 else BLOOD_MID, dither=(f >= 3))
                if lt > 1.8 and f <= 3:
                    draw_disk(cell, px + math.cos(ang) * 1.5, py + math.sin(ang) * 1.5, lt * 0.34, BLOOD_NEON)
                if lt > 3.0 and f <= 1:
                    draw_disk(cell, px + math.cos(ang) * 2.5, py + math.sin(ang) * 2.5, lt * 0.18, BLOOD_CORE)

        # Blood droplets flung off edge
        for _ in range(12 - f * 2):
            ang = math.radians(rng.uniform(-65, 65))
            dist = rng.uniform(45, 78) + f * 6
            dx = int(cx + math.cos(ang) * dist * 1.2)
            dy = int(cy + math.sin(ang) * dist * 0.7)
            col = BLOOD_NEON if f <= 2 else BLOOD_MID
            put_px(cell, dx, dy, col)
            put_px(cell, dx + 1, dy, col)

        sheet[:, f * cw:(f + 1) * cw] = cell

    return Image.fromarray(sheet, "RGBA"), {
        "file": "vfx_blood_claw.png",
        "cols": frames, "rows": 1, "cell_w": cw, "cell_h": ch,
        "pivot": [0.35, 0.5], "prefix": "vfx_blood_claw",
    }


def build_shatter_ring() -> tuple[Image.Image, dict]:
    cw, ch, frames = 192, 128, 7
    sheet = make_grid(cw * frames, ch)
    cx, cy = cw // 2, ch // 2
    rng = np.random.default_rng(404)
    shard_angles = [rng.uniform(0, 2 * math.pi) for _ in range(18)]

    for f in range(frames):
        cell = make_grid(cw, ch)
        t = f / (frames - 1)
        r_ring = 12 + t * 76
        ring_thick = max(1.2, 11.0 * (1.0 - t * 0.80))

        # Expanding crimson blood-flame ring
        for s in range(180):
            ang = (s / 180.0) * 2.0 * math.pi
            jitter = math.sin(ang * 7 + f) * 2.0
            px = cx + math.cos(ang) * (r_ring + jitter)
            py = cy + math.sin(ang) * (r_ring + jitter) * 0.66
            draw_disk(cell, px, py, ring_thick * 0.5, BLOOD_MID if f >= 4 else BLOOD_NEON, dither=(f >= 4))
            if f <= 2:
                draw_disk(cell, px, py, ring_thick * 0.25, BLOOD_CORE)

        # Shattering lantern amber/silver glass shards
        for idx, sa in enumerate(shard_angles):
            dist = 6 + t * (54 + (idx % 3) * 14)
            sx = cx + math.cos(sa) * dist
            sy = cy + math.sin(sa) * dist * 0.72
            col = BP_CORE if f <= 1 else (BP_AMBER if idx % 2 == 0 else SILVER_MID)
            if f >= 5:
                col = BLOOD_MID
            draw_disk(cell, sx, sy, 1.8 if f < 4 else 1.0, col)

        sheet[:, f * cw:(f + 1) * cw] = cell

    return Image.fromarray(sheet, "RGBA"), {
        "file": "vfx_shatter_ring.png",
        "cols": frames, "rows": 1, "cell_w": cw, "cell_h": ch,
        "pivot": [0.5, 0.5], "prefix": "vfx_shatter_ring",
    }


def build_piercing_beam() -> tuple[Image.Image, dict]:
    cw, ch, frames = 128, 32, 4
    sheet = make_grid(cw * frames, ch)
    cy = ch // 2

    for f in range(frames):
        cell = make_grid(cw, ch)
        t = f / (frames - 1)
        half_h = max(1, int(round(5 * (1.0 - t * 0.7))))
        for x in range(cw):
            # Core beam
            for dy in range(-half_h, half_h + 1):
                if abs(dy) <= max(0, half_h - 2) and f <= 1:
                    col = SILVER_CORE
                elif abs(dy) <= max(1, half_h - 1):
                    col = SILVER_MID if f <= 2 else SILVER_DEEP
                else:
                    if ((x + dy + f) & 1) == 1 and f >= 2:
                        continue
                    col = SILVER_DEEP
                put_px(cell, x, cy + dy, col)
            # Helical shockwave nodes
            wave_y = int(round(cy + math.sin(x * 0.22 + f * 1.6) * (6.5 * (1.0 - t * 0.5))))
            put_px(cell, x, wave_y, SILVER_CORE if f < 2 else SILVER_MID)

        sheet[:, f * cw:(f + 1) * cw] = cell

    return Image.fromarray(sheet, "RGBA"), {
        "file": "vfx_piercing_beam.png",
        "cols": frames, "rows": 1, "cell_w": cw, "cell_h": ch,
        "pivot": [0.5, 0.5], "prefix": "vfx_piercing_beam",
    }


def build_bloodwave_crescent() -> tuple[Image.Image, dict]:
    cw, ch, frames = 64, 96, 4
    sheet = make_grid(cw * frames, ch)
    cx = cw * 0.38
    cy = ch * 0.50

    for f in range(frames):
        cell = make_grid(cw, ch)
        phase = f * 0.55
        for s in range(110):
            u = s / 109.0
            ang = math.radians(-76 + u * 152)
            taper = math.sin(u * math.pi) ** 0.72
            thick = (11.5 * taper)
            if thick < 0.7:
                continue
            px = cx + math.cos(ang) * 30
            py = cy + math.sin(ang) * 40
            draw_disk(cell, px, py, thick * 0.52, BLOOD_MID)
            draw_disk(cell, px + 2, py, thick * 0.34, BLOOD_NEON)
            if thick > 3.5:
                draw_disk(cell, px + 4, py, thick * 0.16, BLOOD_CORE)
            # Trailing boiling sparks
            if s % 11 == 0:
                tx = int(px - 6 - ((s + f * 5) % 9))
                ty = int(py + math.sin(phase + s) * 2)
                put_px(cell, tx, ty, BLOOD_NEON if (s + f) % 2 == 0 else BLOOD_DARK)

        sheet[:, f * cw:(f + 1) * cw] = cell

    return Image.fromarray(sheet, "RGBA"), {
        "file": "vfx_bloodwave_crescent.png",
        "cols": frames, "rows": 1, "cell_w": cw, "cell_h": ch,
        "pivot": [0.5, 0.5], "prefix": "vfx_bloodwave_crescent",
    }


def build_hit_spark() -> tuple[Image.Image, dict]:
    cw, ch, frames = 64, 64, 4
    sheet = make_grid(cw * frames, ch)
    cx, cy = cw // 2, ch // 2

    for f in range(frames):
        cell = make_grid(cw, ch)
        t = f / (frames - 1)
        ray_len = 14 + t * 16
        for k in range(8):
            ang = k * (math.pi / 4.0) + (0.2 if k % 2 else 0.0)
            r0 = 2 + t * 12
            r1 = r0 + ray_len * (1.0 - t * 0.55)
            col = (255, 255, 255, 255) if f <= 1 else (210, 210, 210, 255)
            draw_thick_line(
                cell,
                cx + math.cos(ang) * r0, cy + math.sin(ang) * r0,
                cx + math.cos(ang) * r1, cy + math.sin(ang) * r1,
                1.4 * (1.0 - t * 0.6), col,
            )
        if f == 0:
            draw_disk(cell, cx, cy, 7.0, (255, 255, 255, 255))
        sheet[:, f * cw:(f + 1) * cw] = cell

    return Image.fromarray(sheet, "RGBA"), {
        "file": "vfx_hit_spark.png",
        "cols": frames, "rows": 1, "cell_w": cw, "cell_h": ch,
        "pivot": [0.5, 0.5], "prefix": "vfx_hit_spark",
    }


def build_blood_decals() -> tuple[Image.Image, dict]:
    cw, ch, count = 48, 24, 8
    sheet = make_grid(cw * count, ch)
    rng = np.random.default_rng(707)

    for idx in range(count):
        cell = make_grid(cw, ch)
        cx = cw // 2
        cy = 5
        main_rx = rng.uniform(10, 18)
        main_ry = rng.uniform(3.0, 4.5)
        for y in range(ch):
            for x in range(cw):
                dx = (x - cx) / main_rx
                dy = (y - cy) / main_ry
                if dx * dx + dy * dy <= 1.0:
                    # Greyscale/white ramp so SpriteRenderer.color cleanly tints arterial red -> dark clot
                    shade = 245 if (dx * dx + dy * dy < 0.45) else 205
                    put_px(cell, x, y, (shade, shade, shade, 255))
        # Splatter droplets
        for _ in range(9):
            sx = int(cx + rng.uniform(-20, 20))
            sy = int(cy + rng.uniform(-3, 12))
            draw_disk(cell, sx, sy, rng.uniform(0.9, 2.0), (225, 225, 225, 255))
        sheet[:, idx * cw:(idx + 1) * cw] = cell

    return Image.fromarray(sheet, "RGBA"), {
        "file": "vfx_blood_decals.png",
        "cols": count, "rows": 1, "cell_w": cw, "cell_h": ch,
        "pivot": [0.5, 0.2], "prefix": "vfx_blood_decals",
    }


def build_contact_shadow() -> tuple[Image.Image, dict]:
    cw, ch = 48, 16
    cell = make_grid(cw, ch)
    cx, cy = cw * 0.5, ch * 0.5
    rx, ry = 20.0, 5.5
    for y in range(ch):
        for x in range(cw):
            dx = (x + 0.5 - cx) / rx
            dy = (y + 0.5 - cy) / ry
            d2 = dx * dx + dy * dy
            if d2 <= 1.0:
                if d2 > 0.65 and ((x + y) & 1) == 1:
                    continue
                alpha = int(round(190 * (1.0 - d2 * 0.55)))
                cell[y, x] = (8, 8, 12, alpha)

    return Image.fromarray(cell, "RGBA"), {
        "file": "vfx_contact_shadow.png",
        "cols": 1, "rows": 1, "cell_w": cw, "cell_h": ch,
        "pivot": [0.5, 0.5], "prefix": "vfx_contact_shadow",
    }


def build_weather_particles() -> tuple[Image.Image, dict]:
    cw, ch, count = 16, 16, 3
    sheet = make_grid(cw * count, ch)

    # Cell 0: subtle 1px diagonal rain streak
    c0 = make_grid(cw, ch)
    draw_thick_line(c0, 11, 2, 6, 13, 0.45, (170, 192, 220, 155))
    sheet[:, 0:cw] = c0

    # Cell 1: restrained dark-amber cinder / dim ash
    c1 = make_grid(cw, ch)
    draw_disk(c1, 8, 8, 1.3, (230, 122, 46, 175))
    put_px(c1, 6, 7, (160, 72, 28, 130))
    put_px(c1, 10, 9, (160, 72, 28, 120))
    sheet[:, cw:cw * 2] = c1

    # Cell 2: sparse dithered crypt mist wisp
    c2 = make_grid(cw, ch)
    draw_disk(c2, 8, 8, 5.8, (125, 185, 148, 68), dither=True)
    draw_disk(c2, 8, 8, 3.2, (125, 185, 148, 95), dither=False)
    sheet[:, cw * 2:cw * 3] = c2

    return Image.fromarray(sheet, "RGBA"), {
        "file": "vfx_weather_particles.png",
        "cols": count, "rows": 1, "cell_w": cw, "cell_h": ch,
        "pivot": [0.5, 0.5], "prefix": "vfx_weather_particles",
    }


def main() -> None:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    builders = [
        build_muzzle_flash,
        build_gunsmoke_puff,
        build_sword_slash,
        build_blood_claw,
        build_shatter_ring,
        build_piercing_beam,
        build_bloodwave_crescent,
        build_hit_spark,
        build_blood_decals,
        build_contact_shadow,
        build_weather_particles,
    ]
    manifest = {"ppu": 64, "assets": []}
    for fn in builders:
        img, meta = fn()
        img.save(OUT_DIR / meta["file"])
        manifest["assets"].append(meta)

    manifest_path = OUT_DIR / "vfx_manifest.json"
    manifest_path.write_text(json.dumps(manifest, indent=2), encoding="utf-8")
    print(f"[build_vfx] Generated {len(builders)} VFX sheets + {manifest_path.name} -> {OUT_DIR}")


if __name__ == "__main__":
    main()
