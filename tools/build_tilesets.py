#!/usr/bin/env python3
"""
Blood Debt — AIGC Master-to-Tilemap Slicing & Topology Factory
===============================================================
Converts Google Flow (Nano Banana 2.1) environment masters, chromakey (#00FF00)
prop/structural sheets, and 21:9 parallax plates into pixel-locked Unity 6
Tilemap-ready assets:
  1. 47-RuleTile Dual-Grid Terrain Sheets + 16-Tile Random Fill + Normals
  2. 42%-Luminance Clamped Background Walls (Plain 4x4 + Architectural Bay 4x4)
  3. Common Gameplay Kit: 3-State Chests, Destructible Door + 8 Debris Shards,
     Sacred Altar, 5-Tile One-Way Platform, 3-Tile Chain, 3-Tile Spikes, 12 Fake AO
  4. Per-Theme 4 Environmental Props + Tangents Normals
  5. Cylindrical Seam-Healed 21:9 Far & Mid Parallax Layers
  6. Complete Manifest (`tileset_manifest.json`) & Mock-Room QA Previews

Usage:
  .venv/bin/python3 tools/build_tilesets.py --all
  .venv/bin/python3 tools/build_tilesets.py --common --theme t01_outer_wall
  .venv/bin/python3 tools/build_tilesets.py --all --profile hd_continuous
"""

import argparse
import json
import math
import os
import sys
from typing import Dict, List, Optional, Tuple

import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage

ROOT_DIR = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
RAW_DIR = os.path.join(ROOT_DIR, "design", "raw_assets")
DEFAULT_OUT_ROOT = os.path.join(ROOT_DIR, "design", "tilesets")
SPRITE_SAMPLE_PATH = os.path.join(
    ROOT_DIR, "design", "spritesheets", "mordecai", "strips_pixel", "mordecai_anim_idle.png"
)


# ==============================================================================
# Theme & Prop Specifications
# ==============================================================================

THEME_SPECS = {
    "t01_outer_wall": {
        "display_name": "Theme 01 · 雨夜外城刑场与城垛",
        "qa_title": "Theme 01: Outer Wall (HD PPU=64)",
        "is_outdoor": True,
        "ambient_hex": "#141B29",
        "palette_size": 24,
        "accent_kind": "moss_amber",
        "protect_green_interior": False,
        "top_straighten": False,
        "bottom_arch_flatten": False,
        "props": [
            {"id": "prop_t01_gallows", "name": "绞刑架", "target_h": 112, "pivot": [0.5, 0.0]},
            {"id": "prop_t01_banner", "name": "雨湿残旗", "target_h": 96, "pivot": [0.5, 1.0]},
            {"id": "prop_t01_wall_lantern", "name": "壁挂油灯", "target_h": 48, "pivot": [0.18, 0.5]},
            {"id": "prop_t01_barrels_barricade", "name": "黑火药桶拒马", "target_h": 56, "pivot": [0.5, 0.0]},
        ],
    },
    "t02_blood_fortress": {
        "display_name": "Theme 02 · 血染要塞回廊与钟楼",
        "qa_title": "Theme 02: Blood Fortress (HD PPU=64)",
        "is_outdoor": False,
        "ambient_hex": "#211316",
        "palette_size": 24,
        "accent_kind": "crimson",
        "protect_green_interior": False,
        "top_straighten": True,
        "bottom_arch_flatten": False,
        "props": [
            {"id": "prop_t02_brazier", "name": "余烬铁火盆", "target_h": 56, "pivot": [0.5, 0.0]},
            {"id": "prop_t02_tapestry", "name": "双徽残破挂毯", "target_h": 96, "pivot": [0.5, 1.0]},
            {"id": "prop_t02_clockwork_gears", "name": "壁嵌钟楼齿轮", "target_h": 80, "pivot": [0.5, 0.5]},
            {"id": "prop_t02_weapon_rack", "name": "长戟铁盾架", "target_h": 72, "pivot": [0.5, 0.0]},
        ],
    },
    "t03_alchemical_crypt": {
        "display_name": "Theme 03 · 地下炼金地窖与旧王陵",
        "qa_title": "Theme 03: Alchemical Crypt (HD PPU=64)",
        "is_outdoor": False,
        "ambient_hex": "#101E1B",
        "palette_size": 24,
        "accent_kind": "verdigris",
        "protect_green_interior": True,
        "top_straighten": False,
        "bottom_arch_flatten": True,
        "props": [
            {"id": "prop_t03_sarcophagus", "name": "银钉铁链石棺", "target_h": 96, "pivot": [0.5, 0.0]},
            {"id": "prop_t03_alchemy_stand", "name": "铜制蒸馏架", "target_h": 80, "pivot": [0.5, 0.0]},
            {"id": "prop_t03_hanging_cage", "name": "悬空锈铁囚笼", "target_h": 96, "pivot": [0.5, 1.0]},
            {"id": "prop_t03_phosphor_lantern", "name": "幽绿磷火壁灯", "target_h": 56, "pivot": [0.15, 0.5]},
        ],
    },
}


# ==============================================================================
# Canonical 47-Tile 8-Neighbor RuleTile Table
# ==============================================================================

def build_47_ruletile_specs() -> List[dict]:
    """
    Enumerate all 47 canonical 8-neighbor bitmasks where a diagonal corner bit is
    relevant if and only if both adjacent cardinal neighbors are solid (1).
    Bit order: N=0, NE=1, E=2, SE=3, S=4, SW=5, W=6, NW=7
    """
    specs = []
    seen = set()
    for n in (0, 1):
        for e in (0, 1):
            for s in (0, 1):
                for w in (0, 1):
                    ne_vals = (0, 1) if (n and e) else (1,)
                    se_vals = (0, 1) if (s and e) else (1,)
                    sw_vals = (0, 1) if (s and w) else (1,)
                    nw_vals = (0, 1) if (n and w) else (1,)
                    for ne in ne_vals:
                        for se in se_vals:
                            for sw in sw_vals:
                                for nw in nw_vals:
                                    # Build effective 8-bit key (ignored diags marked 1)
                                    key = (n, ne, e, se, s, sw, w, nw)
                                    if key in seen:
                                        continue
                                    seen.add(key)
                                    # Specificity = number of active constraints (for Unity RuleTile rule order)
                                    con_n = 1
                                    con_e = 1
                                    con_s = 1
                                    con_w = 1
                                    con_ne = 1 if (n and e) else 0
                                    con_se = 1 if (s and e) else 0
                                    con_sw = 1 if (s and w) else 0
                                    con_nw = 1 if (n and w) else 0
                                    specificity = con_n + con_e + con_s + con_w + con_ne + con_se + con_sw + con_nw
                                    specs.append({
                                        "idx": 0,  # filled after sorting
                                        "N": n, "NE": ne if (n and e) else None,
                                        "E": e, "SE": se if (s and e) else None,
                                        "S": s, "SW": sw if (s and w) else None,
                                        "W": w, "NW": nw if (n and w) else None,
                                        "cardinal_count": n + e + s + w,
                                        "specificity": specificity,
                                        "neighbors_3x3": [
                                            ["This" if (n and w and nw) else ("NotThis" if (n and w) else "DontCare"),
                                             "This" if n else "NotThis",
                                             "This" if (n and e and ne) else ("NotThis" if (n and e) else "DontCare")],
                                            ["This" if w else "NotThis",
                                             "Self",
                                             "This" if e else "NotThis"],
                                            ["This" if (s and w and sw) else ("NotThis" if (s and w) else "DontCare"),
                                             "This" if s else "NotThis",
                                             "This" if (s and e and se) else ("NotThis" if (s and e) else "DontCare")],
                                        ],
                                    })
    # Order nicely: solid interior last or grouped by cardinal count for clean contact sheets
    specs.sort(
        key=lambda d: (
            d["cardinal_count"],
            (d["N"] * 8 + d["E"] * 4 + d["S"] * 2 + d["W"]),
            -(d["specificity"]),
            -(1 if d["NE"] == 1 else 0) - (1 if d["SE"] == 1 else 0) - (1 if d["SW"] == 1 else 0) - (1 if d["NW"] == 1 else 0),
        )
    )
    assert len(specs) == 47, f"Expected 47 RuleTiles, got {len(specs)}"
    for i, sp in enumerate(specs):
        sp["idx"] = i
        sp["grid_row"] = i // 8
        sp["grid_col"] = i % 8
    return specs


RULETILE_47_SPECS = build_47_ruletile_specs()


# ==============================================================================
# Core Image I/O, Color, Keying & Ink-Preserving Downsampling
# ==============================================================================

def load_rgb(path: str) -> np.ndarray:
    if not os.path.isfile(path):
        raise FileNotFoundError(f"Missing raw asset: {path}")
    with Image.open(path) as im:
        return np.array(im.convert("RGB"), dtype=np.uint8)


def save_rgba(arr: np.ndarray, path: str):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    Image.fromarray(arr, mode="RGBA").save(path, format="PNG")


def save_rgb(arr: np.ndarray, path: str):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    Image.fromarray(arr, mode="RGB").save(path, format="PNG")


def rgb_to_lab(rgb_u8: np.ndarray) -> np.ndarray:
    shape = rgb_u8.shape
    flat = rgb_u8.reshape(1, -1, 3)
    lab = cv2.cvtColor(flat, cv2.COLOR_RGB2LAB).reshape(shape).astype(np.float32)
    return lab


def hex_to_rgb(hex_str: str) -> np.ndarray:
    h = hex_str.lstrip("#")
    return np.array([int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16)], dtype=np.uint8)


def key_neon_green(rgb: np.ndarray, protect_green_interior: bool = False) -> np.ndarray:
    """
    Surgical #00FF00 chroma-keyer that catches BOTH exterior background AND interior
    cutouts (arch windows, chain links, cage bars) while strictly protecting dark ink
    lines and Theme 03 muted verdigris/phosphor-green interiors.
    """
    h, w = rgb.shape[:2]
    f = rgb.astype(np.float32)
    r, g, b = f[:, :, 0], f[:, :, 1], f[:, :, 2]
    max_rb = np.maximum(r, b)
    g_ex = g - max_rb

    # Strict neon green triggers everywhere (interior holes + exterior)
    if protect_green_interior:
        pure_bg = (g > 145.0) & (g_ex > 62.0) & (r < 110.0) & (b < 110.0)
    else:
        pure_bg = (g > 135.0) & (g_ex > 45.0) & (r < 125.0) & (b < 125.0)

    # Relaxed border flood fill to eat JPEG compression green halo along outer borders
    soft_cand = (g > 140.0) & (g_ex > 55.0) & (r < 140.0) & (b < 140.0)
    num_cc, labels = cv2.connectedComponents((pure_bg | soft_cand).astype(np.uint8), connectivity=4)
    border_ids = set()
    border_ids.update(np.unique(labels[0, :]).tolist())
    border_ids.update(np.unique(labels[h - 1, :]).tolist())
    border_ids.update(np.unique(labels[:, 0]).tolist())
    border_ids.update(np.unique(labels[:, w - 1]).tolist())
    border_ids.discard(0)
    exterior_bg = np.isin(labels, list(border_ids))

    bg_mask = pure_bg | exterior_bg
    fg_raw = ~bg_mask

    # Soft alpha estimation ONLY within 3px of detected green screen
    near_bg = ndimage.binary_dilation(bg_mask, iterations=3)
    bg_rgb = np.array([0.0, 255.0, 0.0], dtype=np.float32)
    if np.any(exterior_bg):
        bg_rgb = np.median(f[exterior_bg], axis=0).astype(np.float32)
    bg_g_ex = max(20.0, float(bg_rgb[1] - max(bg_rgb[0], bg_rgb[2])))

    alpha_soft = np.clip(1.0 - np.maximum(0.0, g_ex) / bg_g_ex, 0.0, 1.0)
    alpha_soft = np.where(bg_mask, 0.0, np.where(near_bg, alpha_soft, 1.0))

    # Protect bright warm flames/gold near border from false alpha drop
    is_warm = (r - g > 25.0) & (r > 95.0)
    alpha_soft = np.where(is_warm & fg_raw, np.maximum(alpha_soft, 0.88), alpha_soft)

    # Unmix & despill STRICTLY inside near_bg fringe so interior verdigris/phosphor stays untouched!
    safe_a = np.maximum(alpha_soft, 0.20)[..., None]
    unmixed = np.where(
        near_bg[..., None],
        np.clip((f - (1.0 - alpha_soft[..., None]) * bg_rgb[None, None, :]) / safe_a, 0.0, 255.0),
        f,
    )
    lum = np.max(unmixed, axis=2)
    is_ink = lum < 55.0
    spill_cap = np.maximum(unmixed[:, :, 0], unmixed[:, :, 2])
    despill_g = np.minimum(unmixed[:, :, 1], spill_cap + (12.0 if protect_green_interior else 4.0))
    fringe_despill = near_bg & ((unmixed[:, :, 1] - spill_cap) > 6.0) & (~is_ink)
    clean_rgb = unmixed.copy()
    clean_rgb[:, :, 1] = np.where(fringe_despill, despill_g, unmixed[:, :, 1])

    fg_mask = fg_raw & (alpha_soft >= 0.45)

    # Remove only tiny isolated JPEG green-screen dust specks while preserving real splinters/flames
    num_fg, fg_labels, stats, _ = cv2.connectedComponentsWithStats(fg_mask.astype(np.uint8), connectivity=8)
    if num_fg > 1:
        large_mask = np.zeros_like(fg_mask)
        keep_ids = []
        for cid in range(1, num_fg):
            if int(stats[cid, cv2.CC_STAT_AREA]) >= 18:
                keep_ids.append(cid)
                large_mask |= (fg_labels == cid)
        if np.any(large_mask):
            dist_large = ndimage.distance_transform_edt(~large_mask)
            for cid in range(1, num_fg):
                if cid in keep_ids:
                    continue
                comp = fg_labels == cid
                if float(np.min(dist_large[comp])) <= 10.0:
                    keep_ids.append(cid)
            fg_mask = np.isin(fg_labels, keep_ids)

    out = np.zeros((h, w, 4), dtype=np.uint8)
    out[fg_mask, :3] = np.clip(np.round(clean_rgb[fg_mask]), 0, 255).astype(np.uint8)
    out[fg_mask, 3] = 255
    return out


def tight_crop_rgba(rgba: np.ndarray, pad: int = 0) -> np.ndarray:
    op = rgba[:, :, 3] >= 128
    if not np.any(op):
        return rgba.copy()
    ys, xs = np.where(op)
    y0, y1 = max(0, int(ys.min()) - pad), min(rgba.shape[0], int(ys.max()) + 1 + pad)
    x0, x1 = max(0, int(xs.min()) - pad), min(rgba.shape[1], int(xs.max()) + 1 + pad)
    return rgba[y0:y1, x0:x1].copy()


def split_horizontal_items(rgba: np.ndarray, expected_count: int, close_px: int = 18) -> List[np.ndarray]:
    """
    Split a chromakey multi-prop sheet into exact `expected_count` tightly cropped RGBA
    items sorted left-to-right using 2D connected components + Voronoi splinter assignment
    + agglomerative 2D mask-distance merging (handles slight X-bbox overlap cleanly).
    """
    fg = (rgba[:, :, 3] >= 128).astype(np.uint8)
    num_cc, labels, stats, centroids = cv2.connectedComponentsWithStats(fg, connectivity=8)
    if num_cc <= 1:
        raise RuntimeError("No foreground components found to split.")

    # Separate major objects from tiny splinters/embers/stray details
    # Ensure at least expected_count seeds exist
    cids = sorted(range(1, num_cc), key=lambda c: int(stats[c, cv2.CC_STAT_AREA]), reverse=True)
    if len(cids) < expected_count:
        raise RuntimeError(f"Expected {expected_count} separate items, found only {len(cids)} components.")

    major_ids = [c for c in cids if int(stats[c, cv2.CC_STAT_AREA]) >= 1200]
    if len(major_ids) < expected_count:
        major_ids = cids[:expected_count]

    # Assign all minor detached components (splinters/sparks) to nearest major component via 2D EDT
    major_mask = np.isin(labels, major_ids)
    _, nearest_idx = ndimage.distance_transform_edt(~major_mask, return_indices=True)
    assigned = labels[nearest_idx[0], nearest_idx[1]]
    cluster_map = np.where(fg > 0, assigned, 0)

    clusters = list(major_ids)
    # If > expected_count major components (e.g., an object split into 2 pieces), merge closest 2D pair
    while len(clusters) > expected_count:
        # Downsample cluster_map by 2x for super fast exact 2D distance checks
        sub = cluster_map[::2, ::2]
        best_pair = None
        best_dist = 1e18
        for i in range(len(clusters)):
            ci = clusters[i]
            edt_i = ndimage.distance_transform_edt(sub != ci)
            for j in range(i + 1, len(clusters)):
                cj = clusters[j]
                d = float(np.min(edt_i[sub == cj]))
                if d < best_dist:
                    best_dist = d
                    best_pair = (ci, cj)
        ci, cj = best_pair
        cluster_map[cluster_map == cj] = ci
        clusters.remove(cj)

    # Sort final clusters left-to-right by foreground X-centroid
    def _mean_x(cid: int) -> float:
        xs = np.where(cluster_map == cid)[1]
        return float(np.mean(xs))

    clusters.sort(key=_mean_x)
    items = []
    for cid in clusters:
        sub_rgba = np.zeros_like(rgba)
        m = cluster_map == cid
        sub_rgba[m] = rgba[m]
        items.append(tight_crop_rgba(sub_rgba))
    return items


