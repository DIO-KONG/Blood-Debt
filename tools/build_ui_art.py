#!/usr/bin/env python3
"""
Procedural Late-Medieval Wrought-Iron, Tarnished Brass & Dried-Blood Gothic UI Kit
Generates crisp PPU=64, FilterMode.Point 9-sliced frames, liquid blood bar fills,
silver bullet pips, antique florin coin emblem, and ornamental dividers into
unity/Assets/_Project/Art/UI/ + ui_manifest.json.
"""

import json
import math
from pathlib import Path
import numpy as np
from PIL import Image

REPO_ROOT = Path(__file__).resolve().parent.parent
OUT_DIR = REPO_ROOT / "unity" / "Assets" / "_Project" / "Art" / "UI"

# Gothic Color Palette
VOID_BG = (11, 8, 12, 255)
VELLUM_A = (16, 12, 16, 255)
VELLUM_B = (20, 15, 19, 255)
VELVET_A = (22, 12, 17, 255)
VELVET_B = (27, 15, 20, 255)
IRON_DARK = (18, 16, 20, 255)
IRON_MID = (36, 32, 38, 255)
IRON_LIGHT = (64, 58, 66, 255)

BRASS_DARK = (62, 43, 21, 255)
BRASS_MID = (128, 94, 48, 255)
BRASS_BRIGHT = (186, 145, 82, 255)
GOLD_GLEAM = (232, 198, 124, 255)

BLOOD_DARK = (46, 9, 15, 255)
BLOOD_MID = (94, 18, 29, 255)
BLOOD_BRIGHT = (158, 30, 44, 255)

SILVER_DARK = (92, 104, 124, 255)
SILVER_MID = (176, 194, 214, 255)
SILVER_BRIGHT = (236, 245, 255, 255)


def make_buf(w: int, h: int) -> np.ndarray:
    return np.zeros((h, w, 4), dtype=np.uint8)


def put(buf: np.ndarray, x: int, y: int, col: tuple[int, int, int, int]) -> None:
    h, w, _ = buf.shape
    if 0 <= x < w and 0 <= y < h:
        buf[y, x] = col


def rect_fill(buf: np.ndarray, x0: int, y0: int, x1: int, y1: int, col: tuple[int, int, int, int]) -> None:
    h, w, _ = buf.shape
    x0, x1 = max(0, x0), min(w - 1, x1)
    y0, y1 = max(0, y0), min(h - 1, y1)
    buf[y0:y1 + 1, x0:x1 + 1] = col


def rect_border(buf: np.ndarray, x0: int, y0: int, x1: int, y1: int, col: tuple[int, int, int, int]) -> None:
    for x in range(x0, x1 + 1):
        put(buf, x, y0, col)
        put(buf, x, y1, col)
    for y in range(y0, y1 + 1):
        put(buf, x0, y, col)
        put(buf, x1, y, col)


def dither_fill(buf: np.ndarray, x0: int, y0: int, x1: int, y1: int, c1: tuple[int, int, int, int], c2: tuple[int, int, int, int]) -> None:
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            is_b = ((x ^ y) & 1) == 0 and (((x + y * 2) % 7) == 0)
            put(buf, x, y, c2 if is_b else c1)


def draw_corner_filigree(buf: np.ndarray, w: int, h: int, pad: int, metal: tuple[int, int, int, int], gleam: tuple[int, int, int, int], crimson_stud: bool = True) -> None:
    corners = [
        (pad, pad, 1, 1),
        (w - 1 - pad, pad, -1, 1),
        (pad, h - 1 - pad, 1, -1),
        (w - 1 - pad, h - 1 - pad, -1, -1),
    ]
    for cx, cy, dx, dy in corners:
        # L-shaped gothic iron bracket + step bevel + rivet
        for i in range(9):
            put(buf, cx + dx * i, cy, metal)
            put(buf, cx + dx * i, cy + dy, gleam if i < 6 else metal)
            put(buf, cx, cy + dy * i, metal)
            put(buf, cx + dx, cy + dy * i, gleam if i < 6 else metal)
        for i in range(4):
            put(buf, cx + dx * (2 + i), cy + dy * 2, BRASS_DARK)
            put(buf, cx + dx * 2, cy + dy * (2 + i), BRASS_DARK)
        # Corner rivet / crimson wax gem
        put(buf, cx + dx * 2, cy + dy * 2, BLOOD_BRIGHT if crimson_stud else GOLD_GLEAM)
        put(buf, cx + dx * 3, cy + dy * 2, gleam)
        put(buf, cx + dx * 2, cy + dy * 3, gleam)
        # Small corner chamfer shadow
        put(buf, cx - dx, cy - dy, (0, 0, 0, 0))


