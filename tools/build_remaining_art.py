#!/usr/bin/env python3
"""
Blood Debt — Static Remaining Art Chroma-Key & Unity Export Pipeline
===================================================================
Reads strictly from design/raw_assets/ (read-only) and exports Unity-ready assets:
  1. Codex Portraits:
       - unity/Assets/_Project/Art/Codex/isolde.jpg (copy)
       - unity/Assets/_Project/Art/Codex/boss_valerius.png (768x1024 transparent RGBA)
       - unity/Assets/_Project/Art/Codex/boss_konrad.png (768x1024 transparent RGBA)
  2. Six Relic Icons (512x512 transparent RGBA):
       - unity/Assets/_Project/Art/Relics/relic_*.png
  3. Interactive Lore Tablet Prop (PPU=64, 148px height, floor-flush):
       - unity/Assets/_Project/Art/Props/prop_lore_tablet.png
  4. Application Desktop Icon (1024x1024 PNG, copy):
       - unity/Assets/_Project/Art/UI/app_icon.png
"""

from __future__ import annotations

import shutil
from collections import deque
from pathlib import Path

import cv2
import numpy as np
from PIL import Image

REPO_ROOT = Path(__file__).resolve().parent.parent
RAW_DIR = REPO_ROOT / "design" / "raw_assets"
UNITY_ART_DIR = REPO_ROOT / "unity" / "Assets" / "_Project" / "Art"


def chroma_key_green(rgb: np.ndarray, preserve_cyan_halo: bool = False) -> np.ndarray:
    """
    Border flood-fill HSV green-screen keyer + isolated bright-green hole removal
    + 1-2px soft edge feathering + green-spill suppression.
    Returns RGBA uint8 image.
    """
    h, w, _ = rgb.shape
    hsv = cv2.cvtColor(rgb, cv2.COLOR_RGB2HSV)
    h_ch = hsv[:, :, 0].astype(np.int16)
    s_ch = hsv[:, :, 1].astype(np.int16)
    v_ch = hsv[:, :, 2].astype(np.int16)

    r = rgb[:, :, 0].astype(np.int16)
    g = rgb[:, :, 1].astype(np.int16)
    b = rgb[:, :, 2].astype(np.int16)
    max_rb = np.maximum(r, b)
    g_dom = g - max_rb

    # Candidate background pixels connected to borders
    bg_cand = (
        (g > 110)
        & (g_dom > 28)
        & (h_ch >= 32)
        & (h_ch <= 92)
        & (s_ch > 45)
    )

    bg_mask = np.zeros((h, w), dtype=bool)
    q: deque[tuple[int, int]] = deque()

    for x in range(w):
        if bg_cand[0, x] and not bg_mask[0, x]:
            bg_mask[0, x] = True
            q.append((0, x))
        if bg_cand[h - 1, x] and not bg_mask[h - 1, x]:
            bg_mask[h - 1, x] = True
            q.append((h - 1, x))
    for y in range(h):
        if bg_cand[y, 0] and not bg_mask[y, 0]:
            bg_mask[y, 0] = True
            q.append((y, 0))
        if bg_cand[y, w - 1] and not bg_mask[y, w - 1]:
            bg_mask[y, w - 1] = True
            q.append((y, w - 1))

    while q:
        cy, cx = q.popleft()
        for ny, nx in ((cy - 1, cx), (cy + 1, cx), (cy, cx - 1), (cy, cx + 1)):
            if 0 <= ny < h and 0 <= nx < w and not bg_mask[ny, nx] and bg_cand[ny, nx]:
                bg_mask[ny, nx] = True
                q.append((ny, nx))

    # Enclosed pure chromakey green holes (avoiding pale cyan staff halo if requested)
    if preserve_cyan_halo:
        enclosed_green = (
            (h_ch >= 45)
            & (h_ch <= 78)
            & (s_ch > 155)
            & (v_ch > 130)
            & (g_dom > 95)
            & (b <= 115)
        )
    else:
        enclosed_green = (
            (h_ch >= 45)
            & (h_ch <= 78)
            & (s_ch > 120)
            & (v_ch > 120)
            & (g_dom > 75)
        )
    bg_mask = bg_mask | enclosed_green

    # Remove tiny noise islands in foreground if < 4px? No, keep fine details; only fill tiny bg specks.
    alpha = (~bg_mask).astype(np.float32) * 255.0

    # Subtle 1.5px Gaussian feathering only on immediate 1-2px boundary band
    fg_u8 = (~bg_mask).astype(np.uint8)
    dist_fg = cv2.distanceTransform(fg_u8, cv2.DIST_L2, 3)
    boundary = (dist_fg > 0.0) & (dist_fg <= 1.8)

    blurred_alpha = cv2.GaussianBlur(alpha, (3, 3), 0.75)
    alpha_out = alpha.copy()
    alpha_out[boundary] = np.minimum(alpha_out[boundary], blurred_alpha[boundary])

    # Green spill suppression on semi-transparent boundary pixels & subtle green fringe
    out_rgb = rgb.copy()
    spill_zone = boundary & (g_dom > 0)
    if np.any(spill_zone):
        cap_g = np.clip((0.5 * (r + b) + 12), 0, 255).astype(np.uint8)
        out_rgb[spill_zone, 1] = np.minimum(out_rgb[spill_zone, 1], cap_g[spill_zone])
        # Slightly reduce alpha where green dominance was still high on thin halo
        green_strength = np.clip(g_dom / 120.0, 0.0, 1.0)
        alpha_out[spill_zone] = alpha_out[spill_zone] * (1.0 - 0.35 * green_strength[spill_zone])

    # Clear completely transparent RGB to (0,0,0) to prevent bilinear dark/green bleed
    alpha_u8 = np.clip(np.round(alpha_out), 0, 255).astype(np.uint8)
    out_rgb[alpha_u8 == 0] = 0

    rgba = np.dstack([out_rgb, alpha_u8])
    return rgba