def premult_resize_rgba(rgba: np.ndarray, dst_w: int, dst_h: int) -> np.ndarray:
    """Premultiplied-alpha high-quality resize with crisp comic alpha thresholding."""
    src_h, src_w = rgba.shape[:2]
    a_f = rgba[:, :, 3:4].astype(np.float32) / 255.0
    rgb_f = rgba[:, :, :3].astype(np.float32)
    premult = np.concatenate([rgb_f * a_f, a_f * 255.0], axis=2)
    interp = cv2.INTER_LANCZOS4 if (dst_w >= src_w and dst_h >= src_h) else cv2.INTER_AREA
    warped = cv2.resize(premult, (dst_w, dst_h), interpolation=interp)
    wa = np.clip(warped[:, :, 3], 0.0, 255.0)
    out = np.zeros((dst_h, dst_w, 4), dtype=np.uint8)
    valid = wa >= 122.0
    out[valid, :3] = np.clip(np.round(warped[:, :, :3][valid] / np.maximum(1e-4, wa[valid, None] / 255.0)), 0, 255).astype(np.uint8)
    out[valid, 3] = 255
    return out


def downsample_nxn_ink_preserving(
    hd_rgba: np.ndarray,
    factor: int = 3,
    accent_kind: str = "amber",
) -> np.ndarray:
    """
    Exact NxN -> 1x1 outline-preserving pixel downsampler (factor in {1, 2, 3}).
    Protects crisp black comic ink lines, thin joints, and theme accent colors.
    """
    if factor <= 1:
        out = hd_rgba.copy()
        op = out[:, :, 3] >= 128
        out[~op] = 0
        out[op, 3] = 255
        return out

    hh, hw = hd_rgba.shape[:2]
    pw, ph = hw // factor, hh // factor
    hd_crop = hd_rgba[: ph * factor, : pw * factor]
    n_sub = factor * factor
    blocks = hd_crop.reshape(ph, factor, pw, factor, 4).transpose(0, 2, 1, 3, 4).reshape(ph, pw, n_sub, 4)
    op_mask = blocks[:, :, :, 3] >= 128
    op_cnt = np.sum(op_mask, axis=2)

    out = np.zeros((ph, pw, 4), dtype=np.uint8)
    solid_thresh = 4 if factor == 3 else max(2, n_sub // 2)
    ink_thresh = 2 if factor == 3 else 1
    acc_thresh = 2 if factor == 3 else 1
    is_solid = op_cnt >= solid_thresh

    rgb_f = blocks[:, :, :, :3].astype(np.float32)
    lum = 0.299 * rgb_f[:, :, :, 0] + 0.587 * rgb_f[:, :, :, 1] + 0.114 * rgb_f[:, :, :, 2]

    is_ink_sub = op_mask & (lum < 48.0)
    ink_cnt = np.sum(is_ink_sub, axis=2)

    r_s, g_s, b_s = rgb_f[:, :, :, 0], rgb_f[:, :, :, 1], rgb_f[:, :, :, 2]
    is_crimson = op_mask & ((r_s - np.maximum(g_s, b_s)) > 35.0) & (r_s > 95.0)
    is_amber = op_mask & (r_s > 160.0) & (g_s > 80.0) & (b_s < 85.0) & ((r_s - b_s) > 90.0)
    is_verdigris = op_mask & (g_s > r_s + 14.0) & (g_s > 85.0) & ((b_s > 70.0) | (r_s > 110.0))
    if accent_kind == "verdigris":
        is_acc_sub = is_verdigris | is_amber
    elif accent_kind == "crimson":
        is_acc_sub = is_crimson | is_amber
    else:
        is_acc_sub = is_amber | is_crimson | is_verdigris
    acc_cnt = np.sum(is_acc_sub, axis=2)

    is_boundary = op_cnt < n_sub
    lum_hi = np.max(np.where(op_mask, lum, 0.0), axis=2)
    lum_lo = np.min(np.where(op_mask, lum, 255.0), axis=2)
    contrast = lum_hi - lum_lo

    choose_ink = is_solid & (ink_cnt >= ink_thresh) & (is_boundary | (contrast > 38.0) | (ink_cnt >= solid_thresh))
    choose_acc = is_solid & (~choose_ink) & (acc_cnt >= acc_thresh)

    op_w = op_mask[..., None].astype(np.float32)
    mean_rgb = np.sum(rgb_f * op_w, axis=2) / np.maximum(1.0, op_cnt[..., None].astype(np.float32))
    dist_mean = np.sum((rgb_f - mean_rgb[:, :, None, :]) ** 2, axis=3)
    dist_mean = np.where(op_mask, dist_mean, 1e12)
    medoid_idx = np.argmin(dist_mean, axis=2)

    ink_idx = np.argmin(np.where(is_ink_sub, lum, 1e9), axis=2)
    chroma = np.max(rgb_f, axis=3) - np.min(rgb_f, axis=3)
    acc_idx = np.argmax(np.where(is_acc_sub, chroma, -1e9), axis=2)

    final_idx = np.where(choose_ink, ink_idx, np.where(choose_acc, acc_idx, medoid_idx))
    iy, ix = np.meshgrid(np.arange(ph), np.arange(pw), indexing="ij")
    out[is_solid, :3] = blocks[iy, ix, final_idx, :3][is_solid]
    out[is_solid, 3] = 255
    return out


# ==============================================================================
# CIELAB Palette Quantization
# ==============================================================================

def _kmeans_rgb(pts: np.ndarray, k: int) -> np.ndarray:
    if len(pts) == 0 or k <= 0:
        return np.zeros((0, 3), dtype=np.uint8)
    if len(pts) <= k:
        return pts[:k].astype(np.uint8)
    lab = rgb_to_lab(pts.reshape(-1, 1, 3)).reshape(-1, 3)
    criteria = (cv2.TERM_CRITERIA_EPS + cv2.TERM_CRITERIA_MAX_ITER, 25, 0.5)
    cv2.setRNGSeed(42)
    _, _, centers_lab = cv2.kmeans(lab, k, None, criteria, 3, cv2.KMEANS_PP_CENTERS)
    c_rgb = cv2.cvtColor(
        np.clip(centers_lab, 0, 255).astype(np.uint8).reshape(1, -1, 3), cv2.COLOR_LAB2RGB
    ).reshape(-1, 3)
    return c_rgb


def build_palette(
    images_rgba: List[np.ndarray],
    palette_size: int = 24,
    accent_kind: str = "amber",
) -> np.ndarray:
    pts = []
    for im in images_rgba:
        op = im[:, :, 3] >= 128
        if np.any(op):
            pts.append(im[op][:, :3])
    if not pts:
        return np.array([[14, 14, 18], [180, 180, 190]], dtype=np.uint8)
    all_rgb = np.concatenate(pts, axis=0)
    if len(all_rgb) > 90000:
        all_rgb = all_rgb[:: max(1, len(all_rgb) // 90000)]

    f = all_rgb.astype(np.float32)
    lum = 0.299 * f[:, 0] + 0.587 * f[:, 1] + 0.114 * f[:, 2]

    parts = []
    # Reserve 2 crisp ink slots
    ink_pts = all_rgb[lum < 48.0]
    if len(ink_pts) > 15:
        parts.append(_kmeans_rgb(ink_pts, 2))
    else:
        parts.append(np.array([[14, 14, 18], [32, 32, 38]], dtype=np.uint8))

    # Reserve up to 4 accent slots
    if accent_kind == "crimson":
        acc_mask = ((f[:, 0] - f[:, 2]) > 16.0) & (f[:, 0] > f[:, 1] + 6.0) & (f[:, 0] > 65.0)
    elif accent_kind == "verdigris":
        acc_mask = ((f[:, 1] - f[:, 0]) > 14.0) & (f[:, 1] > 75.0) & ((f[:, 2] > 60.0) | (f[:, 0] > 100.0))
    elif accent_kind == "moss_amber":
        acc_mask = (
            ((f[:, 0] > 155.0) & (f[:, 1] > 80.0) & ((f[:, 0] - f[:, 2]) > 70.0))
            | ((f[:, 1] - f[:, 2] > 14.0) & (f[:, 1] > f[:, 0]))
        )
    else:
        acc_mask = (f[:, 0] > 155.0) & (f[:, 1] > 80.0) & ((f[:, 0] - f[:, 2]) > 75.0)

    acc_pts = all_rgb[acc_mask]
    n_acc = min(4, max(0, palette_size - 6))
    used_acc = 0
    if len(acc_pts) > 15 and n_acc > 0:
        parts.append(_kmeans_rgb(acc_pts, n_acc))
        used_acc = n_acc

    main_k = max(2, palette_size - len(parts[0]) - used_acc)
    body_pts = all_rgb[lum >= 38.0]
    if len(body_pts) < main_k * 4:
        body_pts = all_rgb
    parts.append(_kmeans_rgb(body_pts, main_k))

    pal = np.concatenate(parts, axis=0)
    p_lum = 0.299 * pal[:, 0] + 0.587 * pal[:, 1] + 0.114 * pal[:, 2]
    return pal[np.argsort(p_lum)]


def apply_palette_rgba(rgba: np.ndarray, palette_rgb: np.ndarray) -> np.ndarray:
    out = rgba.copy()
    op = rgba[:, :, 3] >= 128
    if not np.any(op):
        return out
    px_lab = rgb_to_lab(rgba[op][:, :3].reshape(-1, 1, 3)).reshape(-1, 3)
    pal_lab = rgb_to_lab(palette_rgb.reshape(-1, 1, 3)).reshape(-1, 3)
    dists = np.sum((px_lab[:, None, :] - pal_lab[None, :, :]) ** 2, axis=2)
    nearest = np.argmin(dists, axis=1)
    mapped = np.zeros_like(rgba[:, :, :3])
    mapped[op] = palette_rgb[nearest]
    out[:, :, :3] = mapped
    return out


# ==============================================================================
# Dijkstra / DP Seam Quilting (2D Toroidal, 1D Trims, 21:9 Cylindrical Parallax)
# ==============================================================================

def _dp_vertical_seam(cost: np.ndarray, smooth_w: float = 900.0) -> np.ndarray:
    """Find minimum-cost continuous seam x(y) across an (H, OV) overlap cost matrix."""
    h, ov = cost.shape
    dp = np.zeros_like(cost, dtype=np.float64)
    back = np.zeros((h, ov), dtype=np.int32)
    dp[0] = cost[0]
    xs = np.arange(ov)
    for y in range(1, h):
        prev = dp[y - 1]
        for dx in (-1, 0, 1):
            pass
        # Vectorized 3-neighbor min
        p_left = np.empty(ov, dtype=np.float64)
        p_left[0] = 1e18
        p_left[1:] = prev[:-1] + smooth_w
        p_mid = prev
        p_right = np.empty(ov, dtype=np.float64)
        p_right[-1] = 1e18
        p_right[:-1] = prev[1:] + smooth_w

        cand = np.stack([p_left, p_mid, p_right], axis=0)
        best_dir = np.argmin(cand, axis=0)
        dp[y] = cost[y] + cand[best_dir, xs]
        back[y] = xs + (best_dir - 1)

    seam = np.zeros(h, dtype=np.int32)
    seam[h - 1] = int(np.argmin(dp[h - 1]))
    for y in range(h - 2, -1, -1):
        seam[y] = int(np.clip(back[y + 1, seam[y + 1]], 0, ov - 1))
    return seam


def _dp_stitch_h(img: np.ndarray, out_w: int, ov: int, is_rgba: bool = False) -> np.ndarray:
    """
    Given img of shape (H, out_w + ov, C), stitch left overlap [0:ov] with
    right overlap [out_w:out_w+ov] along an optimal DP seam so result[:, :out_w]
    wraps seamlessly across x = out_w - 1 -> x = 0.
    """
    h = img.shape[0]
    a = img[:, :ov].astype(np.float32)
    b = img[:, out_w: out_w + ov].astype(np.float32)

    diff = np.sum((a[:, :, :3] - b[:, :, :3]) ** 2, axis=2)
    if is_rgba and img.shape[2] == 4:
        # Strongly penalize mismatched foreground/transparent silhouette along cut!
        a_alpha = (a[:, :, 3] >= 128).astype(np.float32)
        b_alpha = (b[:, :, 3] >= 128).astype(np.float32)
        diff += np.abs(a_alpha - b_alpha) * 180000.0
    else:
        # Slight bias toward cutting along dark ink mortar lines
        lum_avg = 0.5 * (np.mean(a[:, :, :3], axis=2) + np.mean(b[:, :, :3], axis=2))
        diff += np.maximum(0.0, lum_avg - 36.0) * 18.0

    # Keep seam safely away from extreme 0 / ov-1 edges
    diff[:, :3] += 50000.0
    diff[:, -3:] += 50000.0
    seam = _dp_vertical_seam(diff)

    out = img[:, :out_w].copy().astype(np.float32)
    for y in range(h):
        sx = int(seam[y])
        # Replace [0..sx) with B (whose neighbor before x=0 is img[:, out_w-1]), feather across 3px
        if sx > 0:
            out[y, :sx] = b[y, :sx]
        for d in range(-2, 3):
            xx = sx + d
            if 0 <= xx < ov:
                w_a = (d + 2.5) / 5.0
                out[y, xx] = w_a * a[y, xx] + (1.0 - w_a) * b[y, xx]

    if is_rgba and img.shape[2] == 4:
        res = np.clip(np.round(out), 0, 255).astype(np.uint8)
        res[:, :, 3] = np.where(res[:, :, 3] >= 128, 255, 0).astype(np.uint8)
        res[res[:, :, 3] == 0, :3] = 0
        return res
    return np.clip(np.round(out), 0, 255).astype(np.uint8)


def toroidal_seam_quilt_2d(rgb: np.ndarray, out_size: int, overlap_frac: float = 0.16, margin_crop: float = 0.04) -> np.ndarray:
    """
    Create a strictly 2D-periodic square texture of size (out_size, out_size)
    with seamless wrap-around along both X and Y axes.
    """
    sh, sw = rgb.shape[:2]
    my, mx = int(sh * margin_crop), int(sw * margin_crop)
    cropped = rgb[my: sh - my, mx: sw - mx]
    ov = max(12, int(round(out_size * overlap_frac)))
    big = cv2.resize(cropped, (out_size + ov, out_size + ov), interpolation=cv2.INTER_AREA)

    # 1. Horizontal seam quilt -> (out_size + ov, out_size, 3)
    h_stitched = _dp_stitch_h(big, out_size, ov, is_rgba=False)
    # 2. Vertical seam quilt by transposing H<->W -> (out_size, out_size, 3)
    v_trans = h_stitched.transpose(1, 0, 2)
    v_stitched = _dp_stitch_h(v_trans, out_size, ov, is_rgba=False)
    return v_stitched.transpose(1, 0, 2)


def make_1d_periodic_h(rgba: np.ndarray, target_w: int, ov_frac: float = 0.20) -> np.ndarray:
    """Make an RGBA horizontal band seamlessly tileable along X at period `target_w`."""
    sh, sw = rgba.shape[:2]
    ov = max(10, int(round(target_w * ov_frac)))
    big = premult_resize_rgba(rgba, target_w + ov, sh)
    return _dp_stitch_h(big, target_w, ov, is_rgba=True)


def make_1d_periodic_v(rgba: np.ndarray, target_h: int, ov_frac: float = 0.20) -> np.ndarray:
    """Make an RGBA vertical band seamlessly tileable along Y at period `target_h`."""
    trans = rgba.transpose(1, 0, 2)
    stitched = make_1d_periodic_h(trans, target_h, ov_frac=ov_frac)
    return stitched.transpose(1, 0, 2)


def cylindrical_seam_heal_1d(rgba: np.ndarray, target_w: int, target_h: int, is_rgba: bool = True, ov_frac: float = 0.12) -> np.ndarray:
    """
    Heal horizontal wrap seam (x=0 <-> x=W-1) on a 21:9 parallax layer by resizing
    slightly wider (target_w + ov), running DP minimum-gradient seam quilting across
    the wrap boundary (preferring solid pillars or empty sky on transparent Mid layers),
    and blending smoothly so the final (target_w x target_h) layer tiles infinitely.
    """
    ov = max(16, int(round(target_w * ov_frac)))
    if is_rgba:
        big = premult_resize_rgba(rgba, target_w + ov, target_h)
        stitched = _dp_stitch_h(big, target_w, ov, is_rgba=True)
    else:
        big = cv2.resize(rgba[:, :, :3], (target_w + ov, target_h), interpolation=cv2.INTER_AREA)
        healed = _dp_stitch_h(big, target_w, ov, is_rgba=False)
        # Apply gentle 24px cosine polish centered on seam area? Wait: _dp_stitch_h puts seam around [0..ov],
        # and x=target_w-1 <-> x=0 are natively consecutive pixels! Let's apply gentle feather near seam edge.
        stitched = np.zeros((target_h, target_w, 4), dtype=np.uint8)
        stitched[:, :, :3] = healed
        stitched[:, :, 3] = 255
    return stitched


# ==============================================================================
# Dual-Grid 4-Quadrant 47-RuleTile Synthesis
# ==============================================================================

def _harmonize_lab_toward(src_rgba: np.ndarray, ref_rgb: np.ndarray, strength: float = 0.35) -> np.ndarray:
    """Gently harmonize island stone median lightness/chroma toward terrain_fill without losing coping hue."""
    op = src_rgba[:, :, 3] >= 128
    if not np.any(op):
        return src_rgba.copy()
    src_lab = rgb_to_lab(src_rgba[:, :, :3])
    ref_lab = rgb_to_lab(ref_rgb)
    src_med = np.median(src_lab[op], axis=0)
    ref_med = np.median(ref_lab.reshape(-1, 3), axis=0)
    delta = (ref_med - src_med) * float(strength)
    # Keep hue accents strong; mostly harmonize lightness L and half of a/b
    delta[1] *= 0.65
    delta[2] *= 0.65
    shifted = np.clip(src_lab + delta[None, None, :], 0.0, 255.0).astype(np.uint8)
    out_rgb = cv2.cvtColor(shifted, cv2.COLOR_LAB2RGB)
    out = src_rgba.copy()
    out[op, :3] = out_rgb[op]
    return out


def _flatten_bottom_arch(bot_strip_rgba: np.ndarray) -> np.ndarray:
    """
    For Theme 03 arched bottom edge, slide each column downward so its bottom silhouette
    rests flush along the strip bottom, turning an arch curve into a flat continuous underside trim
    while preserving natural 1-3px stone chip variation.
    """
    h, w = bot_strip_rgba.shape[:2]
    out = np.zeros_like(bot_strip_rgba)
    op = bot_strip_rgba[:, :, 3] >= 128
    y_bots = []
    for x in range(w):
        ys = np.where(op[:, x])[0]
        if len(ys) > 0:
            y_bots.append(int(ys.max()))
    if not y_bots:
        return bot_strip_rgba.copy()
    median_y = int(np.median(y_bots))
    # Smooth baseline slightly so local 1-2px chips stay natural
    y_arr = np.array([int(np.where(op[:, x])[0].max()) if np.any(op[:, x]) else median_y for x in range(w)], dtype=np.float32)
    y_smooth = ndimage.gaussian_filter1d(y_arr, sigma=18.0)

    for x in range(w):
        shift = int(round((h - 3) - y_smooth[x]))
        if shift == 0:
            out[:, x] = bot_strip_rgba[:, x]
        elif shift > 0:
            out[shift:, x] = bot_strip_rgba[: h - shift, x]
            # Fill top exposed strip with top-most pixels of that column
            out[:shift, x] = bot_strip_rgba[0:1, x]
        else:
            sh = -shift
            out[: h - sh, x] = bot_strip_rgba[sh:, x]
    return out


def _straighten_top_edge(top_strip_rgba: np.ndarray) -> np.ndarray:
    """Flatten minor trapezoidal perspective slope on Theme 02 top coping edge."""
    h, w = top_strip_rgba.shape[:2]
    op = top_strip_rgba[:, :, 3] >= 128
    y_arr = np.array([int(np.where(op[:, x])[0].min()) if np.any(op[:, x]) else 2 for x in range(w)], dtype=np.float32)
    y_smooth = ndimage.gaussian_filter1d(y_arr, sigma=16.0)
    out = np.zeros_like(top_strip_rgba)
    for x in range(w):
        shift = int(round(1.0 - y_smooth[x]))
        if shift == 0:
            out[:, x] = top_strip_rgba[:, x]
        elif shift > 0:
            out[shift:, x] = top_strip_rgba[: h - shift, x]
        else:
            sh = -shift
            out[: h - sh, x] = top_strip_rgba[sh:, x]
            out[h - sh:, x] = top_strip_rgba[h - 1: h, x]
    return out


def extract_terrain_components(
    terrain_fill_rgb: np.ndarray,
    terrain_island_raw: np.ndarray,
    theme_cfg: dict,
    S: int,
) -> dict:
    """
    Extract inner 2D-periodic tile (S x S), 4 edge trims (S x S each composited on inner),
    and 4 convex corner quadrants (S/2 x S/2) from terrain_fill & terrain_island.
    """
    # 1. Inner brick patch (S x S) strictly 2D-periodic at period S!
    # Take center ~45% crop of terrain_fill (~4.5 brick courses -> crisp readable medieval bricks at 32px)
    fh, fw = terrain_fill_rgb.shape[:2]
    crop_f = terrain_fill_rgb[int(fh * 0.24): int(fh * 0.72), int(fw * 0.24): int(fw * 0.72)]
    inner_rgb = toroidal_seam_quilt_2d(crop_f, S, overlap_frac=0.20, margin_crop=0.0)
    inner_tile = np.zeros((S, S, 4), dtype=np.uint8)
    inner_tile[:, :, :3] = inner_rgb
    inner_tile[:, :, 3] = 255

    # Also produce 4x4 (16 random-looking periodic interior tiles) from full terrain_fill
    fill_4x4_rgb = toroidal_seam_quilt_2d(terrain_fill_rgb, 4 * S, overlap_frac=0.16, margin_crop=0.04)

    # 2. Key & normalize terrain_island
    isl = tight_crop_rgba(key_neon_green(terrain_island_raw, protect_green_interior=theme_cfg["protect_green_interior"]))
    isl = _harmonize_lab_toward(isl, inner_rgb, strength=0.35)
    ih, iw = isl.shape[:2]
    half = S // 2

    # Trim thicknesses at tile scale S (kept strictly < half = 0.5*S so quadrant seams stay pure inner_tile!)
    top_h = max(6, int(round(0.32 * S)))      # ~31px @ S=96 -> ~10px @ 32px
    bot_h = max(6, int(round(0.25 * S)))      # ~24px @ S=96 -> ~8px @ 32px
    side_w = max(6, int(round(0.27 * S)))     # ~26px @ S=96 -> ~9px @ 32px

    # Source trim slices from interior spans avoiding corner transitions
    cx0, cx1 = int(iw * 0.16), int(iw * 0.84)
    cy0, cy1 = int(ih * 0.16), int(ih * 0.84)

    raw_top = isl[: int(ih * 0.15), cx0:cx1].copy()
    if theme_cfg.get("top_straighten"):
        raw_top = _straighten_top_edge(raw_top)
    raw_bot = isl[int(ih * 0.84):, cx0:cx1].copy()
    if theme_cfg.get("bottom_arch_flatten"):
        raw_bot = _flatten_bottom_arch(raw_bot)
    raw_left = isl[cy0:cy1, : int(iw * 0.16)].copy()
    raw_right = isl[cy0:cy1, int(iw * 0.84):].copy()

    # Resize each edge trim cleanly to target band thickness and make 1D-periodic with period S
    top_band = make_1d_periodic_h(premult_resize_rgba(raw_top, S, top_h), S)
    bot_band = make_1d_periodic_h(premult_resize_rgba(raw_bot, S, bot_h), S)
    left_band = make_1d_periodic_v(premult_resize_rgba(raw_left, side_w, S), S)
    right_band = make_1d_periodic_v(premult_resize_rgba(raw_right, side_w, S), S)

    def _overlay_trim(base: np.ndarray, trim: np.ndarray, edge: str) -> np.ndarray:
        res = base.copy()
        th, tw = trim.shape[:2]
        feather = max(2, S // 32)
        if edge == "top":
            op = trim[:, :, 3] >= 128
            for x in range(S):
                ys = np.where(op[:, x])[0]
                top_y = int(ys[0]) if len(ys) > 0 else 0
                res[:top_y, x] = 0
                if top_y < th:
                    mask_col = op[top_y:th, x]
                    res[top_y:th, x][mask_col] = trim[top_y:th, x][mask_col]
            for f_i in range(feather):
                yy_f = th - 1 - f_i
                if 0 <= yy_f < S:
                    w_t = (f_i + 1) / float(feather + 1)
                    res[yy_f, :, :3] = np.clip(
                        w_t * res[yy_f, :, :3].astype(np.float32) + (1.0 - w_t) * base[yy_f, :, :3].astype(np.float32),
                        0, 255,
                    ).astype(np.uint8)
        elif edge == "bottom":
            y_start = S - th
            op = trim[:, :, 3] >= 128
            for x in range(S):
                ys = np.where(op[:, x])[0]
                bot_y = int(ys[-1]) if len(ys) > 0 else th - 1
                if y_start + bot_y + 1 < S:
                    res[y_start + bot_y + 1:, x] = 0
                mask_col = op[: bot_y + 1, x]
                res[y_start: y_start + bot_y + 1, x][mask_col] = trim[: bot_y + 1, x][mask_col]
            for f_i in range(feather):
                yy_f = y_start + f_i
                if 0 <= yy_f < S:
                    w_t = (f_i + 1) / float(feather + 1)
                    res[yy_f, :, :3] = np.clip(
                        w_t * res[yy_f, :, :3].astype(np.float32) + (1.0 - w_t) * base[yy_f, :, :3].astype(np.float32),
                        0, 255,
                    ).astype(np.uint8)
        elif edge == "left":
            op = trim[:, :, 3] >= 128
            for y in range(S):
                xs = np.where(op[y, :])[0]
                lx = int(xs[0]) if len(xs) > 0 else 0
                res[y, :lx] = 0
                if lx < tw:
                    mask_row = op[y, lx:tw]
                    res[y, lx:tw][mask_row] = trim[y, lx:tw][mask_row]
            for f_i in range(feather):
                xx_f = tw - 1 - f_i
                if 0 <= xx_f < S:
                    w_t = (f_i + 1) / float(feather + 1)
                    res[:, xx_f, :3] = np.clip(
                        w_t * res[:, xx_f, :3].astype(np.float32) + (1.0 - w_t) * base[:, xx_f, :3].astype(np.float32),
                        0, 255,
                    ).astype(np.uint8)
        elif edge == "right":
            x_start = S - tw
            op = trim[:, :, 3] >= 128
            for y in range(S):
                xs = np.where(op[y, :])[0]
                rx = int(xs[-1]) if len(xs) > 0 else tw - 1
                if x_start + rx + 1 < S:
                    res[y, x_start + rx + 1:] = 0
                mask_row = op[y, : rx + 1]
                res[y, x_start: x_start + rx + 1][mask_row] = trim[y, : rx + 1][mask_row]
            for f_i in range(feather):
                xx_f = x_start + f_i
                if 0 <= xx_f < S:
                    w_t = (f_i + 1) / float(feather + 1)
                    res[:, xx_f, :3] = np.clip(
                        w_t * res[:, xx_f, :3].astype(np.float32) + (1.0 - w_t) * base[:, xx_f, :3].astype(np.float32),
                        0, 255,
                    ).astype(np.uint8)
        return res

    top_tile = _overlay_trim(inner_tile, top_band, "top")
    bot_tile = _overlay_trim(inner_tile, bot_band, "bottom")
    left_tile = _overlay_trim(inner_tile, left_band, "left")
    right_tile = _overlay_trim(inner_tile, right_band, "right")

    # 3. Extract 4 outer convex corner quadrants (half x half) and seam-blend into edge trims
    def _build_outer_corner(q_name: str) -> np.ndarray:
        if q_name == "TL":
            raw_c = isl[: int(ih * 0.24), : int(iw * 0.24)].copy()
            if theme_cfg.get("top_straighten"):
                # Align top-left corner drop cleanly to match top_band height
                raw_c = _straighten_top_edge(raw_c)
            base_q = inner_tile[:half, :half].copy()
            edge_h = top_tile[:half, :half]
            edge_v = left_tile[:half, :half]
        elif q_name == "TR":
            raw_c = isl[: int(ih * 0.24), int(iw * 0.76):].copy()
            if theme_cfg.get("top_straighten"):
                raw_c = _straighten_top_edge(raw_c)
            base_q = inner_tile[:half, half:].copy()
            edge_h = top_tile[:half, half:]
            edge_v = right_tile[:half, half:]
        elif q_name == "BL":
            raw_c = isl[int(ih * 0.76):, : int(iw * 0.24)].copy()
            base_q = inner_tile[half:, :half].copy()
            edge_h = bot_tile[half:, :half]
            edge_v = left_tile[half:, :half]
        else:  # BR
            raw_c = isl[int(ih * 0.76):, int(iw * 0.76):].copy()
            base_q = inner_tile[half:, half:].copy()
            edge_h = bot_tile[half:, half:]
            edge_v = right_tile[half:, half:]

        c_q = premult_resize_rgba(raw_c, half, half)
        # Keep carved exterior corner block from c_q, then feather interior region into inner_tile
        # AND seamlessly blend the two neighbor-facing boundaries (x_join and y_join) with edge_h and edge_v!
        out_q = base_q.copy().astype(np.float32)
        c_f = c_q.astype(np.float32)
        eh_f = edge_h.astype(np.float32)
        ev_f = edge_v.astype(np.float32)

        yy, xx = np.meshgrid(np.arange(half), np.arange(half), indexing="ij")
        # Blend outer corner stone over base_q near the exterior corner
        if q_name == "TL":
            dx, dy = xx, yy
            dist_h_join = half - 1 - xx  # approaches 0 near right side -> blend to top_tile
            dist_v_join = half - 1 - yy  # approaches 0 near bottom side -> blend to left_tile
        elif q_name == "TR":
            dx, dy = half - 1 - xx, yy
            dist_h_join = xx             # approaches 0 near left side -> blend to top_tile
            dist_v_join = half - 1 - yy
        elif q_name == "BL":
            dx, dy = xx, half - 1 - yy
            dist_h_join = half - 1 - xx
            dist_v_join = yy
        else:
            dx, dy = half - 1 - xx, half - 1 - yy
            dist_h_join = xx
            dist_v_join = yy

        in_corner_trim = (dx < side_w) | (dy < (top_h if "T" in q_name else bot_h))
        # Use corner graphic inside the trim L-band, fade smoothly to base_q inward
        out_q[in_corner_trim & (c_q[:, :, 3] >= 128)] = c_f[in_corner_trim & (c_q[:, :, 3] >= 128)]
        # Preserve exterior rounded/chipped transparent corner notch!
        ext_transp = (dx < side_w // 2) & (dy < (top_h if "T" in q_name else bot_h) // 2) & (c_q[:, :, 3] < 128)
        out_q[ext_transp] = 0.0

        # Smooth 5px boundary lock onto edge_h (to ensure 100% neighbor continuity!) and edge_v
        band_px = max(4, S // 12)
        w_h = np.clip(1.0 - dist_h_join / float(band_px), 0.0, 1.0)
        w_v = np.clip(1.0 - dist_v_join / float(band_px), 0.0, 1.0)
        # Only blend alpha-opaque or matched boundary
        out_q = out_q * (1.0 - w_h[..., None]) + eh_f * w_h[..., None]
        out_q = out_q * (1.0 - w_v[..., None]) + ev_f * w_v[..., None]

        res = np.clip(np.round(out_q), 0, 255).astype(np.uint8)
        res[:, :, 3] = np.where(res[:, :, 3] >= 128, 255, 0).astype(np.uint8)
        res[res[:, :, 3] == 0, :3] = 0
        return res

    # 4. Build 4 inner concave corner quadrants (half x half) for (V=1, H=1, D=0)
    def _build_concave_corner(q_name: str) -> np.ndarray:
        if q_name == "TL":
            base_q = inner_tile[:half, :half].copy()
            eh = top_tile[:half, half:]     # left edge of right tile = top_tile
            ev = left_tile[half:, :half]    # top edge of bottom tile = left_tile
            h_band_t = top_h
            yy, xx = np.meshgrid(np.arange(half), np.arange(half), indexing="ij")
            dx, dy = xx, yy
        elif q_name == "TR":
            base_q = inner_tile[:half, half:].copy()
            eh = top_tile[:half, :half]
            ev = right_tile[half:, half:]
            h_band_t = top_h
            yy, xx = np.meshgrid(np.arange(half), np.arange(half), indexing="ij")
            dx, dy = half - 1 - xx, yy
        elif q_name == "BL":
            base_q = inner_tile[half:, :half].copy()
            eh = bot_tile[half:, half:]
            ev = left_tile[:half, :half]
            h_band_t = bot_h
            yy, xx = np.meshgrid(np.arange(half), np.arange(half), indexing="ij")
            dx, dy = xx, half - 1 - yy
        else:
            base_q = inner_tile[half:, half:].copy()
            eh = bot_tile[half:, :half]
            ev = right_tile[:half, half:]
            h_band_t = bot_h
            yy, xx = np.meshgrid(np.arange(half), np.arange(half), indexing="ij")
            dx, dy = half - 1 - xx, half - 1 - yy

        # Miter ev (touches top/bottom neighbor at dy=0) & eh (touches left/right neighbor at dx=0)
        # so ALL shared edge boundaries match neighboring RuleTiles pixel-for-pixel!
        out_q = base_q.copy().astype(np.float32)
        u = dx / float(max(1, side_w))
        v = dy / float(max(1, h_band_t))
        in_miter_h = (dy < h_band_t) & (dx < side_w) & (v >= u) & (eh[:, :, 3] >= 128)
        in_miter_v = (dy < h_band_t) & (dx < side_w) & (u > v) & (ev[:, :, 3] >= 128)
        out_q[in_miter_h] = eh[in_miter_h].astype(np.float32)
        out_q[in_miter_v] = ev[in_miter_v].astype(np.float32)

        # Crisp dark ink miter ridge & tight corner AO (0.80x at vertex fading within 0.45*half)
        miter_diag = (dx < side_w) & (dy < h_band_t) & (np.abs(u - v) < 0.08)
        out_q[miter_diag, :3] *= 0.50
        dist_vtx = np.sqrt((dx / float(max(1, half))) ** 2 + (dy / float(max(1, half))) ** 2)
        ao = np.clip(0.80 + 0.20 * (dist_vtx / 0.48), 0.80, 1.0)
        out_q[:, :, :3] *= ao[..., None]
        res = np.clip(np.round(out_q), 0, 255).astype(np.uint8)
        res[:, :, 3] = 255
        return res

    quads = {
        "TL": {
            "outer": _build_outer_corner("TL"),
            "h_edge": top_tile[:half, :half],
            "v_edge": left_tile[:half, :half],
            "inner": inner_tile[:half, :half],
            "concave": _build_concave_corner("TL"),
        },
        "TR": {
            "outer": _build_outer_corner("TR"),
            "h_edge": top_tile[:half, half:],
            "v_edge": right_tile[:half, half:],
            "inner": inner_tile[:half, half:],
            "concave": _build_concave_corner("TR"),
        },
        "BL": {
            "outer": _build_outer_corner("BL"),
            "h_edge": bot_tile[half:, :half],
            "v_edge": left_tile[half:, :half],
            "inner": inner_tile[half:, :half],
            "concave": _build_concave_corner("BL"),
        },
        "BR": {
            "outer": _build_outer_corner("BR"),
            "h_edge": bot_tile[half:, half:],
            "v_edge": right_tile[half:, half:],
            "inner": inner_tile[half:, half:],
            "concave": _build_concave_corner("BR"),
        },
    }
    return {
        "inner_tile": inner_tile,
        "fill_4x4_rgb": fill_4x4_rgb,
        "quads": quads,
    }


def synthesize_47_ruletile_sheet(comps: dict, S: int) -> Tuple[np.ndarray, float]:
    """
    Assemble the 8x6 supersampled 47-RuleTile sheet and verify edge continuity error.
    """
    half = S // 2
    sheet = np.zeros((6 * S, 8 * S, 4), dtype=np.uint8)
    quads = comps["quads"]

    def pick_quad(q_name: str, v_nbr: int, h_nbr: int, d_nbr: Optional[int]) -> np.ndarray:
        qset = quads[q_name]
        if v_nbr == 0 and h_nbr == 0:
            return qset["outer"]
        if v_nbr == 0 and h_nbr == 1:
            return qset["h_edge"]
        if v_nbr == 1 and h_nbr == 0:
            return qset["v_edge"]
        if d_nbr == 0:
            return qset["concave"]
        return qset["inner"]

    tile_imgs = []
    for sp in RULETILE_47_SPECS:
        n, e, s, w = sp["N"], sp["E"], sp["S"], sp["W"]
        tl = pick_quad("TL", n, w, sp["NW"])
        tr = pick_quad("TR", n, e, sp["NE"])
        bl = pick_quad("BL", s, w, sp["SW"])
        br = pick_quad("BR", s, e, sp["SE"])
        tile = np.zeros((S, S, 4), dtype=np.uint8)
        tile[:half, :half] = tl
        tile[:half, half:] = tr
        tile[half:, :half] = bl
        tile[half:, half:] = br
        tile_imgs.append(tile)

        r, c = sp["grid_row"], sp["grid_col"]
        sheet[r * S: (r + 1) * S, c * S: (c + 1) * S] = tile

    # Cell 47 (slot [5,7]): copy of pure interior fill tile for neat rectangular 8x6 sheet
    sheet[5 * S: 6 * S, 7 * S: 8 * S] = comps["inner_tile"]

    # Measure average horizontal seam mismatch across compatible pairs where E=1 matches W=1
    seam_errs = []
    idx_solid = 46
    solid_t = tile_imgs[idx_solid]
    for sp, t in zip(RULETILE_47_SPECS, tile_imgs):
        if sp["N"] == 1 and sp["S"] == 1 and sp["E"] == 1 and sp["NE"] == 1 and sp["SE"] == 1:
            e_col = t[:, -1, :3].astype(np.float32)
            w_col = solid_t[:, 0, :3].astype(np.float32)
            seam_errs.append(float(np.sqrt(np.mean((e_col - w_col) ** 2))))
    mean_seam_rmse = float(np.mean(seam_errs)) if seam_errs else 0.0
    return sheet, mean_seam_rmse


# ==============================================================================
# 42%-Luminance Clamped Background Walls & Fake AO
# ==============================================================================

def synthesize_background_walls(
    fg_tile_sample: np.ndarray,
    fill_raw_rgb: np.ndarray,
    bg_wall_raw_rgb: np.ndarray,
    ambient_hex: str,
    S: int,
    factor: int,
    accent_kind: str,
    is_hd: bool = True,
) -> Tuple[np.ndarray, np.ndarray, float]:
    """
    Generate BOTH at crisp 0.5x half-scale brick/panel density:
      1. bg_wall_plain_16 (4x4 masonry at 2x brick density, clamped to ~44% FG luminance)
      2. bg_wall_panel_2x2 (2x2 intact Gothic arch/tracery/alcove module, half old 4x4 size)
    """
    fg_op = fg_tile_sample[:, :, 3] >= 128
    fg_lab = rgb_to_lab(fg_tile_sample[:, :, :3])
    fg_mean_L = float(np.mean(fg_lab[fg_op][:, 0]))
    target_mean_L = np.clip(0.44 * fg_mean_L, 20.0, 58.0)

    amb_rgb = hex_to_rgb(ambient_hex).reshape(1, 1, 3)
    amb_lab = rgb_to_lab(amb_rgb)[0, 0]

    def _clamp_wall(src_rgb: np.ndarray, contrast_scale: float = 0.72) -> np.ndarray:
        lab = rgb_to_lab(src_rgb)
        cur_mean_L = max(12.0, float(np.mean(lab[:, :, 0])))
        L_centered = (lab[:, :, 0] - cur_mean_L) * contrast_scale + target_mean_L
        lab[:, :, 0] = np.clip(L_centered, 8.0, target_mean_L * 1.48)
        # Gentle 38% atmospheric ambient tint so dark ink mortar & stone tone stay legible
        lab[:, :, 1] = lab[:, :, 1] * 0.62 + amb_lab[1] * 0.38
        lab[:, :, 2] = lab[:, :, 2] * 0.62 + amb_lab[2] * 0.38
        res_rgb = cv2.cvtColor(np.clip(lab, 0, 255).astype(np.uint8), cv2.COLOR_LAB2RGB)
        rgba = np.zeros((res_rgb.shape[0], res_rgb.shape[1], 4), dtype=np.uint8)
        rgba[:, :, :3] = res_rgb
        rgba[:, :, 3] = 255
        return rgba

    # 1. Plain 4x4 masonry at 0.5x scale (2x brick density): quilt fill_raw_rgb to 2S x 2S and tile 2x2
    half_sheet_rgb = toroidal_seam_quilt_2d(fill_raw_rgb, 2 * S, overlap_frac=0.16, margin_crop=0.04)
    plain_4x4_rgb = np.tile(half_sheet_rgb, (2, 2, 1))
    plain_hd = _clamp_wall(plain_4x4_rgb, contrast_scale=0.70)

    # 2. Intact Gothic blind-arch / tracery / crypt alcove module @ 2x2 tiles (2.0 x 2.0 Units)
    bay_rgb = toroidal_seam_quilt_2d(bg_wall_raw_rgb, 2 * S, overlap_frac=0.06, margin_crop=0.02)
    bay_hd = _clamp_wall(bay_rgb, contrast_scale=0.78)

    plain_px = downsample_nxn_ink_preserving(plain_hd, factor=factor, accent_kind=accent_kind)
    bay_px = downsample_nxn_ink_preserving(bay_hd, factor=factor, accent_kind=accent_kind)

    # Expanded HD dark palette (24 colors) prevents banding on 64px tiles
    bg_pal = build_palette([plain_px, bay_px], palette_size=24 if is_hd else 16, accent_kind=accent_kind)
    plain_q = apply_palette_rgba(plain_px, bg_pal)
    bay_q = apply_palette_rgba(bay_px, bg_pal)

    bg_mean_L = float(np.mean(rgb_to_lab(plain_q[:, :, :3])[:, :, 0]))
    ratio = bg_mean_L / max(1.0, fg_mean_L)
    return plain_q, bay_q, ratio


def build_fake_ao_sheet(tile_px: int) -> np.ndarray:
    """
    Create crisp 3-step pixel Fake AO shadow band tiles (4x3 grid of tile_px x tile_px):
      Row 0: Straight wall adjacency shadows [N_wall, E_wall, S_wall, W_wall]
      Row 1: Inner concave wall corner joins [NE, SE, SW, NW]
      Row 2: Outer wall corner nub shadows [NE, SE, SW, NW]
    """
    sheet = np.zeros((3 * tile_px, 4 * tile_px, 4), dtype=np.uint8)
    depth = max(4, (tile_px * 6) // 32)
    yy, xx = np.meshgrid(np.arange(tile_px), np.arange(tile_px), indexing="ij")

    def _dist_to_alpha(d: np.ndarray) -> np.ndarray:
        a = np.zeros((tile_px, tile_px), dtype=np.uint8)
        t1 = depth / 3.0
        t2 = 2.0 * depth / 3.0
        a[d < depth] = 36
        a[d < t2] = 78
        a[d < t1] = 142
        return a

    def _put(r: int, c: int, alpha: np.ndarray):
        cell = np.zeros((tile_px, tile_px, 4), dtype=np.uint8)
        cell[:, :, 0] = 8
        cell[:, :, 1] = 8
        cell[:, :, 2] = 12
        cell[:, :, 3] = alpha
        sheet[r * tile_px: (r + 1) * tile_px, c * tile_px: (c + 1) * tile_px] = cell

    # Row 0: wall is N (y=0), E (x=W-1), S (y=H-1), W (x=0)
    _put(0, 0, _dist_to_alpha(yy.astype(np.float32)))
    _put(0, 1, _dist_to_alpha((tile_px - 1 - xx).astype(np.float32)))
    _put(0, 2, _dist_to_alpha((tile_px - 1 - yy).astype(np.float32)))
    _put(0, 3, _dist_to_alpha(xx.astype(np.float32)))

    # Row 1: inner concave corners (two perpendicular walls meeting)
    _put(1, 0, _dist_to_alpha(np.minimum(yy, tile_px - 1 - xx).astype(np.float32)))
    _put(1, 1, _dist_to_alpha(np.minimum(tile_px - 1 - yy, tile_px - 1 - xx).astype(np.float32)))
    _put(1, 2, _dist_to_alpha(np.minimum(tile_px - 1 - yy, xx).astype(np.float32)))
    _put(1, 3, _dist_to_alpha(np.minimum(yy, xx).astype(np.float32)))

    # Row 2: outer corner nubs
    _put(2, 0, _dist_to_alpha(np.sqrt(yy ** 2 + (tile_px - 1 - xx) ** 2)))
    _put(2, 1, _dist_to_alpha(np.sqrt((tile_px - 1 - yy) ** 2 + (tile_px - 1 - xx) ** 2)))
    _put(2, 2, _dist_to_alpha(np.sqrt((tile_px - 1 - yy) ** 2 + xx ** 2)))
    _put(2, 3, _dist_to_alpha(np.sqrt(yy ** 2 + xx ** 2)))
    return sheet


# ==============================================================================
# Architectural & Prop Tangent-Space Normal Map Generation
# ==============================================================================

def _sobel_to_tangent_normal(height: np.ndarray, mask: np.ndarray, strength: float = 2.0, top_bevel_boost: Optional[np.ndarray] = None) -> np.ndarray:
    h, w = height.shape[:2]
    gx = cv2.Sobel(height.astype(np.float32), cv2.CV_32F, 1, 0, ksize=3) * 0.25
    gy = cv2.Sobel(height.astype(np.float32), cv2.CV_32F, 0, 1, ksize=3) * 0.25

    nx = -gx * strength
    ny = +gy * strength  # Unity +Y UP, opposite image row index
    if top_bevel_boost is not None:
        ny = ny + top_bevel_boost
    nz = np.ones_like(nx)
    norm = np.sqrt(nx * nx + ny * ny + nz * nz) + 1e-6
    nx /= norm
    ny /= norm
    nz /= norm

    nmap = np.zeros((h, w, 3), dtype=np.uint8)
    nmap[:, :, 0] = 128
    nmap[:, :, 1] = 128
    nmap[:, :, 2] = 255
    nmap[mask, 0] = np.clip(np.round((nx[mask] * 0.5 + 0.5) * 255.0), 0, 255).astype(np.uint8)
    nmap[mask, 1] = np.clip(np.round((ny[mask] * 0.5 + 0.5) * 255.0), 0, 255).astype(np.uint8)
    nmap[mask, 2] = np.clip(np.round((nz[mask] * 0.5 + 0.5) * 255.0), 0, 255).astype(np.uint8)
    return nmap


def generate_masonry_normal_map(
    rgba_sheet: np.ndarray,
    tile_px: int,
    ruletile_specs: Optional[List[dict]] = None,
    relief_scale: float = 1.0,
) -> np.ndarray:
    """
    Generate architectural normal map: dark ink mortar joints become recessed grooves
    (Height = 0), stone faces form crisp plateaus, and exposed walkable top edges
    (N=0 in RuleTile) receive a strong upward +Y normal bevel to catch lantern light.
    """
    h, w = rgba_sheet.shape[:2]
    mask = rgba_sheet[:, :, 3] >= 128
    rgb = rgba_sheet[:, :, :3].astype(np.float32) / 255.0
    lum = 0.299 * rgb[:, :, 0] + 0.587 * rgb[:, :, 1] + 0.114 * rgb[:, :, 2]

    # Detect mortar joints & ink cracks (low luminance OR local dark valley)
    is_mortar = (~mask) | (lum < 0.16)
    edt = ndimage.distance_transform_edt(~is_mortar).astype(np.float32)
    bevel_r = max(2.5, 4.0 * (float(tile_px) / 32.0))
    plateau = np.power(np.minimum(edt, bevel_r) / bevel_r, 0.65)
    lum_smooth = cv2.GaussianBlur(lum, (3, 3), 0.7)
    height = (plateau * 1.1 + lum_smooth * 0.30) * relief_scale

    top_boost = np.zeros((h, w), dtype=np.float32)
    if ruletile_specs is not None:
        rim_depth = max(2, int(round(3.5 * float(tile_px) / 32.0)))
        for sp in ruletile_specs:
            if sp["N"] == 0:
                r0 = sp["grid_row"] * tile_px
                c0 = sp["grid_col"] * tile_px
                sub_m = mask[r0: r0 + tile_px, c0: c0 + tile_px]
                for lx in range(tile_px):
                    ys = np.where(sub_m[:, lx])[0]
                    if len(ys) > 0:
                        ty = int(ys[0])
                        top_boost[r0 + ty: min(r0 + tile_px, r0 + ty + rim_depth), c0 + lx] = 0.85

    return _sobel_to_tangent_normal(height, mask, strength=1.85 * relief_scale, top_bevel_boost=top_boost)


def generate_prop_normal_map(rgba: np.ndarray, base_px: int = 48) -> np.ndarray:
    """Silhouette EDT dome + interior luminance relief matching character normal maps."""
    mask = rgba[:, :, 3] >= 128
    rgb = rgba[:, :, :3].astype(np.float32) / 255.0
    dome_r = 7.0 * max(1.0, float(base_px) / 48.0)
    edt = ndimage.distance_transform_edt(mask).astype(np.float32)
    dome = np.power(np.minimum(edt, dome_r) / dome_r, 0.62)
    lum = 0.299 * rgb[:, :, 0] + 0.587 * rgb[:, :, 1] + 0.114 * rgb[:, :, 2]
    lum_smooth = cv2.GaussianBlur(lum, (3, 3), 0.7)
    height = dome * 1.15 + lum_smooth * 0.22 * (edt > 1.2).astype(np.float32)
    return _sobel_to_tangent_normal(height, mask, strength=2.2)


# ==============================================================================
# Pixel Placement Helpers for Props & Structural Kit
# ==============================================================================

def _place_on_canvas_hd(
    rgba_crop: np.ndarray,
    hd_w: int,
    hd_h: int,
    align_x: str = "center",
    align_y: str = "bottom",
    target_h_hd: Optional[int] = None,
    target_w_hd: Optional[int] = None,
    pad_hd: int = 3,
) -> np.ndarray:
    sh, sw = rgba_crop.shape[:2]
    if target_h_hd is not None and target_w_hd is None:
        scale = min((hd_w - 2 * pad_hd) / max(1, sw), target_h_hd / max(1, sh))
    elif target_w_hd is not None and target_h_hd is None:
        scale = min(target_w_hd / max(1, sw), (hd_h - 2 * pad_hd) / max(1, sh))
    else:
        scale = min((hd_w - 2 * pad_hd) / max(1, sw), (hd_h - 2 * pad_hd) / max(1, sh))
    dw = max(1, int(round(sw * scale)))
    dh = max(1, int(round(sh * scale)))
    resized = premult_resize_rgba(rgba_crop, dw, dh)

    canvas = np.zeros((hd_h, hd_w, 4), dtype=np.uint8)
    if align_x == "center":
        ox = (hd_w - dw) // 2
    elif align_x == "left":
        ox = pad_hd
    else:
        ox = hd_w - pad_hd - dw

    if align_y == "bottom":
        oy = hd_h - dh
    elif align_y == "top":
        oy = 0
    else:
        oy = (hd_h - dh) // 2

    # Clip safely if needed
    sx0, sy0 = max(0, -ox), max(0, -oy)
    dx0, dy0 = max(0, ox), max(0, oy)
    cw = min(dw - sx0, hd_w - dx0)
    ch = min(dh - sy0, hd_h - dy0)
    if cw > 0 and ch > 0:
        canvas[dy0: dy0 + ch, dx0: dx0 + cw] = resized[sy0: sy0 + ch, sx0: sx0 + cw]
    return canvas


def _slice_door_debris(door_hd: np.ndarray, shard_px: int, factor: int) -> np.ndarray:
    """
    Partition the cracked heavy wooden door into 8 jagged wood-plank & iron-strap
    shards on a 4x2 sprite sheet (cell = shard_px x shard_px) with crisp ink borders.
    """
    cell_hd = shard_px * factor
    dh, dw = door_hd.shape[:2]
    # 4 vertical bands x 2 jagged columns with diagonal/stepped wood-splinter boundaries
    sheet_hd = np.zeros((2 * cell_hd, 4 * cell_hd, 4), dtype=np.uint8)
    yy, xx = np.meshgrid(np.arange(dh), np.arange(dw), indexing="ij")

    shards = []
    # Jagged wood-split mid-line along x (splinters roughly vertical)
    x_split = (dw * 0.50) + (dw * 0.14) * np.sin(yy * 0.11 + 0.4) + (dw * 0.06) * np.cos(yy * 0.29)
    # 4 horizontal-jagged fracture boundaries across height
    y_bounds = [0.0]
    for k in (0.24, 0.50, 0.76):
        yb = dh * k + (dh * 0.05) * np.sin(xx * 0.18 + k * 9.0) + (dh * 0.025) * np.cos(xx * 0.42)
        y_bounds.append(yb)
    y_bounds.append(float(dh))

    for row_i in range(4):
        y_lo = y_bounds[row_i]
        y_hi = y_bounds[row_i + 1]
        for col_i in range(2):
            if col_i == 0:
                reg = (yy >= y_lo) & (yy < y_hi) & (xx < x_split) & (door_hd[:, :, 3] >= 128)
            else:
                reg = (yy >= y_lo) & (yy < y_hi) & (xx >= x_split) & (door_hd[:, :, 3] >= 128)
            part = np.zeros_like(door_hd)
            part[reg] = door_hd[reg]
            # Add 2px dark comic ink edge along newly broken borders
            er = ndimage.binary_erosion(reg, iterations=max(1, factor))
            border_ink = reg & (~er)
            # Only darken newly exposed split border (where original door was also opaque)
            orig_er = ndimage.binary_erosion(door_hd[:, :, 3] >= 128, iterations=max(1, factor))
            new_break = border_ink & orig_er
            part[new_break, :3] = [18, 16, 18]
            cropped = tight_crop_rgba(part)
            shards.append(cropped)

    for idx, sc in enumerate(shards):
        r, c = idx // 4, idx % 4
        placed = _place_on_canvas_hd(sc, cell_hd, cell_hd, align_x="center", align_y="center", pad_hd=max(2, factor * 2))
        sheet_hd[r * cell_hd: (r + 1) * cell_hd, c * cell_hd: (c + 1) * cell_hd] = placed

    return downsample_nxn_ink_preserving(sheet_hd, factor=factor, accent_kind="amber")


def _compact_door_height(door_crop: np.ndarray) -> np.ndarray:
    """
    Vertically splice out the two plain tall plank spans on raw prop_wooden_door_cracked.jpg
    (~1:4.04 aspect) keeping top iron brace, entire middle jagged crack + twin iron bands,
    and bottom iron cap -> ~1:2.38 proportion so rivets stay circular at 1.0 x 2.0 Units.
    """
    h, w = door_crop.shape[:2]
    seg1 = door_crop[: int(0.18 * h)].copy()
    seg2 = door_crop[int(0.36 * h): int(0.65 * h)].copy()
    seg3 = door_crop[int(0.88 * h):].copy()

    def _vblend(top: np.ndarray, bot: np.ndarray, ov: int = 8) -> np.ndarray:
        ov = min(ov, top.shape[0] // 2, bot.shape[0] // 2)
        if ov <= 1:
            return np.concatenate([top, bot], axis=0)
        ta = top[-ov:].astype(np.float32)
        ba = bot[:ov].astype(np.float32)
        ws = np.linspace(0.0, 1.0, ov, dtype=np.float32)[:, None, None]
        mid = np.clip(np.round((1.0 - ws) * ta + ws * ba), 0, 255).astype(np.uint8)
        mid[:, :, 3] = np.where(mid[:, :, 3] >= 128, 255, 0).astype(np.uint8)
        mid[mid[:, :, 3] == 0, :3] = 0
        return np.concatenate([top[:-ov], mid, bot[ov:]], axis=0)

    joined = _vblend(seg1, seg2, ov=10)
    joined = _vblend(joined, seg3, ov=10)
    return joined


def _recess_parallax(rgba: np.ndarray, ambient_hex: str, is_far: bool) -> np.ndarray:
    """
    Gently pull far/mid parallax layers back into atmospheric depth so foreground
    terrain and characters stay razor-sharp without muddy blurring.
    """
    out = rgba.copy()
    op = out[:, :, 3] >= 128 if out.shape[2] == 4 else np.ones(out.shape[:2], dtype=bool)
    if not np.any(op):
        return out
    lab = rgb_to_lab(out[:, :, :3])
    amb_lab = rgb_to_lab(hex_to_rgb(ambient_hex).reshape(1, 1, 3))[0, 0]

    l_scale = 0.84 if is_far else 0.78
    fog_mix = 0.22 if is_far else 0.18
    # Keep dark silhouettes anchored, compress bright highlights
    lab[:, :, 0] = np.clip(lab[:, :, 0] * l_scale, 4.0, 220.0)
    lab[:, :, 1] = lab[:, :, 1] * (1.0 - fog_mix) + amb_lab[1] * fog_mix
    lab[:, :, 2] = lab[:, :, 2] * (1.0 - fog_mix) + amb_lab[2] * fog_mix
    rgb_new = cv2.cvtColor(np.clip(lab, 0, 255).astype(np.uint8), cv2.COLOR_LAB2RGB)
    out[:, :, :3] = np.where(op[..., None], rgb_new, out[:, :, :3])
    return out


# ==============================================================================
# Builders: Common Props + Structural Kit
# ==============================================================================

def build_common_assets(out_root: str, tile_px: int, ppu: int, factor: int) -> dict:
    print(f"\n=== [COMMON] Building Shared Props & Structural Kit (PPU={ppu}, tile={tile_px}px) ===")
    c_dir = os.path.join(out_root, "common")
    os.makedirs(c_dir, exist_ok=True)
    S = tile_px * factor
    mult = tile_px // 32  # 1 for PPU=32, 2 for PPU=64
    is_hd = tile_px >= 64

    info = {}

    # 1. Hunter Chest (Closed 1.0x0.75u, Opened 1.0x1.0u, Smashed 1.0x0.75u -> halved W & H!)
    raw_closed = load_rgb(os.path.join(RAW_DIR, "props", "prop_chest_closed.jpg"))
    raw_after = load_rgb(os.path.join(RAW_DIR, "props", "prop_chest_aftermath.jpg"))
    closed_crop = tight_crop_rgba(key_neon_green(raw_closed))
    after_items = split_horizontal_items(key_neon_green(raw_after), expected_count=2, close_px=26)
    opened_crop, smashed_crop = after_items[0], after_items[1]

    chest_closed_hd = _place_on_canvas_hd(closed_crop, 32 * mult * factor, 24 * mult * factor, align_x="center", align_y="bottom", target_h_hd=21 * mult * factor, pad_hd=1 * factor)
    chest_opened_hd = _place_on_canvas_hd(opened_crop, 32 * mult * factor, 32 * mult * factor, align_x="center", align_y="bottom", target_w_hd=28 * mult * factor, pad_hd=1 * factor)
    chest_smashed_hd = _place_on_canvas_hd(smashed_crop, 32 * mult * factor, 24 * mult * factor, align_x="center", align_y="bottom", target_w_hd=29 * mult * factor, pad_hd=1 * factor)

    chest_closed_px = downsample_nxn_ink_preserving(chest_closed_hd, factor=factor, accent_kind="amber")
    chest_opened_px = downsample_nxn_ink_preserving(chest_opened_hd, factor=factor, accent_kind="amber")
    chest_smashed_px = downsample_nxn_ink_preserving(chest_smashed_hd, factor=factor, accent_kind="amber")

    chest_pal = build_palette([chest_closed_px, chest_opened_px, chest_smashed_px], palette_size=28 if is_hd else 20, accent_kind="amber")
    for name, img_px in [
        ("prop_chest_closed", chest_closed_px),
        ("prop_chest_opened", chest_opened_px),
        ("prop_chest_smashed", chest_smashed_px),
    ]:
        q = apply_palette_rgba(img_px, chest_pal)
        nm = generate_prop_normal_map(q, base_px=36 * mult)
        save_rgba(q, os.path.join(c_dir, f"{name}.png"))
        save_rgb(nm, os.path.join(c_dir, f"{name}_normal.png"))
        info[name] = {
            "path": f"common/{name}.png",
            "normal_path": f"common/{name}_normal.png",
            "size_px": [int(q.shape[1]), int(q.shape[0])],
            "world_size": [round(q.shape[1] / ppu, 3), round(q.shape[0] / ppu, 3)],
            "pivot": [0.5, 0.0],
        }

    # 2. Destructible Heavy Wooden Door (1.0 x 2.0 Units -> 64x128 @ PPU=64) + 8-Shard Debris
    raw_door = load_rgb(os.path.join(RAW_DIR, "props", "prop_wooden_door_cracked.jpg"))
    door_crop_full = tight_crop_rgba(key_neon_green(raw_door))
    door_crop = _compact_door_height(door_crop_full)
    door_w_px, door_h_px = 32 * mult, 64 * mult  # 64x128 @ PPU=64, 32x64 @ PPU=32
    door_hd = _place_on_canvas_hd(door_crop, door_w_px * factor, door_h_px * factor, align_x="center", align_y="bottom", target_h_hd=door_h_px * factor, pad_hd=factor)
    door_px = downsample_nxn_ink_preserving(door_hd, factor=factor, accent_kind="amber")
    shard_px = 16 * mult  # 32x32 @ PPU=64
    debris_px = _slice_door_debris(door_hd, shard_px=shard_px, factor=factor)
    door_pal = build_palette([door_px, debris_px], palette_size=28 if is_hd else 18, accent_kind="amber")

    door_q = apply_palette_rgba(door_px, door_pal)
    debris_q = apply_palette_rgba(debris_px, door_pal)
    save_rgba(door_q, os.path.join(c_dir, "prop_wooden_door_cracked.png"))
    save_rgb(generate_prop_normal_map(door_q, base_px=48 * mult), os.path.join(c_dir, "prop_wooden_door_cracked_normal.png"))
    save_rgba(debris_q, os.path.join(c_dir, "prop_wooden_door_debris.png"))
    save_rgb(generate_prop_normal_map(debris_q, base_px=shard_px), os.path.join(c_dir, "prop_wooden_door_debris_normal.png"))
    info["prop_wooden_door_cracked"] = {
        "path": "common/prop_wooden_door_cracked.png",
        "normal_path": "common/prop_wooden_door_cracked_normal.png",
        "size_px": [door_w_px, door_h_px],
        "world_size": [1.0, 2.0],
        "pivot": [0.5, 0.0],
    }
    info["prop_wooden_door_debris"] = {
        "path": "common/prop_wooden_door_debris.png",
        "normal_path": "common/prop_wooden_door_debris_normal.png",
        "size_px": [int(debris_q.shape[1]), int(debris_q.shape[0])],
        "grid": [4, 2],
        "cell_px": [shard_px, shard_px],
        "shard_count": 8,
    }

    # 3. Sacred Altar Idle (3.0 x 3.0 Units)
    raw_altar = load_rgb(os.path.join(RAW_DIR, "props", "prop_sacred_altar_idle.jpg"))
    altar_crop = tight_crop_rgba(key_neon_green(raw_altar))
    altar_sz = 96 * mult
    altar_hd = _place_on_canvas_hd(altar_crop, altar_sz * factor, altar_sz * factor, align_x="center", align_y="bottom", target_h_hd=(altar_sz - 2) * factor, pad_hd=2 * factor)
    altar_px = downsample_nxn_ink_preserving(altar_hd, factor=factor, accent_kind="amber")
    altar_pal = build_palette([altar_px], palette_size=32 if is_hd else 22, accent_kind="amber")
    altar_q = apply_palette_rgba(altar_px, altar_pal)
    save_rgba(altar_q, os.path.join(c_dir, "prop_sacred_altar_idle.png"))
    save_rgb(generate_prop_normal_map(altar_q, base_px=64 * mult), os.path.join(c_dir, "prop_sacred_altar_idle_normal.png"))
    info["prop_sacred_altar_idle"] = {
        "path": "common/prop_sacred_altar_idle.png",
        "normal_path": "common/prop_sacred_altar_idle_normal.png",
        "size_px": [altar_sz, altar_sz],
        "world_size": [3.0, 3.0],
        "pivot": [0.5, 0.0],
    }

    # 4. Structural Kit: One-Way Platform (5 tiles), Chain (3 tiles), Spikes (3 tiles)
    raw_kit = load_rgb(os.path.join(RAW_DIR, "environments", "common", "env_common_structural_kit.jpg"))
    kit_items = split_horizontal_items(key_neon_green(raw_kit), expected_count=3, close_px=14)
    plat_crop, chain_crop, spikes_crop = kit_items[0], kit_items[1], kit_items[2]

    # 4a. One-Way Platform (5x1 tiles = [left_cap, mid_0, mid_1, right_cap, single_1x1])
    ph, pw = plat_crop.shape[:2]
    beam_h_hd = max(8, int(round(0.36 * S)))  # ~12px @ 32px -> clean thin walkable catwalk plank
    # Scale whole plank horizontally to 3*S wide, preserving iron brackets (~0.18*pw each side)
    plat_scaled = premult_resize_rgba(plat_crop, 3 * S, beam_h_hd)
    left_src = plat_scaled[:, :S].copy()
    right_src = plat_scaled[:, 2 * S:].copy()
    mid_raw = plat_crop[:, int(pw * 0.20): int(pw * 0.80)]
    mid_periodic = make_1d_periodic_h(premult_resize_rgba(mid_raw, 2 * S, beam_h_hd), 2 * S)
    # Harmonize left_src right edge and right_src left edge smoothly into mid_periodic
    blend_w = max(4, S // 10)
    for bx in range(blend_w):
        w_m = (bx + 1) / float(blend_w + 1)
        lx = S - blend_w + bx
        left_src[:, lx] = np.clip(
            (1.0 - w_m) * left_src[:, lx].astype(np.float32) + w_m * mid_periodic[:, lx].astype(np.float32),
            0, 255,
        ).astype(np.uint8)
        right_src[:, bx] = np.clip(
            w_m * right_src[:, bx].astype(np.float32) + (1.0 - w_m) * mid_periodic[:, S + bx].astype(np.float32),
            0, 255,
        ).astype(np.uint8)
    mid_0_src = mid_periodic[:, :S]
    mid_1_src = mid_periodic[:, S:]
    # Single 1x1 standalone catwalk bridge (left half + right half joined cleanly across 6px)
    single_src = np.concatenate([left_src[:, : S // 2], right_src[:, S // 2:]], axis=1)
    for k in range(-3, 4):
        sx = S // 2 + k
        if 0 <= sx < S:
            w_r = (k + 3.5) / 7.0
            single_src[:, sx] = np.clip(
                (1.0 - w_r) * left_src[:, sx].astype(np.float32) + w_r * right_src[:, sx].astype(np.float32),
                0, 255,
            ).astype(np.uint8)
    single_src[:, :, 3] = np.where(single_src[:, :, 3] >= 128, 255, 0).astype(np.uint8)

    plat_sheet_hd = np.zeros((S, 5 * S, 4), dtype=np.uint8)
    for idx, part in enumerate([left_src, mid_0_src, mid_1_src, right_src, single_src]):
        # Top-align inside the tile so Unity PlatformEffector2D collider sits cleanly at y_top = 0!
        plat_sheet_hd[:beam_h_hd, idx * S: (idx + 1) * S] = part
    plat_px = downsample_nxn_ink_preserving(plat_sheet_hd, factor=factor, accent_kind="amber")

    # 4b. Vertical Chain (3x1 tiles = [top_anchor, mid_seamless_v, bottom_end])
    ch, cw = chain_crop.shape[:2]
    chain_w_hd = max(8, int(round(0.30 * S)))
    chain_scaled = premult_resize_rgba(chain_crop, chain_w_hd, 3 * S)
    chain_mid_periodic = make_1d_periodic_v(
        premult_resize_rgba(chain_crop[int(ch * 0.20): int(ch * 0.80), :], chain_w_hd, S), S
    )
    chain_tiles_hd = [chain_scaled[:S, :], chain_mid_periodic, chain_scaled[2 * S:, :]]
    chain_sheet_hd = np.zeros((S, 3 * S, 4), dtype=np.uint8)
    cx_pad = (S - chain_w_hd) // 2
    for idx, cpart in enumerate(chain_tiles_hd):
        chain_sheet_hd[:, idx * S + cx_pad: idx * S + cx_pad + chain_w_hd] = cpart
    chain_px = downsample_nxn_ink_preserving(chain_sheet_hd, factor=factor, accent_kind="amber")

    # 4c. Floor Spikes (3x1 tiles = [left_cap, mid_seamless_h, right_cap])
    sph, spw = spikes_crop.shape[:2]
    spike_h_hd = max(12, int(round(0.56 * S)))
    # Stretch slightly so spikes tile nicely across 2*S and crop end caps + periodic center
    spikes_scaled = premult_resize_rgba(spikes_crop, 2 * S, spike_h_hd)
    sp_mid = make_1d_periodic_h(
        premult_resize_rgba(spikes_crop[:, int(spw * 0.16): int(spw * 0.84)], S, spike_h_hd), S
    )
    spikes_sheet_hd = np.zeros((S, 3 * S, 4), dtype=np.uint8)
    for idx, spart in enumerate([spikes_scaled[:, :S], sp_mid, spikes_scaled[:, S:]]):
        spikes_sheet_hd[S - spike_h_hd:, idx * S: (idx + 1) * S] = spart
    spikes_px = downsample_nxn_ink_preserving(spikes_sheet_hd, factor=factor, accent_kind="amber")

    kit_pal = build_palette([plat_px, chain_px, spikes_px], palette_size=28 if is_hd else 18, accent_kind="amber")
    for kname, kimg, n_cols in [
        ("oneway_platform_sheet", plat_px, 5),
        ("chain_vertical_sheet", chain_px, 3),
        ("floor_spikes_sheet", spikes_px, 3),
    ]:
        kq = apply_palette_rgba(kimg, kit_pal)
        save_rgba(kq, os.path.join(c_dir, f"{kname}.png"))
        save_rgb(generate_masonry_normal_map(kq, tile_px=tile_px, relief_scale=0.9), os.path.join(c_dir, f"{kname}_normal.png"))
        info[kname] = {
            "path": f"common/{kname}.png",
            "normal_path": f"common/{kname}_normal.png",
            "size_px": [int(kq.shape[1]), int(kq.shape[0])],
            "grid": [n_cols, 1],
            "tile_px": tile_px,
        }

    # 5. Fake AO Shadow Overlay Sheet (4x3)
    ao_sheet = build_fake_ao_sheet(tile_px=tile_px)
    save_rgba(ao_sheet, os.path.join(c_dir, "bg_fake_ao_sheet.png"))
    info["bg_fake_ao_sheet"] = {
        "path": "common/bg_fake_ao_sheet.png",
        "size_px": [int(ao_sheet.shape[1]), int(ao_sheet.shape[0])],
        "grid": [4, 3],
        "tile_px": tile_px,
        "tiles": [
            "ao_wall_N", "ao_wall_E", "ao_wall_S", "ao_wall_W",
            "ao_inner_NE", "ao_inner_SE", "ao_inner_SW", "ao_inner_NW",
            "ao_outer_NE", "ao_outer_SE", "ao_outer_SW", "ao_outer_NW",
        ],
    }

    print(f"  [COMMON DONE] Chests(3), Door+Debris, Altar, Platform(5), Chain(3), Spikes(3), FakeAO(12) -> {c_dir}")
    return info


# ==============================================================================
# Builder: Per-Theme Tileset, BgWalls, Props & 21:9 Parallax
# ==============================================================================

def build_theme_assets(theme_id: str, out_root: str, tile_px: int, ppu: int, factor: int) -> dict:
    cfg = THEME_SPECS[theme_id]
    print(f"\n=== [{theme_id}] {cfg['display_name']} (PPU={ppu}, tile={tile_px}px) ===")
    t_dir = os.path.join(out_root, theme_id)
    p_dir = os.path.join(t_dir, "props")
    os.makedirs(p_dir, exist_ok=True)
    raw_t_dir = os.path.join(RAW_DIR, "environments", theme_id)
    S = tile_px * factor
    mult = tile_px // 32
    is_hd = tile_px >= 64

    # 1. Dual-Grid 47-RuleTile + 16 Inner Fill
    fill_rgb = load_rgb(os.path.join(raw_t_dir, f"env_{theme_id}_terrain_fill.jpg"))
    island_rgb = load_rgb(os.path.join(raw_t_dir, f"env_{theme_id}_terrain_island.jpg"))
    comps = extract_terrain_components(fill_rgb, island_rgb, cfg, S=S)
    ruletile_hd, seam_rmse = synthesize_47_ruletile_sheet(comps, S=S)
    ruletile_px = downsample_nxn_ink_preserving(ruletile_hd, factor=factor, accent_kind=cfg["accent_kind"])

    fill16_hd = np.zeros((4 * S, 4 * S, 4), dtype=np.uint8)
    fill16_hd[:, :, :3] = comps["fill_4x4_rgb"]
    fill16_hd[:, :, 3] = 255
    fill16_px = downsample_nxn_ink_preserving(fill16_hd, factor=factor, accent_kind=cfg["accent_kind"])

    terrain_pal_sz = 36 if is_hd else cfg["palette_size"]
    terrain_pal = build_palette([ruletile_px, fill16_px], palette_size=terrain_pal_sz, accent_kind=cfg["accent_kind"])
    ruletile_q = apply_palette_rgba(ruletile_px, terrain_pal)
    fill16_q = apply_palette_rgba(fill16_px, terrain_pal)

    ruletile_nm = generate_masonry_normal_map(ruletile_q, tile_px=tile_px, ruletile_specs=RULETILE_47_SPECS, relief_scale=1.15)
    fill16_nm = generate_masonry_normal_map(fill16_q, tile_px=tile_px, ruletile_specs=None, relief_scale=1.0)

    save_rgba(ruletile_q, os.path.join(t_dir, "terrain_ruletile_47.png"))
    save_rgb(ruletile_nm, os.path.join(t_dir, "terrain_ruletile_47_normal.png"))
    save_rgba(fill16_q, os.path.join(t_dir, "terrain_fill_16.png"))
    save_rgb(fill16_nm, os.path.join(t_dir, "terrain_fill_16_normal.png"))

    # Verify all 47 tiles non-empty
    empty_tiles = 0
    for sp in RULETILE_47_SPECS:
        r0, c0 = sp["grid_row"] * tile_px, sp["grid_col"] * tile_px
        if not np.any(ruletile_q[r0: r0 + tile_px, c0: c0 + tile_px, 3] >= 128):
            empty_tiles += 1

    # 2. Background Walls (42% clamped)
    bg_raw_rgb = load_rgb(os.path.join(raw_t_dir, f"env_{theme_id}_bg_wall.jpg"))
    # Use tile #4 (N=0, E=1, S=1, W=1) as foreground lightness reference
    fg_ref = ruletile_q[:tile_px, :tile_px]
    # Find flat top floor tile (N=0, E=1, S=1, W=1)
    for sp in RULETILE_47_SPECS:
        if sp["N"] == 0 and sp["E"] == 1 and sp["S"] == 1 and sp["W"] == 1:
            r0, c0 = sp["grid_row"] * tile_px, sp["grid_col"] * tile_px
            fg_ref = ruletile_q[r0: r0 + tile_px, c0: c0 + tile_px]
            break

    bg_plain_q, bg_panel_q, bg_fg_ratio = synthesize_background_walls(
        fg_ref, fill_rgb, bg_raw_rgb, cfg["ambient_hex"], S=S, factor=factor, accent_kind=cfg["accent_kind"], is_hd=is_hd
    )
    save_rgba(bg_plain_q, os.path.join(t_dir, "bg_wall_plain_16.png"))
    save_rgb(generate_masonry_normal_map(bg_plain_q, tile_px=tile_px, relief_scale=0.65), os.path.join(t_dir, "bg_wall_plain_16_normal.png"))
    save_rgba(bg_panel_q, os.path.join(t_dir, "bg_wall_panel_2x2.png"))
    save_rgb(generate_masonry_normal_map(bg_panel_q, tile_px=tile_px, relief_scale=0.75), os.path.join(t_dir, "bg_wall_panel_2x2_normal.png"))

    # 3. Theme 4 Props
    props_raw = load_rgb(os.path.join(raw_t_dir, f"env_{theme_id}_props.jpg"))
    props_rgba = key_neon_green(props_raw, protect_green_interior=cfg["protect_green_interior"])
    prop_crops = split_horizontal_items(props_rgba, expected_count=4, close_px=18)

    prop_px_list = []
    prop_metas = []
    for pspec, pcrop in zip(cfg["props"], prop_crops):
        sh, sw = pcrop.shape[:2]
        th = int(pspec["target_h"]) * mult
        tw = max(16 * mult, int(round(th * (sw / max(1, sh)))))
        # Align prop pixel width/height to clean even numbers
        tw += (tw % 2)
        p_hd = _place_on_canvas_hd(pcrop, tw * factor, th * factor, align_x="center", align_y="bottom", target_h_hd=th * factor, pad_hd=factor)
        p_px = downsample_nxn_ink_preserving(p_hd, factor=factor, accent_kind=cfg["accent_kind"])
        prop_px_list.append(p_px)
        prop_metas.append(pspec)

    prop_pal = build_palette(prop_px_list, palette_size=32 if is_hd else 24, accent_kind=cfg["accent_kind"])
    saved_props = []
    for pspec, p_px in zip(prop_metas, prop_px_list):
        pq = apply_palette_rgba(p_px, prop_pal)
        pnm = generate_prop_normal_map(pq, base_px=pspec["target_h"] * mult)
        save_rgba(pq, os.path.join(p_dir, f"{pspec['id']}.png"))
        save_rgb(pnm, os.path.join(p_dir, f"{pspec['id']}_normal.png"))
        fg_cov = float(np.mean(pq[:, :, 3] >= 128))
        saved_props.append({
            "id": pspec["id"],
            "name": pspec["name"],
            "path": f"{theme_id}/props/{pspec['id']}.png",
            "normal_path": f"{theme_id}/props/{pspec['id']}_normal.png",
            "size_px": [int(pq.shape[1]), int(pq.shape[0])],
            "world_size": [round(pq.shape[1] / ppu, 3), round(pq.shape[0] / ppu, 3)],
            "pivot": pspec["pivot"],
            "fg_coverage": round(fg_cov, 4),
        })

    # 4. 21:9 Far & Mid Parallax Layers (672x288 @ PPU=32, 1344x576 @ PPU=64)
    # Use 2x supersample (1344x576) -> factor 2 for PPU=32, factor 1 for PPU=64!
    plx_w = 672 * mult
    plx_h = 288 * mult
    plx_factor = 2 if mult == 1 else 1

    far_raw = load_rgb(os.path.join(raw_t_dir, f"env_{theme_id}_far.jpg"))
    far_hd = cylindrical_seam_heal_1d(far_raw, plx_w * plx_factor, plx_h * plx_factor, is_rgba=False, ov_frac=0.10)
    if plx_factor > 1:
        far_px_rgb = cv2.resize(far_hd[:, :, :3], (plx_w, plx_h), interpolation=cv2.INTER_AREA)
        far_px = np.zeros((plx_h, plx_w, 4), dtype=np.uint8)
        far_px[:, :, :3] = far_px_rgb
        far_px[:, :, 3] = 255
    else:
        far_px = far_hd
    far_px = _recess_parallax(far_px, cfg["ambient_hex"], is_far=True)
    save_rgb(far_px[:, :, :3], os.path.join(t_dir, "parallax_far.png"))

    mid_raw = load_rgb(os.path.join(raw_t_dir, f"env_{theme_id}_mid.jpg"))
    mid_keyed = key_neon_green(mid_raw, protect_green_interior=cfg["protect_green_interior"])
    mid_hd = cylindrical_seam_heal_1d(mid_keyed, plx_w * plx_factor, plx_h * plx_factor, is_rgba=True, ov_frac=0.12)
    mid_px = downsample_nxn_ink_preserving(mid_hd, factor=plx_factor, accent_kind=cfg["accent_kind"])
    mid_px = _recess_parallax(mid_px, cfg["ambient_hex"], is_far=False)
    save_rgba(mid_px, os.path.join(t_dir, "parallax_mid.png"))

    far_wrap_rmse = float(np.sqrt(np.mean((far_px[:, 0, :3].astype(np.float32) - far_px[:, -1, :3].astype(np.float32)) ** 2)))
    mid_wrap_rmse = float(np.sqrt(np.mean((mid_px[:, 0, :].astype(np.float32) - mid_px[:, -1, :].astype(np.float32)) ** 2)))

    print(
        f"  [{theme_id} DONE] 47 RuleTiles (empty={empty_tiles}, edge_RMSE={seam_rmse:.1f}), "
        f"BgWall L_ratio={bg_fg_ratio:.2f}, Props={len(saved_props)}, "
        f"Parallax21:9 ({plx_w}x{plx_h}, wrap_RMSE far={far_wrap_rmse:.1f} mid={mid_wrap_rmse:.1f})"
    )

    return {
        "display_name": cfg["display_name"],
        "qa_title": cfg["qa_title"],
        "is_outdoor": cfg["is_outdoor"],
        "ambient_hex": cfg["ambient_hex"],
        "terrain_ruletile_47": {
            "path": f"{theme_id}/terrain_ruletile_47.png",
            "normal_path": f"{theme_id}/terrain_ruletile_47_normal.png",
            "size_px": [int(ruletile_q.shape[1]), int(ruletile_q.shape[0])],
            "grid": [8, 6],
            "tile_px": tile_px,
            "empty_cells": empty_tiles,
            "edge_seam_rmse": round(seam_rmse, 2),
        },
        "terrain_fill_16": {
            "path": f"{theme_id}/terrain_fill_16.png",
            "normal_path": f"{theme_id}/terrain_fill_16_normal.png",
            "size_px": [int(fill16_q.shape[1]), int(fill16_q.shape[0])],
            "grid": [4, 4],
            "tile_px": tile_px,
        },
        "bg_wall_plain_16": {
            "path": f"{theme_id}/bg_wall_plain_16.png",
            "normal_path": f"{theme_id}/bg_wall_plain_16_normal.png",
            "size_px": [int(bg_plain_q.shape[1]), int(bg_plain_q.shape[0])],
            "grid": [4, 4],
            "tile_px": tile_px,
            "bg_fg_lum_ratio": round(bg_fg_ratio, 3),
        },
        "bg_wall_panel_2x2": {
            "path": f"{theme_id}/bg_wall_panel_2x2.png",
            "normal_path": f"{theme_id}/bg_wall_panel_2x2_normal.png",
            "size_px": [int(bg_panel_q.shape[1]), int(bg_panel_q.shape[0])],
            "grid": [2, 2],
            "tile_px": tile_px,
        },
        "parallax_far": {
            "path": f"{theme_id}/parallax_far.png",
            "size_px": [plx_w, plx_h],
            "world_size": [round(plx_w / ppu, 3), round(plx_h / ppu, 3)],
            "wrap_rmse": round(far_wrap_rmse, 2),
        },
        "parallax_mid": {
            "path": f"{theme_id}/parallax_mid.png",
            "size_px": [plx_w, plx_h],
            "world_size": [round(plx_w / ppu, 3), round(plx_h / ppu, 3)],
            "wrap_rmse": round(mid_wrap_rmse, 2),
        },
        "props": saved_props,
        "palette_rgb": terrain_pal.tolist(),
    }


# ==============================================================================
# QA Visual Previews & Simulated Lantern Normal-Light Render
# ==============================================================================

def _paste_rgba(dst_rgb: np.ndarray, src_rgba: np.ndarray, x: int, y: int):
    h, w = src_rgba.shape[:2]
    dh, dw = dst_rgb.shape[:2]
    sx0, sy0 = max(0, -x), max(0, -y)
    dx0, dy0 = max(0, x), max(0, y)
    cw = min(w - sx0, dw - dx0)
    ch = min(h - sy0, dh - dy0)
    if cw <= 0 or ch <= 0:
        return
    patch = src_rgba[sy0: sy0 + ch, sx0: sx0 + cw]
    a = patch[:, :, 3:4].astype(np.float32) / 255.0
    bg = dst_rgb[dy0: dy0 + ch, dx0: dx0 + cw].astype(np.float32)
    dst_rgb[dy0: dy0 + ch, dx0: dx0 + cw] = np.clip(np.round(patch[:, :, :3].astype(np.float32) * a + bg * (1.0 - a)), 0, 255).astype(np.uint8)


def _paste_with_normal(
    dst_rgb: np.ndarray,
    dst_nrm: np.ndarray,
    src_rgba: np.ndarray,
    src_nrm_rgb: np.ndarray,
    x: int,
    y: int,
):
    h, w = src_rgba.shape[:2]
    dh, dw = dst_rgb.shape[:2]
    sx0, sy0 = max(0, -x), max(0, -y)
    dx0, dy0 = max(0, x), max(0, y)
    cw = min(w - sx0, dw - dx0)
    ch = min(h - sy0, dh - dy0)
    if cw <= 0 or ch <= 0:
        return
    patch = src_rgba[sy0: sy0 + ch, sx0: sx0 + cw]
    pnrm = src_nrm_rgb[sy0: sy0 + ch, sx0: sx0 + cw]
    a = patch[:, :, 3:4].astype(np.float32) / 255.0
    bg = dst_rgb[dy0: dy0 + ch, dx0: dx0 + cw].astype(np.float32)
    dst_rgb[dy0: dy0 + ch, dx0: dx0 + cw] = np.clip(np.round(patch[:, :, :3].astype(np.float32) * a + bg * (1.0 - a)), 0, 255).astype(np.uint8)
    op = patch[:, :, 3] >= 128
    dst_nrm[dy0: dy0 + ch, dx0: dx0 + cw][op] = pnrm[op]


def _simulate_urp_lantern_lighting(
    albedo: np.ndarray,
    normal_rgb: np.ndarray,
    ambient_hex: str,
    light_xy: Tuple[int, int],
    radius: float,
) -> np.ndarray:
    """Offline preview of URP 2D Point Light + _NormalMap relief on pixel tileset."""
    h, w = albedo.shape[:2]
    alb = albedo.astype(np.float32) / 255.0
    nrm = (normal_rgb.astype(np.float32) / 255.0) * 2.0 - 1.0
    amb = hex_to_rgb(ambient_hex).astype(np.float32) / 255.0

    yy, xx = np.meshgrid(np.arange(h), np.arange(w), indexing="ij")
    lx, ly = light_xy
    dx = (lx - xx).astype(np.float32)
    dy = -(ly - yy).astype(np.float32)  # +Y UP in tangent space
    dz = np.full_like(dx, radius * 0.22)
    dist2d = np.sqrt(dx * dx + dy * dy)
    dist3 = np.sqrt(dx * dx + dy * dy + dz * dz) + 1e-6

    L = np.stack([dx / dist3, dy / dist3, dz / dist3], axis=2)
    ndotl = np.clip(np.sum(nrm * L, axis=2), 0.0, 1.0)
    atten = np.clip(1.0 - dist2d / radius, 0.0, 1.0) ** 1.5

    light_col = np.array([1.35, 0.88, 0.42], dtype=np.float32)
    global_col = amb * 0.95 + np.array([0.14, 0.14, 0.17], dtype=np.float32)
    total_light = global_col[None, None, :] + light_col[None, None, :] * (ndotl * atten)[..., None] * 1.45
    lit = np.clip(alb * total_light, 0.0, 1.0)
    return (lit * 255.0).astype(np.uint8)


def render_common_qa(out_root: str, tile_px: int):
    c_dir = os.path.join(out_root, "common")
    p_dir = os.path.join(out_root, "previews")
    os.makedirs(p_dir, exist_ok=True)

    W, H = 1120, 660
    canvas = np.full((H, W, 3), 26, dtype=np.uint8)
    pil = Image.fromarray(canvas, mode="RGB")
    draw = ImageDraw.Draw(pil)
    draw.text((16, 12), f"Blood Debt | Common Kit QA (tile_px={tile_px}, PPU={tile_px})", fill=(235, 225, 200))

    canvas = np.array(pil, dtype=np.uint8)

    def _load_rgba(p):
        return np.array(Image.open(p).convert("RGBA"), dtype=np.uint8)

    def _load_rgb(p):
        return np.array(Image.open(p).convert("RGB"), dtype=np.uint8)

    # Row 1: Chests (2x), Altar (1x @ HD), Door (1x @ HD), Debris (2x)
    x_cur = 24
    y_row1 = 56
    base_scale = max(1, 64 // tile_px)
    for fname, sc in [
        ("prop_chest_closed", 2),
        ("prop_chest_opened", 2),
        ("prop_chest_smashed", 2),
        ("prop_sacred_altar_idle", 1),
        ("prop_wooden_door_cracked", 1),
        ("prop_wooden_door_debris", 2),
    ]:
        im = _load_rgba(os.path.join(c_dir, f"{fname}.png"))
        nm = _load_rgb(os.path.join(c_dir, f"{fname}_normal.png"))
        sw = im.shape[1] * sc * base_scale
        sh = im.shape[0] * sc * base_scale
        im_s = cv2.resize(im, (sw, sh), interpolation=cv2.INTER_NEAREST)
        nm_s = cv2.resize(nm, (sw, sh), interpolation=cv2.INTER_NEAREST)
        # Bottom-align row 1 to baseline y_row1 + 192
        yb = y_row1 + 192 - sh
        _paste_rgba(canvas, im_s, x_cur, yb)
        nm_rgba = np.dstack([nm_s, np.full((sh, sw), 255, dtype=np.uint8)])
        _paste_rgba(canvas, nm_rgba, x_cur, y_row1 + 216)
        x_cur += sw + 22

    # Row 2: Assembled Structural Kits (One-Way 4u, 1u, Chain 3u, Spikes 3u, FakeAO sheet)
    y_row2 = 445
    plat = _load_rgba(os.path.join(c_dir, "oneway_platform_sheet.png"))
    chain = _load_rgba(os.path.join(c_dir, "chain_vertical_sheet.png"))
    spikes = _load_rgba(os.path.join(c_dir, "floor_spikes_sheet.png"))
    ao = _load_rgba(os.path.join(c_dir, "bg_fake_ao_sheet.png"))

    scale_k = max(1, 64 // tile_px)
    bridge = np.concatenate([
        plat[:, 0:tile_px],
        plat[:, tile_px:2 * tile_px],
        plat[:, 2 * tile_px:3 * tile_px],
        plat[:, 3 * tile_px:4 * tile_px],
    ], axis=1)
    bridge_s = cv2.resize(bridge, (bridge.shape[1] * scale_k, bridge.shape[0] * scale_k), interpolation=cv2.INTER_NEAREST)
    _paste_rgba(canvas, bridge_s, 30, y_row2 + 24)

    single = plat[:, 4 * tile_px:5 * tile_px]
    single_s = cv2.resize(single, (tile_px * scale_k, tile_px * scale_k), interpolation=cv2.INTER_NEAREST)
    _paste_rgba(canvas, single_s, 30 + 4 * tile_px * scale_k + 30, y_row2 + 24)

    ch_stack = np.concatenate([
        chain[:, 0:tile_px],
        chain[:, tile_px:2 * tile_px],
        chain[:, 2 * tile_px:3 * tile_px],
    ], axis=0)
    ch_s = cv2.resize(ch_stack, (ch_stack.shape[1] * scale_k, ch_stack.shape[0] * scale_k), interpolation=cv2.INTER_NEAREST)
    _paste_rgba(canvas, ch_s, 420, y_row2)

    sp_strip = np.concatenate([
        spikes[:, 0:tile_px],
        spikes[:, tile_px:2 * tile_px],
        spikes[:, 2 * tile_px:3 * tile_px],
    ], axis=1)
    sp_s = cv2.resize(sp_strip, (sp_strip.shape[1] * scale_k, sp_strip.shape[0] * scale_k), interpolation=cv2.INTER_NEAREST)
    _paste_rgba(canvas, sp_s, 520, y_row2 + 24)

    ao_bg = np.full((ao.shape[0] * scale_k, ao.shape[1] * scale_k, 3), 120, dtype=np.uint8)
    ao_s = cv2.resize(ao, (ao.shape[1] * scale_k, ao.shape[0] * scale_k), interpolation=cv2.INTER_NEAREST)
    _paste_rgba(ao_bg, ao_s, 0, 0)
    _paste_rgba(canvas, np.dstack([ao_bg, np.full(ao_bg.shape[:2], 255, dtype=np.uint8)]), 770, y_row2)

    pil_out = Image.fromarray(canvas, mode="RGB")
    d2 = ImageDraw.Draw(pil_out)
    d2.text((24, 38), "Closed (1x0.75u)   Opened (1x1u)    Smashed        Altar (3x3u)            Door (1x2u)   Debris (8 Shards)", fill=(180, 190, 200))
    d2.text((24, 254), "Tangent-Space _NormalMap Strips", fill=(160, 180, 220))
    d2.text((30, 425), "4u Bridge + 1u Platform          3u Chain    3u Floor Spikes      12-Tile Fake AO Sheet", fill=(180, 190, 200))
    pil_out.save(os.path.join(p_dir, "qa_common_kit.png"))


def _ruletile_lookup() -> Dict[Tuple[int, int, int, int, Optional[int], Optional[int], Optional[int], Optional[int]], int]:
    lut = {}
    for sp in RULETILE_47_SPECS:
        lut[(sp["N"], sp["E"], sp["S"], sp["W"], sp["NE"], sp["SE"], sp["SW"], sp["NW"])] = sp["idx"]
    return lut


def _load_mordecai_idle_sample(target_ppu: int) -> Tuple[Optional[np.ndarray], Optional[np.ndarray], int, int]:
    """Load Mordecai frame 0 dynamically from mordecai_atlas_pixel.json matching current PPU."""
    m_dir = os.path.join(ROOT_DIR, "design", "spritesheets", "mordecai")
    json_p = os.path.join(m_dir, "mordecai_atlas_pixel.json")
    png_p = os.path.join(m_dir, "mordecai_atlas_pixel.png")
    nrm_p = os.path.join(m_dir, "mordecai_atlas_pixel_normal.png")
    if not (os.path.isfile(json_p) and os.path.isfile(png_p)):
        return None, None, 0, 0
    meta = json.load(open(json_p, "r", encoding="utf-8"))
    atlas = np.array(Image.open(png_p).convert("RGBA"), dtype=np.uint8)
    atlas_n = np.array(Image.open(nrm_p).convert("RGB"), dtype=np.uint8) if os.path.isfile(nrm_p) else None
    ah = atlas.shape[0]
    rect0 = None
    for r in meta["rects"]:
        if r.get("action") == "idle" and r.get("frame_index") == 0:
            rect0 = r
            break
    if rect0 is None:
        rect0 = meta["rects"][0]
    rx, ry_bu, rw, rh = rect0["rect_unity"]
    ry_top = ah - ry_bu - rh
    cell = atlas[ry_top: ry_top + rh, rx: rx + rw].copy()
    nrm = atlas_n[ry_top: ry_top + rh, rx: rx + rw].copy() if atlas_n is not None else np.full((rh, rw, 3), [128, 128, 255], dtype=np.uint8)

    src_ppu = int(meta.get("ppu", 64))
    if src_ppu != target_ppu:
        scale = float(target_ppu) / float(src_ppu)
        nw, nh = max(1, int(round(rw * scale))), max(1, int(round(rh * scale)))
        cell = cv2.resize(cell, (nw, nh), interpolation=cv2.INTER_NEAREST)
        nrm = cv2.resize(nrm, (nw, nh), interpolation=cv2.INTER_NEAREST)
        rw, rh = nw, nh

    pnx, pny = rect0["pivot_norm"]
    piv_x = int(round(pnx * rw))
    piv_yb = int(round(pny * rh))
    return cell, nrm, piv_x, piv_yb


def render_theme_qas(theme_id: str, theme_meta: dict, out_root: str, tile_px: int):
    t_dir = os.path.join(out_root, theme_id)
    c_dir = os.path.join(out_root, "common")
    p_dir = os.path.join(out_root, "previews")
    os.makedirs(p_dir, exist_ok=True)

    rt = np.array(Image.open(os.path.join(t_dir, "terrain_ruletile_47.png")).convert("RGBA"), dtype=np.uint8)
    rt_nm = np.array(Image.open(os.path.join(t_dir, "terrain_ruletile_47_normal.png")).convert("RGB"), dtype=np.uint8)
    bg_p = np.array(Image.open(os.path.join(t_dir, "bg_wall_plain_16.png")).convert("RGBA"), dtype=np.uint8)
    bg_p_nm = np.array(Image.open(os.path.join(t_dir, "bg_wall_plain_16_normal.png")).convert("RGB"), dtype=np.uint8)
    bg_bay = np.array(Image.open(os.path.join(t_dir, "bg_wall_panel_2x2.png")).convert("RGBA"), dtype=np.uint8)
    bg_bay_nm = np.array(Image.open(os.path.join(t_dir, "bg_wall_panel_2x2_normal.png")).convert("RGB"), dtype=np.uint8)
    far = np.array(Image.open(os.path.join(t_dir, "parallax_far.png")).convert("RGBA"), dtype=np.uint8)
    mid = np.array(Image.open(os.path.join(t_dir, "parallax_mid.png")).convert("RGBA"), dtype=np.uint8)

    # ---- QA 1: Tileset + Props + 2x Parallax Wrap Seam Sheet ----
    scale_t = max(1, 64 // tile_px)
    W, H = 1280, 900
    cv = np.full((H, W, 3), 24, dtype=np.uint8)

    rt_s = cv2.resize(rt, (rt.shape[1] * scale_t, rt.shape[0] * scale_t), interpolation=cv2.INTER_NEAREST)
    _paste_rgba(cv, rt_s, 20, 48)
    rt_nm_rgba = np.dstack([rt_nm, np.full(rt_nm.shape[:2], 255, dtype=np.uint8)])
    rt_nm_s = cv2.resize(rt_nm_rgba, (rt.shape[1] * scale_t, rt.shape[0] * scale_t), interpolation=cv2.INTER_NEAREST)
    _paste_rgba(cv, rt_nm_s, 20 + rt_s.shape[1] + 24, 48)

    bg_p_s = cv2.resize(bg_p, (bg_p.shape[1] * scale_t, bg_p.shape[0] * scale_t), interpolation=cv2.INTER_NEAREST)
    bg_bay_s = cv2.resize(bg_bay, (bg_bay.shape[1] * scale_t, bg_bay.shape[0] * scale_t), interpolation=cv2.INTER_NEAREST)
    _paste_rgba(cv, bg_p_s, 20, 465)
    _paste_rgba(cv, bg_bay_s, 20 + bg_p_s.shape[1] + 18, 465)

    px_cur = 460
    for pm in theme_meta["props"]:
        pr = np.array(Image.open(os.path.join(out_root, pm["path"])).convert("RGBA"), dtype=np.uint8)
        ps = cv2.resize(pr, (pr.shape[1] * scale_t, pr.shape[0] * scale_t), interpolation=cv2.INTER_NEAREST)
        if ps.shape[0] > 235:
            rscale = 235.0 / ps.shape[0]
            ps = cv2.resize(ps, (max(1, int(ps.shape[1] * rscale)), 235), interpolation=cv2.INTER_NEAREST)
        _paste_rgba(cv, ps, px_cur, 465)
        px_cur += ps.shape[1] + 20

    plx_2x_w = 560
    plx_h = int(round(plx_2x_w * (far.shape[0] / (2.0 * far.shape[1]))))
    far_pair = np.concatenate([far[:, :, :3], far[:, :, :3]], axis=1)
    mid_pair = np.concatenate([mid, mid], axis=1)
    comp_pair = far_pair.copy()
    _paste_rgba(comp_pair, mid_pair, 0, 0)
    pair_res = cv2.resize(comp_pair, (plx_2x_w, plx_h), interpolation=cv2.INTER_NEAREST)
    _paste_rgba(cv, np.dstack([pair_res, np.full((plx_h, plx_2x_w), 255, dtype=np.uint8)]), 20, 745)

    pil = Image.fromarray(cv, mode="RGB")
    d = ImageDraw.Draw(pil)
    d.text((20, 14), f"{theme_meta['qa_title']} | 47-RuleTile & Assets QA (bg/fg lum ratio={theme_meta['bg_wall_plain_16']['bg_fg_lum_ratio']:.2f})", fill=(235, 225, 200))
    d.text((20, 444), "BgWall Plain (0.5x Brick)     BgWall Bay (2x2u)        4 Theme Props", fill=(180, 195, 210))
    d.text((20, 725), f"2x Tiled 21:9 Far+Mid Wrap Seam Check (seam at center tick; far_RMSE={theme_meta['parallax_far']['wrap_rmse']}, mid_RMSE={theme_meta['parallax_mid']['wrap_rmse']})", fill=(180, 195, 210))
    seam_x = 20 + plx_2x_w // 2
    d.line([(seam_x, 741), (seam_x, 747)], fill=(255, 80, 80), width=2)
    d.line([(seam_x, 745 + plx_h), (seam_x, 751 + plx_h)], fill=(255, 80, 80), width=2)

    pal_list = theme_meta["palette_rgb"]
    step_sw = max(14, min(22, 640 // max(1, len(pal_list))))
    for i, c in enumerate(pal_list):
        sx = 605 + i * step_sw
        d.rectangle([sx, 765, sx + step_sw - 2, 800], fill=tuple(c))

    pil.save(os.path.join(p_dir, f"qa_{theme_id}_tileset.png"))

    # ---- QA 2: Full 20x10 Mock Roguelike Room (Normal-Lit vs Unlit) ----
    GW, GH = 20, 10
    RW, RH = GW * tile_px, GH * tile_px  # 1280x640 @ PPU=64

    grid_solid = np.zeros((GH, GW), dtype=int)
    grid_bg = np.zeros((GH, GW), dtype=int)  # 0=open parallax, 1=plain bg wall, 2=2x2 bay panel

    is_outdoor = bool(theme_meta.get("is_outdoor", False))
    if is_outdoor:
        # Outdoor Fortress Rampart: ZERO ceiling! Open stormy sky + parapet battlements + flush 2u gatehouse door
        grid_solid[9, :] = 1
        grid_solid[4:9, 0] = 1
        grid_solid[8, 0:7] = 1
        grid_solid[8, 14:20] = 1
        grid_solid[7, 3:7] = 1
        grid_solid[5, 2:5] = 1         # floating stone chest ledge
        grid_solid[3:6, 19] = 1        # upper gatehouse lintel above 2u doorway gap (rows 6..7)!
    else:
        # Indoor Vaulted Hall / Underground Crypt: Ceiling + solid pillar archway dividing side chamber vs open hall
        grid_solid[0, :] = 1
        grid_solid[9, :] = 1
        grid_solid[:, 0] = 1
        grid_solid[8, 0:7] = 1
        grid_solid[8, 14:20] = 1
        grid_solid[7, 4:7] = 1
        grid_solid[5, 2:5] = 1         # floating chest shelf inside side chamber
        grid_solid[1:5, 6] = 1         # solid stone archway pillar cleanly framing chamber (rows 5..7 pass-through!)
        grid_solid[1:3, 9:11] = 1      # ceiling drop beam over main hall
        grid_solid[1:6, 19] = 1        # right wall above flush 2u doorway gap (rows 6..7)!

        # Left side chamber (cols 1..5) enclosed by solid wall col 0 & pillar col 6 -> ZERO awkward mid-sky cutoffs!
        grid_bg[1:9, 1:6] = 1
        grid_bg[3:5, 2:4] = 2          # 2x2 arch/alcove bay perfectly scaled inside side chamber

    room_albedo = np.zeros((RH, RW, 3), dtype=np.uint8)
    room_normal = np.zeros((RH, RW, 3), dtype=np.uint8)
    room_normal[:, :, 0] = 128
    room_normal[:, :, 1] = 128
    room_normal[:, :, 2] = 255

    # 1. Far + Mid Parallax at 1:1 native scale (bottom-aligned to room floor, extending sky smoothly at top if RH > far_h)
    plx_h = far.shape[0]
    far_crop = far[:, :RW, :3] if far.shape[1] >= RW else np.concatenate([far[:, :, :3], far[:, :, :3]], axis=1)[:, :RW]
    mid_crop = mid[:, :RW] if mid.shape[1] >= RW else np.concatenate([mid, mid], axis=1)[:, :RW]
    if plx_h < RH:
        pad_top = RH - plx_h
        top_band = cv2.GaussianBlur(far_crop[0:8, :, :], (81, 1), 28.0)
        amb_col = hex_to_rgb(theme_meta["ambient_hex"]).astype(np.float32) * 0.45
        ws = np.linspace(0.0, 1.0, pad_top, dtype=np.float32)[:, None, None]
        sky_ext = np.clip(
            np.round((1.0 - ws) * amb_col[None, None, :] + ws * top_band[0:1].astype(np.float32)),
            0, 255,
        ).astype(np.uint8)
        room_albedo[:] = np.concatenate([sky_ext, far_crop], axis=0)
        _paste_rgba(room_albedo, mid_crop, 0, pad_top)
    else:
        room_albedo[:] = far_crop[plx_h - RH:, :]
        _paste_rgba(room_albedo, mid_crop[plx_h - RH:, :], 0, 0)

    # 2. Bg Wall (inside chamber only) + Fake AO
    ao_sheet = np.array(Image.open(os.path.join(c_dir, "bg_fake_ao_sheet.png")).convert("RGBA"), dtype=np.uint8)
    for gy in range(GH):
        for gx in range(GW):
            if grid_bg[gy, gx] == 1:
                tc, tr = gx % 4, gy % 4
                src = bg_p[tr * tile_px: (tr + 1) * tile_px, tc * tile_px: (tc + 1) * tile_px]
                snm = bg_p_nm[tr * tile_px: (tr + 1) * tile_px, tc * tile_px: (tc + 1) * tile_px]
                _paste_with_normal(room_albedo, room_normal, src, snm, gx * tile_px, gy * tile_px)
            elif grid_bg[gy, gx] == 2:
                tc, tr = (gx - 2) % 2, (gy - 3) % 2
                src = bg_bay[tr * tile_px: (tr + 1) * tile_px, tc * tile_px: (tc + 1) * tile_px]
                snm = bg_bay_nm[tr * tile_px: (tr + 1) * tile_px, tc * tile_px: (tc + 1) * tile_px]
                _paste_with_normal(room_albedo, room_normal, src, snm, gx * tile_px, gy * tile_px)
            if grid_bg[gy, gx] > 0 and grid_solid[gy, gx] == 0:
                if gy > 0 and grid_solid[gy - 1, gx] == 1:
                    _paste_rgba(room_albedo, ao_sheet[0:tile_px, 0:tile_px], gx * tile_px, gy * tile_px)
                if gx > 0 and grid_solid[gy, gx - 1] == 1:
                    _paste_rgba(room_albedo, ao_sheet[0:tile_px, 3 * tile_px: 4 * tile_px], gx * tile_px, gy * tile_px)
                if gx < GW - 1 and grid_solid[gy, gx + 1] == 1:
                    _paste_rgba(room_albedo, ao_sheet[0:tile_px, 1 * tile_px: 2 * tile_px], gx * tile_px, gy * tile_px)

    # 3. Structural Kit: One-Way Bridge cols 8..12 @ row 6 + Spikes cols 10..13 @ row 8 + Chain (indoor col 14)
    plat = np.array(Image.open(os.path.join(c_dir, "oneway_platform_sheet.png")).convert("RGBA"), dtype=np.uint8)
    plat_nm = np.array(Image.open(os.path.join(c_dir, "oneway_platform_sheet_normal.png")).convert("RGB"), dtype=np.uint8)
    for k, gx in enumerate(range(8, 13)):
        idx = 0 if k == 0 else (3 if k == 4 else (1 if k % 2 == 1 else 2))
        src = plat[:, idx * tile_px: (idx + 1) * tile_px]
        snm = plat_nm[:, idx * tile_px: (idx + 1) * tile_px]
        _paste_with_normal(room_albedo, room_normal, src, snm, gx * tile_px, 6 * tile_px)

    if not is_outdoor:
        chain = np.array(Image.open(os.path.join(c_dir, "chain_vertical_sheet.png")).convert("RGBA"), dtype=np.uint8)
        chain_nm = np.array(Image.open(os.path.join(c_dir, "chain_vertical_sheet_normal.png")).convert("RGB"), dtype=np.uint8)
        for k, gy in enumerate(range(1, 4)):
            _paste_with_normal(room_albedo, room_normal, chain[:, k * tile_px: (k + 1) * tile_px], chain_nm[:, k * tile_px: (k + 1) * tile_px], 14 * tile_px, gy * tile_px)

    # 4. Solid 47-RuleTile Terrain
    lut = _ruletile_lookup()
    def _is_sol(gy: int, gx: int) -> int:
        if gy < 0:
            return 0 if is_outdoor else 1
        if gy >= GH or gx < 0 or gx >= GW:
            return 1
        return int(grid_solid[gy, gx])

    for gy in range(GH):
        for gx in range(GW):
            if not grid_solid[gy, gx]:
                continue
            n, e, s, w = _is_sol(gy - 1, gx), _is_sol(gy, gx + 1), _is_sol(gy + 1, gx), _is_sol(gy, gx - 1)
            ne = _is_sol(gy - 1, gx + 1) if (n and e) else None
            se = _is_sol(gy + 1, gx + 1) if (s and e) else None
            sw = _is_sol(gy + 1, gx - 1) if (s and w) else None
            nw = _is_sol(gy - 1, gx - 1) if (n and w) else None
            tid = lut[(n, e, s, w, ne, se, sw, nw)]
            sp = RULETILE_47_SPECS[tid]
            r0, c0 = sp["grid_row"] * tile_px, sp["grid_col"] * tile_px
            src = rt[r0: r0 + tile_px, c0: c0 + tile_px]
            snm = rt_nm[r0: r0 + tile_px, c0: c0 + tile_px]
            _paste_with_normal(room_albedo, room_normal, src, snm, gx * tile_px, gy * tile_px)

    # Floor Spikes across pit (row 8 cols 10..13)
    spikes = np.array(Image.open(os.path.join(c_dir, "floor_spikes_sheet.png")).convert("RGBA"), dtype=np.uint8)
    spikes_nm = np.array(Image.open(os.path.join(c_dir, "floor_spikes_sheet_normal.png")).convert("RGB"), dtype=np.uint8)
    for k, gx in enumerate(range(10, 14)):
        idx = 0 if k == 0 else (2 if k == 3 else 1)
        _paste_with_normal(room_albedo, room_normal, spikes[:, idx * tile_px: (idx + 1) * tile_px], spikes_nm[:, idx * tile_px: (idx + 1) * tile_px], gx * tile_px, 8 * tile_px)

    # 5. Chest (1x0.75u), Flush 1x2u Door inside exact col 19 rows 6..7 gap, Hero Prop, 1:1 HD Mordecai!
    chest = np.array(Image.open(os.path.join(c_dir, "prop_chest_closed.png")).convert("RGBA"), dtype=np.uint8)
    chest_nm = np.array(Image.open(os.path.join(c_dir, "prop_chest_closed_normal.png")).convert("RGB"), dtype=np.uint8)
    _paste_with_normal(room_albedo, room_normal, chest, chest_nm, 3 * tile_px, 5 * tile_px - chest.shape[0])

    door = np.array(Image.open(os.path.join(c_dir, "prop_wooden_door_cracked.png")).convert("RGBA"), dtype=np.uint8)
    door_nm = np.array(Image.open(os.path.join(c_dir, "prop_wooden_door_cracked_normal.png")).convert("RGB"), dtype=np.uint8)
    # Flush centered in exact 1x2u doorway socket (col 19, rows 6..7 -> y = 8*tile_px - 2*tile_px = 6*tile_px)
    _paste_with_normal(room_albedo, room_normal, door, door_nm, 19 * tile_px, 8 * tile_px - door.shape[0])

    tp = np.array(Image.open(os.path.join(out_root, theme_meta["props"][0]["path"])).convert("RGBA"), dtype=np.uint8)
    tp_nm = np.array(Image.open(os.path.join(out_root, theme_meta["props"][0]["normal_path"])).convert("RGB"), dtype=np.uint8)
    _paste_with_normal(room_albedo, room_normal, tp, tp_nm, 15 * tile_px + tile_px // 4, 8 * tile_px - tp.shape[0])

    m_x, m_y = 5 * tile_px, 7 * tile_px
    cell0, nrm0, piv_x, piv_yb = _load_mordecai_idle_sample(target_ppu=tile_px)
    if cell0 is not None:
        _paste_with_normal(room_albedo, room_normal, cell0, nrm0, m_x - piv_x, m_y - (cell0.shape[0] - piv_yb))

    lantern_xy = (m_x + 12 * (tile_px // 32), m_y - 34 * (tile_px // 32))
    room_lit = _simulate_urp_lantern_lighting(room_albedo, room_normal, theme_meta["ambient_hex"], lantern_xy, radius=210.0 * (tile_px / 32.0))

    disp_scale = 2 if tile_px == 32 else 1
    up_unlit = cv2.resize(room_albedo, (RW * disp_scale, RH * disp_scale), interpolation=cv2.INTER_NEAREST)
    up_lit = cv2.resize(room_lit, (RW * disp_scale, RH * disp_scale), interpolation=cv2.INTER_NEAREST)
    gap = np.full((34, RW * disp_scale, 3), 20, dtype=np.uint8)
    header = np.full((32, RW * disp_scale, 3), 20, dtype=np.uint8)
    stacked = np.concatenate([header, up_unlit, gap, up_lit], axis=0)
    pil_r = Image.fromarray(stacked, mode="RGB")
    dr = ImageDraw.Draw(pil_r)
    ceiling_note = "Open Sky Rampart" if is_outdoor else "Vaulted Chamber + Hall"
    dr.text((16, 8), f"{theme_meta['qa_title']} | {ceiling_note} | 1x0.75u Chest + Flush 1x2u Door + 1:1 Mordecai", fill=(235, 225, 200))
    dr.text((16, 32 + RH * disp_scale + 10), "URP 2D Point Light + Stone Mortar/Top-Ledge Bevel Normal Preview (Mordecai Amber Lantern)", fill=(245, 190, 110))
    pil_r.save(os.path.join(p_dir, f"qa_{theme_id}_mock_room.png"))


# ==============================================================================
# Entry Point
# ==============================================================================

def main():
    parser = argparse.ArgumentParser(description="Build Blood Debt Tilemap Assets & Normal Maps.")
    parser.add_argument("--all", action="store_true", help="Build common kit + all 3 themes.")
    parser.add_argument("--common", action="store_true", help="Build shared interactive props & structural kit.")
    parser.add_argument("--theme", nargs="+", choices=list(THEME_SPECS.keys()), default=None, help="Build specific theme(s).")
    parser.add_argument(
        "--profile",
        choices=["hd_continuous", "low_discrete"],
        default="hd_continuous",
        help="hd_continuous = 64x64 @ PPU=64 (canonical default -> design/tilesets/); low_discrete = 32x32 @ PPU=32.",
    )
    parser.add_argument("--out-dir", default=None, help="Optional custom output directory.")
    args = parser.parse_args()

    if not (args.all or args.common or args.theme):
        parser.print_help()
        return

    if args.profile == "hd_continuous":
        tile_px, ppu, factor = 64, 64, 2
        default_out = DEFAULT_OUT_ROOT
    else:
        tile_px, ppu, factor = 32, 32, 3
        default_out = os.path.join(ROOT_DIR, "design", "tilesets_low_discrete")

    out_root = os.path.abspath(args.out_dir) if args.out_dir else default_out
    os.makedirs(out_root, exist_ok=True)

    manifest_path = os.path.join(out_root, "tileset_manifest.json")
    if os.path.isfile(manifest_path):
        with open(manifest_path, "r", encoding="utf-8") as mf:
            manifest = json.load(mf)
    else:
        manifest = {}

    manifest["profile"] = args.profile
    manifest["tile_px"] = tile_px
    manifest["ppu"] = ppu
    manifest["ruletile_47_specs"] = RULETILE_47_SPECS
    manifest.setdefault("themes", {})

    do_common = args.all or args.common
    target_themes = list(THEME_SPECS.keys()) if args.all else (args.theme or [])

    if do_common:
        manifest["common"] = build_common_assets(out_root, tile_px=tile_px, ppu=ppu, factor=factor)
        render_common_qa(out_root, tile_px=tile_px)

    for tid in target_themes:
        tmeta = build_theme_assets(tid, out_root, tile_px=tile_px, ppu=ppu, factor=factor)
        manifest["themes"][tid] = tmeta
        render_theme_qas(tid, tmeta, out_root, tile_px=tile_px)

    with open(manifest_path, "w", encoding="utf-8") as mf:
        json.dump(manifest, mf, indent=2, ensure_ascii=False)
    print(f"\n[SAVED MANIFEST] -> {manifest_path}")


if __name__ == "__main__":
    main()