def chamfer_outer_corners(buf: np.ndarray, w: int, h: int) -> None:
    for cx, cy in ((0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1)):
        buf[cy, cx] = (0, 0, 0, 0)
    for cx, cy in ((1, 0), (0, 1), (w - 2, 0), (w - 1, 1), (1, h - 1), (0, h - 2), (w - 2, h - 1), (w - 1, h - 2)):
        buf[cy, cx] = IRON_DARK


def build_gothic_panel_9s() -> tuple[Image.Image, dict]:
    w, h = 96, 96
    buf = make_buf(w, h)
    dither_fill(buf, 3, 3, w - 4, h - 4, VELLUM_A, VELLUM_B)
    rect_border(buf, 0, 0, w - 1, h - 1, IRON_DARK)
    rect_border(buf, 1, 1, w - 2, h - 2, BRASS_DARK)
    rect_border(buf, 2, 2, w - 3, h - 3, BRASS_MID)
    rect_border(buf, 3, 3, w - 4, h - 4, BRASS_BRIGHT)
    rect_border(buf, 4, 4, w - 5, h - 5, BRASS_DARK)
    rect_border(buf, 6, 6, w - 7, h - 7, BLOOD_DARK)
    rect_border(buf, 7, 7, w - 8, h - 8, BLOOD_MID)
    draw_corner_filigree(buf, w, h, 3, BRASS_MID, GOLD_GLEAM, crimson_stud=True)
    chamfer_outer_corners(buf, w, h)
    return Image.fromarray(buf, "RGBA"), {
        "file": "ui_gothic_panel_9s.png",
        "name": "ui_gothic_panel_9s",
        "border": [20, 20, 20, 20],
    }


def build_gothic_card_9s() -> tuple[Image.Image, dict]:
    w, h = 96, 96
    buf = make_buf(w, h)
    dither_fill(buf, 3, 3, w - 4, h - 4, VELVET_A, VELVET_B)
    rect_border(buf, 0, 0, w - 1, h - 1, IRON_DARK)
    rect_border(buf, 1, 1, w - 2, h - 2, BRASS_DARK)
    rect_border(buf, 2, 2, w - 3, h - 3, BRASS_BRIGHT)
    rect_border(buf, 3, 3, w - 4, h - 4, BRASS_MID)
    rect_border(buf, 5, 5, w - 6, h - 6, BLOOD_MID)
    rect_border(buf, 7, 7, w - 8, h - 8, BRASS_DARK)
    draw_corner_filigree(buf, w, h, 3, BRASS_BRIGHT, GOLD_GLEAM, crimson_stud=True)
    chamfer_outer_corners(buf, w, h)
    return Image.fromarray(buf, "RGBA"), {
        "file": "ui_gothic_card_9s.png",
        "name": "ui_gothic_card_9s",
        "border": [22, 22, 22, 22],
    }