def crop_to_alpha_bbox(rgba: np.ndarray, alpha_thresh: int = 12) -> np.ndarray:
    ys, xs = np.where(rgba[:, :, 3] > alpha_thresh)
    if len(ys) == 0 or len(xs) == 0:
        return rgba
    y0, y1 = int(ys.min()), int(ys.max()) + 1
    x0, x1 = int(xs.min()), int(xs.max()) + 1
    return rgba[y0:y1, x0:x1]


def fit_centered_rgba(rgba: np.ndarray, target_w: int, target_h: int, margin_frac: float) -> Image.Image:
    cropped = crop_to_alpha_bbox(rgba)
    pil_src = Image.fromarray(cropped, mode="RGBA")
    sw, sh = pil_src.size
    avail_w = max(1, int(round(target_w * (1.0 - 2.0 * margin_frac))))
    avail_h = max(1, int(round(target_h * (1.0 - 2.0 * margin_frac))))
    scale = min(avail_w / float(sw), avail_h / float(sh))
    nw = max(1, int(round(sw * scale)))
    nh = max(1, int(round(sh * scale)))
    resized = pil_src.resize((nw, nh), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (target_w, target_h), (0, 0, 0, 0))
    ox = (target_w - nw) // 2
    oy = (target_h - nh) // 2
    canvas.paste(resized, (ox, oy), resized)
    return canvas


def fit_bottom_centered_rgba(rgba: np.ndarray, target_h_px: int, pad_side_top: int = 4) -> Image.Image:
    cropped = crop_to_alpha_bbox(rgba)
    pil_src = Image.fromarray(cropped, mode="RGBA")
    sw, sh = pil_src.size
    scale = target_h_px / float(sh)
    nw = max(1, int(round(sw * scale)))
    nh = target_h_px
    resized = pil_src.resize((nw, nh), Image.Resampling.LANCZOS)
    cw = nw + pad_side_top * 2
    ch = nh + pad_side_top
    canvas = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
    canvas.paste(resized, (pad_side_top, pad_side_top), resized)
    return canvas


def load_rgb(path: Path) -> np.ndarray:
    return np.array(Image.open(path).convert("RGB"))