def build_gothic_btn_9s(filename: str, body_a: tuple[int, int, int, int], body_b: tuple[int, int, int, int], rim_bright: tuple[int, int, int, int], trim_inner: tuple[int, int, int, int]) -> tuple[Image.Image, dict]:
    w, h = 80, 48
    buf = make_buf(w, h)
    dither_fill(buf, 3, 3, w - 4, h - 4, body_a, body_b)
    # Subtle top-edge specular sheen & bottom shadow inside button
    for x in range(4, w - 4):
        put(buf, x, 4, (min(255, body_b[0] + 18), min(255, body_b[1] + 14), min(255, body_b[2] + 14), 255))
        put(buf, x, h - 5, (max(0, body_a[0] - 8), max(0, body_a[1] - 6), max(0, body_a[2] - 6), 255))
    rect_border(buf, 0, 0, w - 1, h - 1, IRON_DARK)
    rect_border(buf, 1, 1, w - 2, h - 2, BRASS_DARK)
    rect_border(buf, 2, 2, w - 3, h - 3, rim_bright)
    rect_border(buf, 3, 3, w - 4, h - 4, BRASS_DARK)
    rect_border(buf, 5, 5, w - 6, h - 6, trim_inner)
    draw_corner_filigree(buf, w, h, 2, BRASS_MID, GOLD_GLEAM, crimson_stud=True)
    chamfer_outer_corners(buf, w, h)
    stem = Path(filename).stem
    return Image.fromarray(buf, "RGBA"), {
        "file": filename,
        "name": stem,
        "border": [16, 16, 16, 16],
    }


def build_bar_frame_9s() -> tuple[Image.Image, dict]:
    w, h = 64, 24
    buf = make_buf(w, h)
    rect_fill(buf, 2, 2, w - 3, h - 3, (12, 8, 12, 245))
    rect_border(buf, 0, 0, w - 1, h - 1, IRON_DARK)
    rect_border(buf, 1, 1, w - 2, h - 2, BRASS_MID)
    rect_border(buf, 2, 2, w - 3, h - 3, BRASS_DARK)
    # End rivets
    for y in (h // 2 - 1, h // 2):
        put(buf, 3, y, GOLD_GLEAM)
        put(buf, w - 4, y, GOLD_GLEAM)
    chamfer_outer_corners(buf, w, h)
    return Image.fromarray(buf, "RGBA"), {
        "file": "ui_bar_frame_9s.png",
        "name": "ui_bar_frame_9s",
        "border": [10, 6, 10, 6],
    }


def build_bar_fill() -> tuple[Image.Image, dict]:
    """White/grey sculpted liquid gauge fill tinted cleanly at runtime via Image.color."""
    w, h = 32, 16
    buf = make_buf(w, h)
    for y in range(h):
        t = y / max(1, h - 1)
        if y <= 1:
            lum = 248
        elif y <= 3:
            lum = 232
        elif y >= h - 3:
            lum = 135
        else:
            lum = int(round(218 - t * 52))
        for x in range(w):
            # Subtle fluid diagonal dither ripple
            ripple = 8 if ((x + y) % 8 == 0) else 0
            v = max(110, min(255, lum + ripple))
            buf[y, x] = (v, v, v, 255)
    return Image.fromarray(buf, "RGBA"), {
        "file": "ui_bar_fill.png",
        "name": "ui_bar_fill",
        "border": [0, 0, 0, 0],
    }


def build_silver_bullet_pip() -> tuple[Image.Image, dict]:
    w, h = 24, 32
    buf = make_buf(w, h)
    # Cartridge rim & brass primer base + ogive silver bullet tip
    for y in range(4, 29):
        if y < 12:
            # Conical ogive tip
            half_w = max(1, int(round(1.0 + (y - 4) * 0.65)))
        elif y < 25:
            half_w = 6
        elif y == 25:
            half_w = 5
        else:
            half_w = 7 # rim base
        for x in range(12 - half_w, 12 + half_w + 1):
            is_edge = (x == 12 - half_w or x == 12 + half_w or y == 4 or y == 28)
            if y >= 25:
                col = BRASS_DARK if is_edge else (GOLD_GLEAM if x < 11 else BRASS_MID)
            else:
                if is_edge:
                    col = IRON_DARK
                elif x <= 10:
                    col = SILVER_BRIGHT
                elif x <= 14:
                    col = SILVER_MID
                else:
                    col = SILVER_DARK
            put(buf, x, y, col)
    return Image.fromarray(buf, "RGBA"), {
        "file": "ui_silver_bullet_pip.png",
        "name": "ui_silver_bullet_pip",
        "border": [0, 0, 0, 0],
    }


def build_emblem_coin() -> tuple[Image.Image, dict]:
    w, h = 24, 24
    buf = make_buf(w, h)
    cx, cy = 11.5, 11.5
    for y in range(h):
        for x in range(w):
            d = math.hypot(x - cx, y - cy)
            if d <= 9.8:
                if d >= 8.2:
                    col = BRASS_DARK
                elif d >= 6.8:
                    col = GOLD_GLEAM if x + y < 22 else BRASS_MID
                elif abs(x - 11.5) <= 1.2 and 7 <= y <= 16:
                    # Stamped cross/crown imprint
                    col = BRASS_DARK
                elif abs(y - 11.5) <= 1.2 and 8 <= x <= 15:
                    col = BRASS_DARK
                else:
                    col = GOLD_GLEAM if (x < 12 and y < 12) else BRASS_BRIGHT
                put(buf, x, y, col)
    return Image.fromarray(buf, "RGBA"), {
        "file": "ui_emblem_coin.png",
        "name": "ui_emblem_coin",
        "border": [0, 0, 0, 0],
    }


def build_divider_ornament() -> tuple[Image.Image, dict]:
    w, h = 256, 16
    buf = make_buf(w, h)
    cy = h // 2
    # Symmetrical tapered brass line with center blood-diamond boss
    for x in range(8, w - 8):
        dist_edge = min(x - 8, w - 9 - x)
        if dist_edge > 20:
            put(buf, x, cy - 1, BRASS_DARK)
            put(buf, x, cy, BRASS_BRIGHT)
            put(buf, x, cy + 1, BRASS_DARK)
        elif dist_edge > 6:
            put(buf, x, cy, BRASS_MID)
        else:
            put(buf, x, cy, BRASS_DARK)
    # Center diamond filigree
    cx = w // 2
    for dy in range(-5, 6):
        span = 5 - abs(dy)
        for dx in range(-span, span + 1):
            if abs(dx) == span or abs(dy) == 5:
                put(buf, cx + dx, cy + dy, GOLD_GLEAM)
            elif abs(dx) + abs(dy) <= 2:
                put(buf, cx + dx, cy + dy, BLOOD_BRIGHT)
            else:
                put(buf, cx + dx, cy + dy, BLOOD_MID)
    # Side filigree studs
    for sx in (cx - 18, cx + 18, cx - 54, cx + 54):
        for dy in (-2, -1, 0, 1, 2):
            span = 2 - abs(dy)
            for dx in range(-span, span + 1):
                put(buf, sx + dx, cy + dy, GOLD_GLEAM if dx == 0 and dy == 0 else BRASS_MID)
    return Image.fromarray(buf, "RGBA"), {
        "file": "ui_divider_ornament.png",
        "name": "ui_divider_ornament",
        "border": [0, 0, 0, 0],
    }


def main() -> None:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    builders = [
        build_gothic_panel_9s(),
        build_gothic_card_9s(),
        build_gothic_btn_9s("ui_gothic_btn_9s.png", IRON_DARK, IRON_MID, BRASS_MID, IRON_LIGHT),
        build_gothic_btn_9s("ui_gothic_btn_crimson_9s.png", BLOOD_DARK, BLOOD_MID, GOLD_GLEAM, BLOOD_BRIGHT),
        build_bar_frame_9s(),
        build_bar_fill(),
        build_silver_bullet_pip(),
        build_emblem_coin(),
        build_divider_ornament(),
    ]
    manifest = {"ppu": 64, "assets": []}
    for img, meta in builders:
        img.save(OUT_DIR / meta["file"])
        manifest["assets"].append(meta)

    manifest_path = OUT_DIR / "ui_manifest.json"
    manifest_path.write_text(json.dumps(manifest, indent=2), encoding="utf-8")
    print(f"[build_ui_art] Generated {len(builders)} gothic UI sprites + {manifest_path.name} -> {OUT_DIR}")


if __name__ == "__main__":
    main()