def main() -> None:
    codex_dir = UNITY_ART_DIR / "Codex"
    relics_dir = UNITY_ART_DIR / "Relics"
    props_dir = UNITY_ART_DIR / "Props"
    ui_dir = UNITY_ART_DIR / "UI"
    for d in (codex_dir, relics_dir, props_dir, ui_dir):
        d.mkdir(parents=True, exist_ok=True)

    # 1. Codex Portraits & Keyed Concept Art
    shutil.copy2(RAW_DIR / "codex" / "codex_isolde.jpg", codex_dir / "isolde.jpg")
    print(f"[build_remaining_art] Copied {codex_dir / 'isolde.jpg'}")

    codex_green_sources = [
        ("boss_valerius.png", "enemies/boss_valerius/refs/boss_valerius_ref_side_profile.jpg", 768, 1024, True),
        ("boss_konrad.png", "enemies/boss_konrad/refs/boss_konrad_ref_side_profile.jpg", 768, 1024, False),
        ("mordecai.png", "characters/mordecai/refs/mordecai_ref_side_profile.jpg", 768, 1024, False),
        ("viego.png", "characters/viego/refs/viego_ref_side_profile.jpg", 768, 1024, False),
        ("thrall.png", "enemies/blood_thrall/refs/blood_thrall_ref_side_profile.jpg", 768, 1024, False),
        ("inquisitor.png", "enemies/inquisitor/refs/inquisitor_ref_side_profile.jpg", 768, 1024, False),
        ("sentinel.png", "enemies/silver_sentinel/refs/silver_sentinel_ref_side_profile.jpg", 768, 1024, False),
        ("bat.png", "enemies/blood_bat/refs/blood_bat_ref_side_profile.jpg", 768, 1024, False),
        ("priest.png", "enemies/blood_priest/refs/blood_priest_ref_side_profile.jpg", 768, 1024, False),
        ("knight.png", "enemies/blood_knight/refs/blood_knight_ref_side_profile.jpg", 768, 1024, False),
        ("mordecai_slam.png", "characters/mordecai/anchors/mordecai_anchor_lantern_slam.jpg", 1024, 640, False),
        ("viego_dash.png", "characters/viego/anchors/viego_anchor_blood_dash.jpg", 1024, 640, False),
        ("altar.png", "props/prop_sacred_altar_idle.jpg", 768, 768, False),
        ("chest.png", "props/prop_chest_closed.jpg", 768, 768, False),
    ]
    for dst_name, rel_src, tw, th, preserve_cyan in codex_green_sources:
        rgba = chroma_key_green(load_rgb(RAW_DIR / rel_src), preserve_cyan_halo=preserve_cyan)
        fit_centered_rgba(rgba, tw, th, 0.06).save(codex_dir / dst_name)
        print(f"[build_remaining_art] Exported {codex_dir / dst_name}")

    # 2. Six Relic Icons (512x512 transparent RGBA)
    relic_names = [
        "relic_overload_shatter.png",
        "relic_piercing_silver.png",
        "relic_boiling_bloodwave.png",
        "relic_blackpowder_shrapnel.png",
        "relic_crimson_spikes.png",
        "relic_consecrated_aegis.png",
    ]
    for rname in relic_names:
        rgba = chroma_key_green(load_rgb(RAW_DIR / "relics" / rname), preserve_cyan_halo=False)
        out_img = fit_centered_rgba(rgba, 512, 512, 0.08)
        out_img.save(relics_dir / rname)
        print(f"[build_remaining_art] Exported {relics_dir / rname}")

    # 3. Prop Lore Tablet (148px tall @ PPU=64 -> 2.31u, bottom-centered flush on floor)
    tablet_rgba = chroma_key_green(load_rgb(RAW_DIR / "props" / "prop_lore_tablet.jpg"), preserve_cyan_halo=False)
    tablet_img = fit_bottom_centered_rgba(tablet_rgba, target_h_px=148, pad_side_top=4)
    tablet_img.save(props_dir / "prop_lore_tablet.png")
    print(f"[build_remaining_art] Exported {props_dir / 'prop_lore_tablet.png'} ({tablet_img.size})")

    # 4. Application Icon (keep app_icon.png outside ui_* atlas filter)
    shutil.copy2(RAW_DIR / "ui" / "app_icon.png", ui_dir / "app_icon.png")
    print(f"[build_remaining_art] Copied {ui_dir / 'app_icon.png'}")


if __name__ == "__main__":
    main()
