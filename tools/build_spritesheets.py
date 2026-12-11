#!/usr/bin/env python3
"""
Blood Debt — End-to-End AIGC Motion-to-SpriteSheet Engineering Pipeline
=========================================================================
Transforms raw Gemini Omni 1.2 green-screen motion clips (with Mixamo .fbx
3D camera/bone priors + 3.125s proportional time-stretch callbacks + dedicated
Pure-Ingredient bypass handlers) into:
  1. 3x HD Clean Cel-Shaded Sprite Strips (strips_hd/*_hd.png, PPU=96)
  2. Outline-Preserving Palette-Quantized Pixel-Art Strips (strips_pixel/*.png, PPU=32)
  3. Unity URP Tangent-Space Normal Map Strips (strips_pixel/*_normal.png)
  4. Unified Entity Master Atlases (*_atlas_pixel.png / *_normal.png / *.json)
  5. Real-Speed Restored Animated GIF Previews & Diagnostic QA Contact Sheets

Usage:
  .venv/bin/python3 tools/build_spritesheets.py --init-manifest
  .venv/bin/python3 tools/build_spritesheets.py --clip mordecai_anim_transform mordecai_anim_shoot
  .venv/bin/python3 tools/build_spritesheets.py --entity mordecai viego
  .venv/bin/python3 tools/build_spritesheets.py --all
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
OUT_ROOT = os.path.join(ROOT_DIR, "design", "spritesheets")
TRAJ_PATH = os.path.join(OUT_ROOT, "_cache", "mixamo_bone_trajectories.json")
MANIFEST_PATH = os.path.join(OUT_ROOT, "pipeline_manifest.json")
OVERRIDES_DIR = os.path.join(OUT_ROOT, "overrides")


# ==============================================================================
# Entity Specifications & Declarative Manifest Builder
# ==============================================================================

ENTITY_SPECS = {
    "mordecai": {
        "display_name": "莫德凯 (Mordecai)",
        "target_height_px": 64,
        "cell_w_px": 144,
        "cell_h_px": 104,
        "pivot_x_px": 72,
        "pivot_y_px": 14,
        "palette_size": 20,
        "accent_kind": "amber",
        "ppu_pixel": 32,
        "ppu_hd": 96,
        "canonical_mixamo_ref": "mordecai_mixamo_slash_a_ref",
        "canonical_standing_clip": "mordecai_anim_interact",
    },
    "viego": {
        "display_name": "佛耶戈 (Viego)",
        "target_height_px": 64,
        "cell_w_px": 176,
        "cell_h_px": 128,
        "pivot_x_px": 88,
        "pivot_y_px": 14,
        "palette_size": 20,
        "accent_kind": "crimson",
        "ppu_pixel": 32,
        "ppu_hd": 96,
        "canonical_mixamo_ref": "viego_mixamo_claw_1_ref",
        "canonical_standing_clip": "viego_anim_claw_1",
    },
    "blood_thrall": {
        "display_name": "血奴杂兵 (Blood Thrall)",
        "target_height_px": 52,
        "cell_w_px": 128,
        "cell_h_px": 96,
        "pivot_x_px": 64,
        "pivot_y_px": 14,
        "palette_size": 16,
        "accent_kind": "crimson",
        "ppu_pixel": 32,
        "ppu_hd": 96,
        "canonical_mixamo_ref": "blood_thrall_mixamo_run_ref",
        "canonical_standing_clip": "blood_thrall_anim_idle",
    },
    "inquisitor": {
        "display_name": "教廷火铳手 (Inquisitor)",
        "target_height_px": 66,
        "cell_w_px": 144,
        "cell_h_px": 104,
        "pivot_x_px": 72,
        "pivot_y_px": 14,
        "palette_size": 16,
        "accent_kind": "silver",
        "ppu_pixel": 32,
        "ppu_hd": 96,
        "canonical_mixamo_ref": "inquisitor_mixamo_walk_ref",
        "canonical_standing_clip": "inquisitor_anim_idle",
    },
    "silver_sentinel": {
        "display_name": "圣银重盾卫兵 (Silver Sentinel)",
        "target_height_px": 66,
        "cell_w_px": 144,
        "cell_h_px": 104,
        "pivot_x_px": 72,
        "pivot_y_px": 14,
        "palette_size": 16,
        "accent_kind": "silver",
        "ppu_pixel": 32,
        "ppu_hd": 96,
        "canonical_mixamo_ref": "silver_sentinel_mixamo_walk_ref",
        "canonical_standing_clip": "silver_sentinel_anim_idle",
    },
    "blood_knight": {
        "display_name": "重甲血骑 (Blood Knight)",
        "target_height_px": 102,
        "cell_w_px": 224,
        "cell_h_px": 168,
        "pivot_x_px": 112,
        "pivot_y_px": 18,
        "palette_size": 20,
        "accent_kind": "crimson",
        "ppu_pixel": 32,
        "ppu_hd": 96,
        "canonical_mixamo_ref": "silver_sentinel_mixamo_walk_ref",
        "canonical_standing_clip": "blood_knight_anim_idle",
    },
    "blood_bat": {
        "display_name": "血蝠斥候 (Blood Bat)",
        "target_height_px": 78,
        "cell_w_px": 160,
        "cell_h_px": 128,
        "pivot_x_px": 80,
        "pivot_y_px": 64,
        "palette_size": 16,
        "accent_kind": "crimson",
        "ppu_pixel": 32,
        "ppu_hd": 96,
        "canonical_mixamo_ref": None,
        "canonical_standing_clip": "blood_bat_anim_hover",
    },
    "blood_priest": {
        "display_name": "猩红血祭司 (Blood Priest)",
        "target_height_px": 68,
        "cell_w_px": 160,
        "cell_h_px": 128,
        "pivot_x_px": 80,
        "pivot_y_px": 14,
        "palette_size": 18,
        "accent_kind": "crimson",
        "ppu_pixel": 32,
        "ppu_hd": 96,
        "canonical_mixamo_ref": None,
        "canonical_standing_clip": "blood_priest_anim_idle",
    },
    "boss_valerius": {
        "display_name": "大主教 · 瓦莱里乌斯 (Valerius)",
        "target_height_px": 96,
        "cell_w_px": 208,
        "cell_h_px": 160,
        "pivot_x_px": 104,
        "pivot_y_px": 18,
        "palette_size": 20,
        "accent_kind": "silver",
        "ppu_pixel": 32,
        "ppu_hd": 96,
        "canonical_mixamo_ref": "inquisitor_mixamo_walk_ref",
        "canonical_standing_clip": "boss_valerius_anim_idle",
    },
    "boss_konrad": {
        "display_name": "叛主 · 康拉德 (Konrad)",
        "target_height_px": 96,
        "cell_w_px": 224,
        "cell_h_px": 168,
        "pivot_x_px": 112,
        "pivot_y_px": 18,
        "palette_size": 20,
        "accent_kind": "crimson",
        "ppu_pixel": 32,
        "ppu_hd": 96,
        "canonical_mixamo_ref": "silver_sentinel_mixamo_walk_ref",
        "canonical_standing_clip": "boss_konrad_anim_idle",
    },
}


def build_default_manifest() -> dict:
    """Create the complete 50-clip declarative manifest covering all 8 entities."""

    def clip(
        entity_id,
        action,
        track="mixamo",
        mixamo_ref=None,
        root_mode="fbx_locked",
        bypass_mode=None,
        frame_count=6,
        is_loop=False,
        vfx_policy="clean_body",
        tempo_mult=1.0,
        palette_override_size=None,
        exclude_from_entity_palette=False,
        trim_frames=None,
        explicit_keyframes=None,
        scale_override=None,
    ):
        clip_id = f"{entity_id}_anim_{action}"
        folder = "characters" if entity_id in ("mordecai", "viego") else "enemies"
        video_rel = f"design/raw_assets/{folder}/{entity_id}/motions/{clip_id}.mp4"
        return {
            "clip_id": clip_id,
            "entity_id": entity_id,
            "action": action,
            "video_path": video_rel,
            "track": track,
            "bypass_mode": bypass_mode,
            "mixamo_ref": mixamo_ref,
            "root_mode": root_mode,
            "target_frame_count": frame_count,
            "is_loop": is_loop,
            "vfx_policy": vfx_policy,
            "tempo_mult": tempo_mult,
            "palette_override_size": palette_override_size,
            "exclude_from_entity_palette": exclude_from_entity_palette,
            "trim_frames": trim_frames,
            "explicit_keyframes": explicit_keyframes,
            "scale_override": scale_override,
        }

    clips = [
        # --- 1. MORDECAI (15) ---
        clip("mordecai", "idle", "ingredients_grounded", None, "stationary_grounded", None, 5, True, "strip_detached_smoke"),
        clip("mordecai", "run", "bypass", None, "bypass", "portrait_run_cycle", 6, True, "clean_body"),
        clip("mordecai", "slash_a", "mixamo", "mordecai_mixamo_slash_a_ref", "fbx_locked", None, 6, False, "clean_body"),
        clip("mordecai", "slash_b", "mixamo", "mordecai_mixamo_slash_b_ref", "fbx_locked", None, 6, False, "clean_body"),
        # NOTE: mordecai_anim_shoot was generated via Ch2 Anchor #13 (upright profile with lantern & pistol recoil)
        clip("mordecai", "shoot", "ingredients_grounded", None, "stationary_grounded", None, 5, False, "strip_detached_smoke", tempo_mult=2.4, trim_frames=[8, 75]),
        clip("mordecai", "roll", "mixamo", "mordecai_mixamo_roll_ref", "fbx_roll_ground_contact", None, 6, False, "clean_body", tempo_mult=1.6),
        clip("mordecai", "fall_to_roll", "mixamo", "mordecai_mixamo_fall_to_roll_ref", "fbx_roll_ground_contact", None, 6, False, "clean_body"),
        clip("mordecai", "jump", "mixamo", "mordecai_mixamo_jump_ref", "fbx_jump_strip_z", None, 4, False, "clean_body", tempo_mult=1.5),
        clip("mordecai", "fall_idle", "mixamo", "mordecai_mixamo_fall_idle_ref", "fbx_fall_idle", None, 4, True, "clean_body"),
        clip("mordecai", "land", "mixamo", "mordecai_mixamo_land_ref", "fbx_land_trim_air", None, 4, False, "clean_body"),
        clip("mordecai", "hit", "mixamo", "mordecai_mixamo_hit_ref", "fbx_hips_recenter", None, 4, False, "clean_body"),
        clip("mordecai", "death", "mixamo", "mordecai_mixamo_death_ref", "fbx_death_collapse", None, 6, False, "clean_body", tempo_mult=1.4),
        clip("mordecai", "interact", "mixamo", "mordecai_mixamo_interact_ref", "fbx_locked", None, 5, False, "clean_body", tempo_mult=3.0),
        clip("mordecai", "reload", "ingredients_grounded", None, "stationary_grounded", None, 6, False, "clean_body", tempo_mult=1.8),
        clip("mordecai", "transform", "bypass", None, "bypass", "transform_fixed_stage", 10, False, "keep_attached_crimson", tempo_mult=1.8, palette_override_size=28, exclude_from_entity_palette=True),

        # --- 2. VIEGO (12) ---
        clip("viego", "idle", "ingredients_grounded", None, "stationary_grounded", None, 5, True, "clean_body"),
        clip("viego", "run", "mixamo", "viego_mixamo_run_ref", "fbx_locked", None, 6, True, "clean_body"),
        clip("viego", "claw_1", "mixamo", "viego_mixamo_claw_1_ref", "fbx_locked", None, 6, False, "keep_attached_crimson", tempo_mult=1.8),
        clip("viego", "claw_2", "mixamo", "viego_mixamo_claw_2_ref", "fbx_locked", None, 6, False, "keep_attached_crimson", tempo_mult=1.8),
        clip("viego", "claw_3", "mixamo", "viego_mixamo_claw_pounce_ref", "fbx_pounce_damped_z", None, 7, False, "keep_attached_crimson", tempo_mult=2.2),
        clip("viego", "jump", "mixamo", "mordecai_mixamo_jump_ref", "fbx_jump_strip_z", None, 4, False, "clean_body", tempo_mult=1.5),
        clip("viego", "fall_idle", "mixamo", "mordecai_mixamo_fall_idle_ref", "fbx_fall_idle", None, 4, True, "clean_body"),
        clip("viego", "land", "mixamo", "mordecai_mixamo_land_ref", "fbx_land_trim_air", None, 4, False, "clean_body"),
        clip("viego", "hit", "mixamo", "mordecai_mixamo_hit_ref", "fbx_hips_recenter", None, 4, False, "clean_body"),
        clip("viego", "death", "mixamo", "viego_mixamo_death_ref", "fbx_death_collapse", None, 6, False, "clean_body", tempo_mult=1.6),
        clip("viego", "roar", "mixamo", "viego_mixamo_roar_ref", "fbx_locked", None, 5, False, "clean_body", tempo_mult=1.8),
        clip("viego", "dash", "bypass", None, "bypass", "airborne_dash", 4, True, "keep_attached_crimson", tempo_mult=2.0, scale_override=0.54),

        # --- 3. BLOOD THRALL (5) ---
        clip("blood_thrall", "idle", "ingredients_grounded", None, "stationary_grounded", None, 5, True, "clean_body"),
        clip("blood_thrall", "run", "mixamo", "blood_thrall_mixamo_run_ref", "fbx_locked", None, 6, True, "clean_body"),
        clip("blood_thrall", "attack", "mixamo", "blood_thrall_mixamo_attack_ref", "fbx_locked", None, 6, False, "clean_body", tempo_mult=1.6),
        clip("blood_thrall", "hit", "mixamo", "mordecai_mixamo_hit_ref", "fbx_hips_recenter", None, 4, False, "clean_body"),
        clip("blood_thrall", "death", "mixamo", "blood_thrall_mixamo_death_ref", "fbx_death_collapse", None, 6, False, "clean_body", tempo_mult=1.6),

        # --- 4. INQUISITOR (5) ---
        clip("inquisitor", "idle", "ingredients_grounded", None, "stationary_grounded", None, 5, True, "clean_body"),
        clip("inquisitor", "walk", "mixamo", "inquisitor_mixamo_walk_ref", "fbx_locked", None, 6, True, "clean_body"),
        clip("inquisitor", "shoot", "mixamo", "inquisitor_mixamo_shoot_ref", "fbx_hips_recenter", None, 5, False, "strip_detached_smoke", tempo_mult=1.6),
        clip("inquisitor", "hit", "mixamo", "mordecai_mixamo_hit_ref", "fbx_hips_recenter", None, 4, False, "clean_body"),
        clip("inquisitor", "death", "mixamo", "inquisitor_mixamo_death_ref", "fbx_death_collapse", None, 6, False, "clean_body", tempo_mult=1.6),

        # --- 5. SILVER SENTINEL (4) ---
        clip("silver_sentinel", "idle", "ingredients_grounded", None, "stationary_grounded", None, 5, True, "clean_body"),
        clip("silver_sentinel", "walk", "mixamo", "silver_sentinel_mixamo_walk_ref", "fbx_locked", None, 6, True, "clean_body"),
        clip("silver_sentinel", "attack", "mixamo", "silver_sentinel_mixamo_attack_ref", "fbx_locked", None, 6, False, "clean_body"),
        clip("silver_sentinel", "death", "mixamo", "silver_sentinel_mixamo_death_ref", "fbx_death_collapse", None, 6, False, "clean_body", tempo_mult=1.6),

        # --- 6. BLOOD KNIGHT (4) ---
        clip("blood_knight", "idle", "ingredients_grounded", None, "stationary_grounded", None, 5, True, "clean_body"),
        clip("blood_knight", "walk", "mixamo", "silver_sentinel_mixamo_walk_ref", "fbx_locked", None, 6, True, "clean_body"),
        clip("blood_knight", "cleave", "mixamo", "silver_sentinel_mixamo_attack_ref", "fbx_locked", None, 6, False, "clean_body"),
        clip("blood_knight", "death", "mixamo", "silver_sentinel_mixamo_death_ref", "fbx_death_collapse", None, 6, False, "clean_body", tempo_mult=1.6),

        # --- 7. BLOOD BAT (3) ---
        clip("blood_bat", "hover", "bypass", None, "bypass", "flying_hover_cycle", 6, True, "clean_body", tempo_mult=1.6),
        clip("blood_bat", "dive", "bypass", None, "bypass", "flying_dive_recenter", 6, False, "clean_body", tempo_mult=2.6),
        clip("blood_bat", "death", "bypass", None, "bypass", "flying_death_rescue", 6, False, "clean_body", tempo_mult=2.2),

        # --- 8. BLOOD PRIEST (2) ---
        clip("blood_priest", "idle", "ingredients_grounded", None, "stationary_grounded", None, 5, True, "strip_detached_smoke", tempo_mult=1.5),
        clip("blood_priest", "cast", "bypass", None, "bypass", "cast_flare_suppress", 10, False, "suppress_additive_flare", tempo_mult=2.2),

        # --- 9. BOSS VALERIUS (4) ---
        clip("boss_valerius", "idle", "ingredients_grounded", None, "stationary_grounded", None, 5, True, "clean_body"),
        clip("boss_valerius", "walk", "mixamo", "inquisitor_mixamo_walk_ref", "fbx_locked", None, 6, True, "clean_body"),
        clip("boss_valerius", "cast", "ingredients_grounded", None, "stationary_grounded", None, 6, False, "clean_body", tempo_mult=1.8),
        clip("boss_valerius", "death", "mixamo", "inquisitor_mixamo_death_ref", "fbx_death_collapse", None, 6, False, "clean_body", tempo_mult=1.6),

        # --- 10. BOSS KONRAD (5) ---
        clip("boss_konrad", "idle", "ingredients_grounded", None, "stationary_grounded", None, 5, True, "clean_body"),
        clip("boss_konrad", "walk", "mixamo", "silver_sentinel_mixamo_walk_ref", "fbx_locked", None, 6, True, "clean_body"),
        clip("boss_konrad", "slash", "mixamo", "mordecai_mixamo_slash_a_ref", "fbx_locked", None, 6, False, "clean_body", tempo_mult=1.3),
        clip("boss_konrad", "lunge", "mixamo", "viego_mixamo_claw_pounce_ref", "fbx_pounce_damped_z", None, 7, False, "keep_attached_crimson", tempo_mult=1.8),
        clip("boss_konrad", "death", "mixamo", "viego_mixamo_death_ref", "fbx_death_collapse", None, 6, False, "clean_body", tempo_mult=1.6),
    ]

    return {
        "version": 1,
        "entities": ENTITY_SPECS,
        "clips": clips,
    }


# ==============================================================================
# Video Loading & Stage A: Topological Chroma-Keying + VFX Cleaning
# ==============================================================================

def load_video_frames(video_path: str) -> Tuple[List[np.ndarray], float]:
    cap = cv2.VideoCapture(video_path)
    if not cap.isOpened():
        raise RuntimeError(f"Cannot open video: {video_path}")
    fps = cap.get(cv2.CAP_PROP_FPS) or 24.0
    frames = []
    while True:
        ret, bgr = cap.read()
        if not ret:
            break
        frames.append(cv2.cvtColor(bgr, cv2.COLOR_BGR2RGB))
    cap.release()
    if not frames:
        raise RuntimeError(f"Zero frames decoded from {video_path}")
    return frames, float(fps)


def estimate_bg_color(frames: List[np.ndarray]) -> np.ndarray:
    samples = []
    step = max(1, len(frames) // 8)
    for f in frames[::step]:
        h, w = f.shape[:2]
        patches = [
            f[:6, :6],
            f[:6, w - 6 :],
            f[h - 6 :, :6],
            f[h - 6 :, w - 6 :],
        ]
        for p in patches:
            samples.append(p.reshape(-1, 3))
    arr = np.concatenate(samples, axis=0)
    return np.median(arr, axis=0).astype(np.float32)


def suppress_additive_flare_frame(rgb: np.ndarray, bg_rgb: np.ndarray) -> np.ndarray:
    """
    Detect exterior green-mixed horizontal additive lens flare streaks in upper half
    (e.g. blood_priest_anim_cast staff halo) without cutting through lower robes.
    """
    h = rgb.shape[0]
    r = rgb[:, :, 0].astype(np.float32)
    g = rgb[:, :, 1].astype(np.float32)
    b = rgb[:, :, 2].astype(np.float32)
    max_rb = np.maximum(r, b)
    upper_half = np.arange(h)[:, None] < int(h * 0.48)
    cand = upper_half & (
        ((g - max_rb > 20.0) & (g > 85.0))
        | ((g > 92.0) & (r < g * 1.48) & (b < 165.0))
    )
    return cand


def key_and_clean_frame(
    rgb: np.ndarray,
    bg_rgb: np.ndarray,
    vfx_policy: str,
) -> Tuple[np.ndarray, np.ndarray, np.ndarray]:
    """
    Returns:
      rgba: uint8 HxWx4 cleaned premultiplied/unmixed crisp foreground
      render_mask: bool HxW final visible foreground mask
      body_core_mask: bool HxW physical character body mask (excluding crimson/amber slash VFX)
    """
    h, w = rgb.shape[:2]
    f = rgb.astype(np.float32)
    r, g, b = f[:, :, 0], f[:, :, 1], f[:, :, 2]
    max_rb = np.maximum(r, b)
    g_ex = g - max_rb

    # Candidate background pixels: pure green screen + green-blended glow halos
    bg_cand = (g_ex > 36.0) & (g > 110.0)
    if vfx_policy == "suppress_additive_flare":
        bg_cand = bg_cand | suppress_additive_flare_frame(rgb, bg_rgb)

    # Topological flood fill from image borders -> exterior background (protects interior lantern glass!)
    num_cc, labels = cv2.connectedComponents(bg_cand.astype(np.uint8), connectivity=4)
    border_labels = set()
    border_labels.update(np.unique(labels[0, :]).tolist())
    border_labels.update(np.unique(labels[h - 1, :]).tolist())
    border_labels.update(np.unique(labels[:, 0]).tolist())
    border_labels.update(np.unique(labels[:, w - 1]).tolist())
    border_labels.discard(0)
    exterior_bg = np.isin(labels, list(border_labels))

    # Interior enclosed holes (between legs, under arms, inside handles): stricter pure green check
    interior_pure_green = (g_ex > 80.0) & (g > 170.0) & (r < 100.0) & (b < 100.0)
    bg_mask = exterior_bg | interior_pure_green
    fg_raw = ~bg_mask

    # Soft alpha estimation on 2px fringe for clean edge color unmixing
    bg_g_ex = max(10.0, float(bg_rgb[1] - max(bg_rgb[0], bg_rgb[2])))
    alpha_soft = np.clip(1.0 - np.maximum(0.0, g_ex) / bg_g_ex, 0.0, 1.0)
    alpha_soft = np.where(bg_mask, 0.0, np.where(ndimage.binary_dilation(bg_mask, iterations=2), alpha_soft, 1.0))

    # For crimson/amber additive glow pixels near edges, avoid false zeroing when R > G
    is_vivid_red = (r - g > 38.0) & (r > 105.0)
    alpha_soft = np.where(is_vivid_red & (~bg_mask), np.maximum(alpha_soft, 0.85), alpha_soft)

    # Color unmixing + despill
    safe_a = np.maximum(alpha_soft, 0.18)[..., None]
    unmixed = (f - (1.0 - alpha_soft[..., None]) * bg_rgb[None, None, :]) / safe_a
    unmixed = np.clip(unmixed, 0.0, 255.0)

    # Despill green channel while protecting dark ink lines
    lum = np.max(unmixed, axis=2)
    is_ink = lum < 55.0
    spill_cap = np.maximum(unmixed[:, :, 0], unmixed[:, :, 2])
    despill_g = np.where(~is_ink, np.minimum(unmixed[:, :, 1], spill_cap + 4.0), unmixed[:, :, 1])
    clean_rgb = unmixed.copy()
    # Apply stronger despill on pixels within 3px of background or with green excess
    near_bg = ndimage.binary_dilation(bg_mask, iterations=3)
    has_g_spill = (unmixed[:, :, 1] - spill_cap) > 6.0
    mask_despill = (near_bg | has_g_spill) & (~is_ink)
    clean_rgb[:, :, 1] = np.where(mask_despill, despill_g, unmixed[:, :, 1])

    # Crisp foreground mask
    render_mask = fg_raw & (alpha_soft >= 0.42)

    # Connected component filtering (detached smoke / noise islands)
    num_fg, fg_labels, stats, _ = cv2.connectedComponentsWithStats(render_mask.astype(np.uint8), connectivity=8)
    if num_fg > 1:
        areas = stats[1:, cv2.CC_STAT_AREA]
        main_id = 1 + int(np.argmax(areas))
        main_mask = fg_labels == main_id
        # Distance transform from main body (if large enough)
        dist_from_main = ndimage.distance_transform_edt(~main_mask)
        keep_ids = [main_id]
        for cid in range(1, num_fg):
            if cid == main_id:
                continue
            area = int(stats[cid, cv2.CC_STAT_AREA])
            if area < 22:
                continue
            comp_m = fg_labels == cid
            min_dist = float(np.min(dist_from_main[comp_m]))
            mean_g_ex_raw = float(np.mean(g_ex[comp_m]))
            mean_r_sub_g = float(np.mean(r[comp_m] - g[comp_m]))
            mean_lum = float(np.mean(lum[comp_m]))

            # If detached greenish translucent smoke (high raw green contamination without strong crimson/dark ink)
            if vfx_policy in ("strip_detached_smoke", "suppress_additive_flare"):
                if mean_g_ex_raw > 10.0 and mean_r_sub_g < 15.0:
                    continue
                if min_dist > 14.0 and mean_r_sub_g < 22.0:
                    continue
            # Even in clean_body, drop distant gray wisps (>28px away & small/medium)
            if vfx_policy == "clean_body" and min_dist > 28.0 and area < 260 and mean_r_sub_g < 25.0:
                continue
            # Retain attached crimson VFX splashes in keep_attached_crimson
            if min_dist > 45.0 and mean_r_sub_g < 30.0 and area < 400:
                continue
            # Also drop faint floating particles
            if mean_lum > 180 and mean_g_ex_raw > 0 and area < 120:
                continue
            keep_ids.append(cid)
        render_mask = np.isin(fg_labels, keep_ids)

    # Suppress top-border hard-clipped halo & break flat crop on blood_priest_anim_cast
    if vfx_policy == "suppress_additive_flare":
        yy, xx = np.meshgrid(np.arange(h), np.arange(w), indexing="ij")
        # Break up the flat video-top crop on the giant magic circle into an organic sigil arc fade
        wave = 6.0 + 4.0 * np.sin(xx * 0.14) + 2.5 * np.cos(xx * 0.37)
        top_fade = (yy < wave) & (r > g + 20.0)
        render_mask = render_mask & (~top_fade)
        # Also trim isolated bright yellow-green bar remnants near outer wings of upper flare
        flare_bar = (yy < int(h * 0.48)) & (g > 82.0) & (r - g < 75.0) & (lum > 95.0)
        render_mask = render_mask & (~flare_bar)

    # Stray thin horizontal black ground-line stripper (1-3px line sticking under boots)
    ys, xs = np.where(render_mask)
    if len(ys) > 0:
        y_bot = int(np.max(ys))
        y_top_check = max(0, y_bot - 5)
        sub = render_mask[y_top_check : y_bot + 1, :]
        # Any column whose foreground in lowest 6 rows has total height <= 3 and no foreground at y_top_check
        col_sum = np.sum(sub, axis=0)
        thin_cols = (col_sum > 0) & (col_sum <= 3) & (~sub[0, :])
        # Only strip columns where left/right neighborhood is not a massive solid boot block
        if np.any(thin_cols):
            strip_zone = np.zeros_like(render_mask)
            strip_zone[max(0, y_bot - 3) : y_bot + 1, thin_cols] = True
            # Ensure we don't punch holes into tilted weapon tips above feet: require horizontal run of thin cols >= 6px
            thin_u8 = thin_cols.astype(np.uint8)
            dil = ndimage.binary_opening(thin_u8, structure=np.ones(5, dtype=bool))
            if np.any(dil):
                strip_zone[:, ~dil] = False
                render_mask = render_mask & (~strip_zone)

    # Separate body_core_mask from bright red/amber detached VFX arcs
    is_vfx_pigment = ((clean_rgb[:, :, 0] - np.maximum(clean_rgb[:, :, 1], clean_rgb[:, :, 2])) > 72.0) & (
        clean_rgb[:, :, 0] > 145.0
    )
    body_core_mask = render_mask & (~is_vfx_pigment)
    # Fallback if too small (e.g. solid glow frame)
    if np.sum(body_core_mask) < max(60, 0.25 * np.sum(render_mask)):
        body_core_mask = render_mask

    rgba = np.zeros((h, w, 4), dtype=np.uint8)
    rgba[:, :, :3] = np.round(clean_rgb).astype(np.uint8)
    rgba[:, :, 3] = np.where(render_mask, 255, 0).astype(np.uint8)
    return rgba, render_mask, body_core_mask


def mask_metrics(mask: np.ndarray) -> dict:
    ys, xs = np.where(mask)
    if len(ys) == 0:
        return {
            "empty": True,
            "x_min": 0.0,
            "x_max": 0.0,
            "y_min": 0.0,
            "y_max": 0.0,
            "cx": mask.shape[1] * 0.5,
            "cy": mask.shape[0] * 0.5,
            "torso_cx": mask.shape[1] * 0.5,
            "foot_y95": mask.shape[0] * 0.8,
            "height": 0.0,
            "width": 0.0,
            "area": 0,
            "touches_border": True,
        }
    h, w = mask.shape
    y_min = float(np.min(ys))
    y_max = float(np.max(ys))
    x_min = float(np.min(xs))
    x_max = float(np.max(xs))
    # Robust bottom foot row (98th percentile of lowest pixels in central horizontal mass or overall)
    foot_y95 = float(np.percentile(ys, 99.0))
    # Torso centroid across 25%..70% vertical band (ignores swinging sword/claw extremes)
    band_top = y_min + 0.22 * (y_max - y_min)
    band_bot = y_min + 0.72 * (y_max - y_min)
    band = (ys >= band_top) & (ys <= band_bot)
    torso_cx = float(np.median(xs[band])) if np.any(band) else float(np.median(xs))
    touches_border = (x_min <= 2) or (y_min <= 2) or (x_max >= w - 3) or (y_max >= h - 3)
    return {
        "empty": False,
        "x_min": x_min,
        "x_max": x_max,
        "y_min": y_min,
        "y_max": y_max,
        "cx": float(np.mean(xs)),
        "cy": float(np.mean(ys)),
        "torso_cx": torso_cx,
        "foot_y95": foot_y95,
        "height": y_max - y_min + 1.0,
        "width": x_max - x_min + 1.0,
        "area": int(len(ys)),
        "touches_border": bool(touches_border),
    }


# ==============================================================================
# Stage B: FBX Prior Lookup, Canonical Scale & Per-Frame Anchor Alignment
# ==============================================================================

def interp_traj(arr: List[float], frame_idx: int, total_frames: int) -> float:
    tau = frame_idx / float(max(1, total_frames - 1))
    pos = tau * (len(arr) - 1)
    i0 = int(math.floor(pos))
    i1 = min(len(arr) - 1, i0 + 1)
    t = pos - i0
    return (1.0 - t) * arr[i0] + t * arr[i1]


def compute_mask_iou(m1: np.ndarray, m2: np.ndarray, cx1: float, cy1: float, cx2: float, cy2: float) -> float:
    """Aligned mask IoU so horizontal jitter doesn't ruin cycle matching."""
    dx = int(round(cx1 - cx2))
    dy = int(round(cy1 - cy2))
    h, w = m1.shape
    M = np.float32([[1, 0, dx], [0, 1, dy]])
    m2_s = cv2.warpAffine(m2.astype(np.uint8), M, (w, h), flags=cv2.INTER_NEAREST) > 0
    inter = np.logical_and(m1, m2_s).sum()
    union = np.logical_or(m1, m2_s).sum()
    return float(inter) / float(max(1, union))


def find_best_loop_window(
    core_masks: List[np.ndarray],
    metrics: List[dict],
    min_period: int,
    max_period: int,
    expected_period: Optional[float] = None,
) -> Tuple[int, int]:
    """Find best interior seamless cycle [start, end) via mask self-similarity."""
    n = len(core_masks)
    if expected_period is not None:
        L = max(8, int(round(expected_period)))
        best_score = 1e9
        best_s = min(4, max(0, n - L - 2))
        for s in range(min(4, n - L - 1), max(min(4, n - L - 1) + 1, n - L - 1)):
            e = s + L
            if e >= n:
                break
            iou = compute_mask_iou(
                core_masks[s], core_masks[e], metrics[s]["torso_cx"], metrics[s]["foot_y95"], metrics[e]["torso_cx"], metrics[e]["foot_y95"]
            )
            diff = 1.0 - iou
            if diff < best_score:
                best_score = diff
                best_s = s
        return best_s, min(n, best_s + L)

    # General periodic search for Pure-Ingredients loops
    best_score = 1e9
    best_pair = (min(4, n // 6), min(n - 1, min(4, n // 6) + max(min_period, n // 2)))
    max_p = min(max_period, n - 6)
    min_p = min(min_period, max_p - 1)
    for L in range(max(8, min_p), max(9, max_p + 1), 2):
        # Measure interior motion energy so completely static stretches aren't favored blindly
        for s in range(2, max(3, n - L - 2), 2):
            e = s + L
            seam_iou = compute_mask_iou(
                core_masks[s], core_masks[e], metrics[s]["torso_cx"], metrics[s]["foot_y95"], metrics[e]["torso_cx"], metrics[e]["foot_y95"]
            )
            mid = s + L // 2
            mid_iou = compute_mask_iou(
                core_masks[s], core_masks[mid], metrics[s]["torso_cx"], metrics[s]["foot_y95"], metrics[mid]["torso_cx"], metrics[mid]["foot_y95"]
            )
            # Require actual motion at half-cycle (mid_iou < 0.94) while seam matches cleanly
            motion_penalty = max(0.0, mid_iou - 0.92) * 3.0
            score = (1.0 - seam_iou) + motion_penalty
            if score < best_score:
                best_score = score
                best_pair = (s, e)
    return best_pair


# ==============================================================================
# Stage C: Keyframe Selection & 3.125s Timing Callback
# ==============================================================================

def select_keyframes(
    clip_cfg: dict,
    render_masks: List[np.ndarray],
    core_masks: List[np.ndarray],
    metrics: List[dict],
    anchor_x: np.ndarray,
    anchor_y: np.ndarray,
    traj: Optional[dict],
    fps: float,
    valid_range: Tuple[int, int],
    salience_gamma: float = 0.58,
) -> Tuple[List[int], List[float], float]:
    """
    Select M non-uniform or cycle-sliced keyframes and compute true unstretched durations (ms).
    Returns: (selected_indices, frame_durations_ms, restore_speed_ratio)
    """
    n = len(render_masks)
    m_target = int(clip_cfg["target_frame_count"])
    is_loop = bool(clip_cfg["is_loop"])
    tempo_mult = float(clip_cfg.get("tempo_mult", 1.0))

    # Determine original real timeline duration in seconds
    if traj is not None:
        orig_total_sec = float(traj["orig_total_sec"]) / tempo_mult
        cycles = int(traj.get("cycles", 1))
        restore_ratio = float(traj["stretch_ratio"]) * tempo_mult
    else:
        raw_dur = (n - 1) / max(1.0, fps)
        orig_total_sec = raw_dur / tempo_mult
        cycles = 1
        restore_ratio = tempo_mult

    # Respect user explicit override if set
    if clip_cfg.get("explicit_keyframes"):
        idxs = [int(i) for i in clip_cfg["explicit_keyframes"]]
        t_real = [(i / float(max(1, n - 1))) * orig_total_sec for i in idxs]
        durs_ms = []
        for k in range(len(idxs) - 1):
            durs_ms.append(max(45.0, (t_real[k + 1] - t_real[k]) * 1000.0))
        durs_ms.append(float(np.median(durs_ms)) if durs_ms else 120.0)
        return idxs, durs_ms, restore_ratio

    s_bound, e_bound = valid_range
    if clip_cfg.get("trim_frames"):
        s_bound = max(s_bound, int(clip_cfg["trim_frames"][0]))
        e_bound = min(e_bound, int(clip_cfg["trim_frames"][1]))
    e_bound = max(s_bound + m_target, e_bound)

    if is_loop:
        if traj is not None and cycles > 1:
            expected_p = (n - 1) / float(cycles)
            ls, le = find_best_loop_window(core_masks, metrics, 10, n - 4, expected_period=expected_p)
            loop_real_sec = float(traj["orig_single_sec"]) / tempo_mult
        elif clip_cfg.get("bypass_mode") == "portrait_run_cycle":
            ls, le = find_best_loop_window(core_masks, metrics, 14, 34)
            loop_real_sec = ((le - ls) / float(max(1, n - 1))) * orig_total_sec
        elif clip_cfg.get("bypass_mode") == "flying_hover_cycle":
            ls, le = find_best_loop_window(core_masks, metrics, 22, 65)
            loop_real_sec = ((le - ls) / float(max(1, n - 1))) * orig_total_sec
        elif clip_cfg.get("action") == "idle":
            ls, le = find_best_loop_window(core_masks, metrics, 24, min(70, n - 8))
            # Ambient breathing idle feels good at 1.0–1.5s loop
            loop_real_sec = min(1.5, max(0.85, ((le - ls) / float(max(1, n - 1))) * orig_total_sec))
        else:
            # dash / single-cycle loop
            ls, le = s_bound, min(e_bound, n - 1)
            loop_real_sec = ((le - ls) / float(max(1, n - 1))) * orig_total_sec

        # Sample M evenly across [ls, le) excluding endpoint le so loop doesn't freeze seam
        raw_grid = np.linspace(ls, le, m_target, endpoint=False)
        idxs = [int(round(x)) for x in raw_grid]
        # Ensure strict monotonic unique indices if possible
        for k in range(1, len(idxs)):
            if idxs[k] <= idxs[k - 1]:
                idxs[k] = min(le - 1, idxs[k - 1] + 1)

        durs_ms = []
        span_len = max(1, le - ls)
        for k in range(len(idxs)):
            nxt = idxs[k + 1] if k + 1 < len(idxs) else (idxs[0] + span_len)
            dt_sec = ((nxt - idxs[k]) / float(span_len)) * loop_real_sec
            durs_ms.append(round(max(50.0, dt_sec * 1000.0), 1))
        return idxs, durs_ms, restore_ratio

    # Single-pass non-looping action: trim static lead-in / tail, compute motion salience + extrema
    # Pre-align masks slightly around (anchor_x, anchor_y) on tiny proxy grid for motion salience
    proxy_w, proxy_h = 160, 90
    vh, vw = render_masks[0].shape
    aligned_proxies = []
    for k in range(s_bound, min(n, e_bound + 1)):
        M = np.float32([
            [proxy_w / float(vw), 0, (0.5 - anchor_x[k] / float(vw)) * proxy_w],
            [0, proxy_h / float(vh), (0.8 - anchor_y[k] / float(vh)) * proxy_h],
        ])
        pm = cv2.warpAffine(render_masks[k].astype(np.uint8), M, (proxy_w, proxy_h), flags=cv2.INTER_NEAREST) > 0
        aligned_proxies.append(pm)

    sub_n = len(aligned_proxies)
    salience = np.zeros(sub_n, dtype=np.float32)
    extents = np.zeros(sub_n, dtype=np.float32)
    for k in range(sub_n):
        extents[k] = metrics[s_bound + k]["width"] + 0.6 * metrics[s_bound + k]["height"]
        if k > 0:
            diff = float(np.logical_xor(aligned_proxies[k], aligned_proxies[k - 1]).sum())
            salience[k] = diff

    # Trim dead static head/tail (where XOR diff < 5% of median active change), keep 1 start & 1 end frame
    active_thresh = max(15.0, float(np.percentile(salience, 75)) * 0.08)
    active_idxs = np.where(salience > active_thresh)[0]
    if len(active_idxs) >= 4:
        a_start = max(0, int(active_idxs[0]) - 1)
        a_end = min(sub_n - 1, int(active_idxs[-1]) + 1)
    else:
        a_start, a_end = 0, sub_n - 1

    # Always lock a_start and a_end; pick interior M-2 frames weighted by salience^gamma + silhouette/reach extrema
    if a_end - a_start + 1 <= m_target:
        rel_idxs = np.linspace(a_start, a_end, m_target).round().astype(int).tolist()
    else:
        sal_sub = salience[a_start : a_end + 1]
        base_floor = 0.18 * max(1.0, float(np.median(sal_sub)))
        w_curve = np.power(np.maximum(sal_sub + base_floor, 1.0), salience_gamma)
        # Boost silhouette reach apex (forward strike extension, upward recoil, crouch peak)
        ex_sub = extents[a_start : a_end + 1]
        if len(ex_sub) >= 5:
            peak_idx = int(np.argmax(ex_sub))
            w_curve[peak_idx] *= 2.0
        cdf = np.cumsum(w_curve)
        cdf = (cdf - cdf[0]) / max(1e-6, cdf[-1] - cdf[0])
        targets = np.linspace(0.0, 1.0, m_target)
        rel_idxs = [a_start]
        for t in targets[1:-1]:
            pick = a_start + int(np.argmin(np.abs(cdf - t)))
            if pick <= rel_idxs[-1]:
                pick = min(a_end - 1, rel_idxs[-1] + 1)
            rel_idxs.append(pick)
        rel_idxs.append(a_end)

        # Pin forward-reach extremum (e.g. mace thrust past shield / sword lunge) so high-speed peaks aren't skipped
        forward_reach = np.array(
            [metrics[s_bound + r]["x_max"] - float(anchor_x[s_bound + r]) for r in range(a_start, a_end + 1)],
            dtype=np.float32,
        )
        r_reach_local = int(np.argmax(forward_reach))
        r_reach_peak = a_start + r_reach_local
        if (
            (forward_reach[r_reach_local] - float(np.median(forward_reach))) > 14.0
            and a_start < r_reach_peak < a_end
            and len(rel_idxs) >= 3
        ):
            interior = np.array(rel_idxs[1:-1], dtype=int)
            if not np.any(np.abs(interior - r_reach_peak) <= 1):
                slot = 1 + int(np.argmin(np.abs(interior - r_reach_peak)))
                rel_idxs[slot] = r_reach_peak
                rel_idxs = sorted(rel_idxs)

        # Ensure strict ascending monotonicity within bounds
        for k in range(1, len(rel_idxs) - 1):
            if rel_idxs[k] <= rel_idxs[k - 1]:
                rel_idxs[k] = min(a_end - (len(rel_idxs) - 1 - k), rel_idxs[k - 1] + 1)
        for k in range(len(rel_idxs) - 2, 0, -1):
            if rel_idxs[k] >= rel_idxs[k + 1]:
                rel_idxs[k] = max(a_start + k, rel_idxs[k + 1] - 1)

    idxs = [s_bound + r for r in rel_idxs]

    # Map frame indices back to unstretched real timestamps
    t_real = [(idx / float(max(1, n - 1))) * orig_total_sec for idx in idxs]
    durs_ms = []
    for k in range(len(idxs) - 1):
        dt = max(0.045, t_real[k + 1] - t_real[k])
        durs_ms.append(round(dt * 1000.0, 1))
    # Final frame hold duration (slightly longer on death/land recovery so player reads the pose)
    last_hold = max(90.0, float(np.median(durs_ms)) * (1.8 if clip_cfg["action"] in ("death", "transform") else 1.2))
    durs_ms.append(round(last_hold, 1))
    return idxs, durs_ms, restore_ratio


# ==============================================================================
# Stage B Runtime: Scale & Per-Frame Anchors
# ==============================================================================

def resolve_clip_alignment(
    clip_cfg: dict,
    entity_cfg: dict,
    canon_info: dict,
    traj: Optional[dict],
    render_masks: List[np.ndarray],
    core_masks: List[np.ndarray],
    metrics: List[dict],
    target_supersample: int = 3,
) -> Tuple[float, np.ndarray, np.ndarray, Tuple[int, int]]:
    """
    Returns:
      scale_to_hd: float multiplier from video pixels -> supersampled HD pixels
      anchor_x: float array [N] in video pixels (maps to HD pivot_x)
      anchor_y: float array [N] in video pixels (maps to HD pivot floor line)
      valid_range: (start_frame, end_frame) inclusive valid motion window
    """
    n = len(render_masks)
    vh, vw = render_masks[0].shape
    target_hd_h = float(entity_cfg["target_height_px"] * target_supersample)
    action = clip_cfg["action"]
    root_mode = clip_cfg["root_mode"]
    bypass = clip_cfg.get("bypass_mode")
    valid_range = (0, n - 1)

    # First check valid frames for death off-screen rescue (e.g. blood_bat_anim_death)
    if bypass == "flying_death_rescue":
        last_valid = 0
        for k in range(n):
            if not metrics[k]["empty"] and metrics[k]["area"] > 120:
                if metrics[k]["x_min"] > 3 and metrics[k]["y_max"] < vh - 3 and metrics[k]["x_max"] < vw - 3:
                    last_valid = k
                elif k > 10:
                    break
        valid_range = (2, max(12, min(n - 1, last_valid)))

    # 1. Scale calibration: video px -> 3x HD px
    if clip_cfg.get("scale_override"):
        scale_to_hd = float(clip_cfg["scale_override"])
    elif traj is not None and canon_info.get("ref_px_per_meter_at_ortho1"):
        # Compute analytic scale from Mixamo .fbx ortho_h AND cross-check against standing frame height
        ref_ortho = float(canon_info["ref_ortho_h"])
        clip_ortho = float(traj["ortho_h"])
        # Expected pixel height in this video at its ortho_h:
        canon_vid_h = float(canon_info["ref_standing_vid_h"])
        expected_vid_h = canon_vid_h * (ref_ortho / clip_ortho) * (vh / 360.0)
        analytic_scale = (target_hd_h / max(10.0, expected_vid_h))
        # On clips starting in grounded upright pose, measure f0..f4 standing height directly to neutralize Omni camera zoom drift!
        if root_mode in (
            "fbx_locked",
            "fbx_hips_recenter",
            "fbx_death_collapse",
            "fbx_jump_strip_z",
            "fbx_pounce_damped_z",
        ) and not metrics[0]["empty"]:
            h_init = float(np.median([metrics[k]["height"] for k in range(min(5, n)) if not metrics[k]["empty"]]))
            measured_scale = target_hd_h / max(20.0, h_init)
            # Clamp gently around canonical analytic ratio while allowing correction of Omni's own zoom bias (e.g. claw_3)
            ratio_vs_canon = h_init / max(1.0, expected_vid_h)
            if 0.78 <= ratio_vs_canon <= 1.25:
                scale_to_hd = 0.55 * analytic_scale + 0.45 * measured_scale
            elif root_mode == "fbx_pounce_damped_z":
                # Mixamo claw_pounce had huge 4.96m bounds, whereas Omni rendered Viego ~1.25x smaller than claw_1
                scale_to_hd = measured_scale
            else:
                scale_to_hd = analytic_scale
        else:
            scale_to_hd = analytic_scale
    elif bypass == "flying_dive_recenter" or bypass == "flying_death_rescue":
        # Match hover reference body torso scale
        ref_h = float(canon_info.get("entity_standing_vid_h", 145.0))
        scale_to_hd = target_hd_h / max(20.0, ref_h)
    elif bypass == "airborne_dash":
        # Viego horizontal dash: horizontal crown-to-boot length ≈ 1.02× standing height
        hs = [metrics[k]["width"] for k in range(min(8, n)) if not metrics[k]["empty"]]
        dash_w = float(np.median(hs)) if hs else 240.0
        scale_to_hd = (target_hd_h * 1.00) / max(40.0, dash_w)
    else:
        # Grounded pure-ingredients (idle, portrait run, mordecai shoot/reload, transform f0..5, priest cast f0..12)
        sample_end = min(10, n)
        hs = [metrics[k]["height"] for k in range(sample_end) if not metrics[k]["empty"]]
        init_h = float(np.median(hs)) if hs else (vh * 0.5)
        scale_to_hd = target_hd_h / max(20.0, init_h)

    # 2. Per-frame anchor_x and anchor_y (the video coordinate that maps to entity pivot)
    anchor_x = np.zeros(n, dtype=np.float32)
    anchor_y = np.zeros(n, dtype=np.float32)

    torso_cxs = np.array([m["torso_cx"] for m in metrics], dtype=np.float32)
    cys = np.array([m["cy"] for m in metrics], dtype=np.float32)
    foots = np.array([m["foot_y95"] for m in metrics], dtype=np.float32)

    if bypass == "transform_fixed_stage":
        # Fixed stage camera from frames 0..5 before Mordecai slams the lantern
        ax0 = float(np.median(torso_cxs[:6]))
        ay0 = float(np.median(foots[:6]))
        anchor_x[:] = ax0
        anchor_y[:] = ay0
        return scale_to_hd, anchor_x, anchor_y, valid_range

    if bypass == "cast_flare_suppress":
        # Fixed stage camera from initial standing frames 0..14 before pentagram erupts
        ax0 = float(np.median(torso_cxs[:14]))
        ay0 = float(np.median(foots[:14]))
        anchor_x[:] = ax0
        anchor_y[:] = ay0
        # Trim static breathing head/tail to focus on the ritual cast [14..158]
        valid_range = (min(16, n // 6), min(n - 1, max(n - 18, int(n * 0.84))))
        return scale_to_hd, anchor_x, anchor_y, valid_range

    if bypass == "portrait_run_cycle":
        # Smooth upper-torso X-centroid so horizontal drift is removed cleanly
        ax_smooth = ndimage.gaussian_filter1d(torso_cxs, sigma=2.0)
        # Constant floor at 85th percentile of foot_y95 (allowing brief airborne flight frames)
        ay_floor = float(np.percentile(foots, 85.0))
        anchor_x[:] = ax_smooth
        anchor_y[:] = ay_floor
        return scale_to_hd, anchor_x, anchor_y, valid_range

    if bypass == "airborne_dash":
        anchor_x[:] = ndimage.gaussian_filter1d(torso_cxs, sigma=1.5)
        # Hover torso center ~45% standing height ABOVE foot floor pivot so legs & flame tails stay clear!
        hover_offset_vid = (0.45 * target_hd_h) / max(0.05, scale_to_hd)
        anchor_y[:] = ndimage.gaussian_filter1d(cys, sigma=1.5) + hover_offset_vid
        return scale_to_hd, anchor_x, anchor_y, valid_range

    if bypass in ("flying_hover_cycle", "flying_dive_recenter", "flying_death_rescue"):
        # Erode mask slightly to track massive bat torso center instead of huge flapping wings
        bat_cxs, bat_cys = np.zeros(n, dtype=np.float32), np.zeros(n, dtype=np.float32)
        for k in range(n):
            er = ndimage.binary_erosion(core_masks[k], iterations=3)
            if np.sum(er) > 40:
                bys, bxs = np.where(er)
                bat_cxs[k] = float(np.median(bxs))
                bat_cys[k] = float(np.median(bys))
            else:
                bat_cxs[k] = metrics[k]["cx"]
                bat_cys[k] = metrics[k]["cy"]
        anchor_x[:] = ndimage.gaussian_filter1d(bat_cxs, sigma=1.5)
        anchor_y[:] = ndimage.gaussian_filter1d(bat_cys, sigma=1.5)
        if bypass == "flying_dive_recenter":
            valid_range = (min(14, n // 8), min(n - 1, int(n * 0.62)))
        return scale_to_hd, anchor_x, anchor_y, valid_range

    if root_mode == "stationary_grounded":
        # Idle / reload / portrait shoot: lock median foot baseline and smooth torso X
        anchor_x[:] = float(np.median(torso_cxs))
        anchor_y[:] = float(np.percentile(foots, 90.0))
        return scale_to_hd, anchor_x, anchor_y, valid_range

    # Mixamo-backed tracks (traj available)
    fbx_u_hips = np.array([interp_traj(traj["u_hips"], k, n) * vw for k in range(n)], dtype=np.float32)
    fbx_v_hips = np.array([(1.0 - interp_traj(traj["v_hips"], k, n)) * vh for k in range(n)], dtype=np.float32)
    fbx_y_feet = np.array([(1.0 - interp_traj(traj["v_feet_min"], k, n)) * vh for k in range(n)], dtype=np.float32)
    fbx_y_floor = (1.0 - float(traj["v_ground_floor"])) * vh

    # Ground calibration delta between video boot pixels and .fbx v_ground_floor on initial standing frames
    init_foots = float(np.median(foots[: max(3, min(6, n))]))

    if root_mode == "fbx_locked":
        # In-place grounded combat / locomotion
        anchor_x[:] = float(np.median(torso_cxs))
        # Use 90th percentile lowest boot pixel so sprint suspension frames lift naturally while stance rests on y=0!
        anchor_y[:] = float(np.percentile(foots, 90.0))
    elif root_mode == "fbx_hips_recenter":
        # Hit staggers & shoot recoil: cancel 160px horizontal travel in inplace="none"
        # Blend smoothed 2D torso X with FBX Hips delta so character stays strictly centered!
        fbx_dx = fbx_u_hips - float(np.median(fbx_u_hips[:5]))
        vid_smooth_x = ndimage.gaussian_filter1d(torso_cxs, sigma=1.5)
        anchor_x[:] = vid_smooth_x
        anchor_y[:] = float(np.median(foots[:6]))
    elif root_mode == "fbx_death_collapse":
        # Keep collapsing body horizontally over pivot; constant floor from initial stance frames & final corpse clamp
        vid_smooth_x = ndimage.gaussian_filter1d(torso_cxs, sigma=2.0)
        anchor_x[:] = vid_smooth_x
        # Final 20% of frames show corpse resting on the floor; use max of initial stance floor & corpse bottom so corpse never sinks or floats
        corpse_floor = float(np.percentile(foots[int(n * 0.78) :], 75.0))
        y_floor = max(init_foots, corpse_floor)
        anchor_y[:] = y_floor
    elif root_mode == "fbx_jump_strip_z":
        # Strip .fbx airborne vertical lift so Rigidbody2D drives jump arc cleanly
        anchor_x[:] = ndimage.gaussian_filter1d(torso_cxs, sigma=1.5)
        # While airborne, feet lift above fbx_y_floor (smaller image Y). Follow foot bottom gently with 15% damped tuck
        air_lift = np.minimum(0.0, fbx_y_feet - fbx_y_floor)
        # Calibrate video foot row: at frame 0 character stands at init_foots; at mid-air clamp foot bottom near ground + 15% tuck
        smooth_foots = ndimage.gaussian_filter1d(foots, sigma=1.5)
        # In pure grounded strip, anchor_y tracks 0.85*smooth_foots + 0.15*init_foots so tucked legs stay right above ground collider
        anchor_y[:] = 0.88 * smooth_foots + 0.12 * init_foots
    elif root_mode == "fbx_fall_idle":
        # Lock torso + leg-hang baseline cleanly for zero-jitter mid-air loop
        anchor_x[:] = float(np.median(torso_cxs))
        anchor_y[:] = float(np.median(foots))
    elif root_mode == "fbx_land_trim_air":
        # Trim mid-air pre-landing drop using FBX v_feet_min reaching within 0.035 of v_ground_floor!
        v_feet = np.array([interp_traj(traj["v_feet_min"], k, n) for k in range(n)])
        vg = float(traj["v_ground_floor"])
        touch_candidates = np.where(v_feet <= vg + 0.045)[0]
        k_touch = int(touch_candidates[0]) if len(touch_candidates) > 0 else n // 3
        k_touch = max(0, min(n - 8, k_touch - 1))
        valid_range = (k_touch, n - 1)
        anchor_x[:] = float(np.median(torso_cxs[k_touch:]))
        anchor_y[:] = float(np.percentile(foots[k_touch:], 85.0))
    elif root_mode == "fbx_roll_ground_contact":
        # For fall_to_roll, trim high pre-touch frames first if character starts way above ground
        if "fall_to_roll" in action:
            valid_range = (max(0, int(n * 0.10)), n - 1)
        anchor_x[:] = ndimage.gaussian_filter1d(torso_cxs, sigma=1.5)
        anchor_y[:] = ndimage.gaussian_filter1d(foots, sigma=1.5)
    elif root_mode == "fbx_pounce_damped_z":
        # Viego claw_3: keep 22% of leap height so pounce reads visually without flying out of hitbox
        anchor_x[:] = ndimage.gaussian_filter1d(torso_cxs, sigma=1.5)
        smooth_foots = ndimage.gaussian_filter1d(foots, sigma=1.5)
        anchor_y[:] = 0.78 * smooth_foots + 0.22 * init_foots
    else:
        anchor_x[:] = float(np.median(torso_cxs))
        anchor_y[:] = float(np.percentile(foots, 90.0))

    return scale_to_hd, anchor_x, anchor_y, valid_range


# ==============================================================================
# Stage D & E: 3x HD Placement, Ink-Preserving 3->1 Pixelizer, LAB Palette, Normal
# ==============================================================================

def warp_frame_to_hd_cell(
    rgba: np.ndarray,
    scale_to_hd: float,
    anchor_x: float,
    anchor_y: float,
    hd_w: int,
    hd_h: int,
    hd_pivot_x: int,
    hd_pivot_y_bottom: int,
) -> np.ndarray:
    """Place cleaned RGBA frame onto 3x HD cell with exact pivot alignment."""
    dst_pivot_y_top = hd_h - hd_pivot_y_bottom
    # Premultiply alpha for clean high-quality Lanczos resampling without dark/green halo ringing
    rgb_f = rgba[:, :, :3].astype(np.float32)
    a_f = (rgba[:, :, 3:4].astype(np.float32)) / 255.0
    premult = np.concatenate([rgb_f * a_f, a_f * 255.0], axis=2)

    M = np.float32([
        [scale_to_hd, 0.0, hd_pivot_x - scale_to_hd * anchor_x],
        [0.0, scale_to_hd, dst_pivot_y_top - scale_to_hd * anchor_y],
    ])
    warped = cv2.warpAffine(
        premult,
        M,
        (hd_w, hd_h),
        flags=cv2.INTER_LANCZOS4 if scale_to_hd >= 1.0 else cv2.INTER_AREA,
        borderMode=cv2.BORDER_CONSTANT,
        borderValue=(0.0, 0.0, 0.0, 0.0),
    )
    wa = np.clip(warped[:, :, 3], 0.0, 255.0)
    # Unpremultiply + crisp comic alpha sharpen
    w_rgb = np.zeros((hd_h, hd_w, 3), dtype=np.uint8)
    valid = wa > 1.0
    w_rgb[valid] = np.clip(warped[:, :, :3][valid] / (wa[valid, None] / 255.0), 0.0, 255.0).astype(np.uint8)

    out = np.zeros((hd_h, hd_w, 4), dtype=np.uint8)
    out[:, :, :3] = w_rgb
    out[:, :, 3] = np.where(wa >= 122.0, 255, 0).astype(np.uint8)
    return out


def downsample_nxn_ink_preserving(hd_cell: np.ndarray, factor: int = 3) -> np.ndarray:
    """
    Exact NxN -> 1x1 outline-preserving pixel downsampler (factor in {1, 2, 3}).
    Protects 1px black comic outlines, thin weapons, and glowing eyes/embers.
    """
    if factor <= 1:
        out = hd_cell.copy()
        op = out[:, :, 3] >= 128
        out[~op] = 0
        out[op, 3] = 255
        return out

    hh, hw = hd_cell.shape[:2]
    pw, ph = hw // factor, hh // factor
    n_sub = factor * factor
    blocks = hd_cell.reshape(ph, factor, pw, factor, 4).transpose(0, 2, 1, 3, 4).reshape(ph, pw, n_sub, 4)
    a_blk = blocks[:, :, :, 3]
    op_mask = a_blk >= 128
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

    r_sub, g_sub, b_sub = rgb_f[:, :, :, 0], rgb_f[:, :, :, 1], rgb_f[:, :, :, 2]
    is_crimson_sub = op_mask & ((r_sub - np.maximum(g_sub, b_sub)) > 55.0) & (r_sub > 120.0)
    is_amber_sub = op_mask & (r_sub > 175.0) & (g_sub > 90.0) & (b_sub < 75.0) & ((r_sub - b_sub) > 105.0)
    is_accent_sub = is_crimson_sub | is_amber_sub
    accent_cnt = np.sum(is_accent_sub, axis=2)

    is_boundary_blk = op_cnt < n_sub
    contrast = np.max(np.where(op_mask, lum, 0.0), axis=2) - np.min(np.where(op_mask, lum, 255.0), axis=2)
    choose_ink = is_solid & (ink_cnt >= ink_thresh) & (is_boundary_blk | (contrast > 48.0) | (ink_cnt >= solid_thresh))
    choose_accent = is_solid & (~choose_ink) & (accent_cnt >= acc_thresh)

    op_w = op_mask[..., None].astype(np.float32)
    mean_rgb = np.sum(rgb_f * op_w, axis=2) / np.maximum(1.0, op_cnt[..., None].astype(np.float32))
    dist_to_mean = np.sum((rgb_f - mean_rgb[:, :, None, :]) ** 2, axis=3)
    dist_to_mean = np.where(op_mask, dist_to_mean, 1e12)
    medoid_idx = np.argmin(dist_to_mean, axis=2)

    lum_for_ink = np.where(is_ink_sub, lum, 1e9)
    ink_idx = np.argmin(lum_for_ink, axis=2)

    chroma = (r_sub - np.minimum(g_sub, b_sub))
    chroma_for_acc = np.where(is_accent_sub, chroma, -1e9)
    acc_idx = np.argmax(chroma_for_acc, axis=2)

    final_idx = np.where(choose_ink, ink_idx, np.where(choose_accent, acc_idx, medoid_idx))
    iy, ix = np.meshgrid(np.arange(ph), np.arange(pw), indexing="ij")
    chosen_rgb = blocks[iy, ix, final_idx, :3]

    out[is_solid, :3] = chosen_rgb[is_solid]
    out[is_solid, 3] = 255
    return out


def downsample_3x3_ink_preserving(hd_cell: np.ndarray) -> np.ndarray:
    return downsample_nxn_ink_preserving(hd_cell, factor=3)


def rgb_to_lab_flat(rgb_u8: np.ndarray) -> np.ndarray:
    img = rgb_u8.reshape(1, -1, 3)
    return cv2.cvtColor(img, cv2.COLOR_RGB2LAB).reshape(-1, 3).astype(np.float32)


def build_entity_palette(
    pixel_frames: List[np.ndarray],
    palette_size: int,
    accent_kind: str,
) -> np.ndarray:
    """
    Fit an entity-wide CIELAB palette with reserved Ink + Accent slots so tiny glowing eyes
    and lantern flames survive quantization cleanly across all animations.
    Returns (K, 3) uint8 RGB palette.
    """
    pts = []
    for frm in pixel_frames:
        op = frm[:, :, 3] >= 128
        if np.any(op):
            pts.append(frm[op][:, :3])
    if not pts:
        return np.array([[10, 10, 12], [220, 220, 220]], dtype=np.uint8)
    all_rgb = np.concatenate(pts, axis=0)
    # Deterministic subsample to at most 80,000 pixels for fast KMeans
    if len(all_rgb) > 80000:
        stride = len(all_rgb) // 80000
        all_rgb = all_rgb[::stride]

    f = all_rgb.astype(np.float32)
    lum = 0.299 * f[:, 0] + 0.587 * f[:, 1] + 0.114 * f[:, 2]

    def kmeans_centers(sub_rgb: np.ndarray, k: int) -> np.ndarray:
        if len(sub_rgb) == 0 or k <= 0:
            return np.zeros((0, 3), dtype=np.uint8)
        if len(sub_rgb) <= k:
            return sub_rgb[:k].astype(np.uint8)
        lab = rgb_to_lab_flat(sub_rgb)
        criteria = (cv2.TERM_CRITERIA_EPS + cv2.TERM_CRITERIA_MAX_ITER, 25, 0.5)
        cv2.setRNGSeed(42)
        _, _, centers_lab = cv2.kmeans(lab, k, None, criteria, 3, cv2.KMEANS_PP_CENTERS)
        c_rgb = cv2.cvtColor(np.clip(centers_lab, 0, 255).astype(np.uint8).reshape(1, -1, 3), cv2.COLOR_LAB2RGB).reshape(-1, 3)
        return c_rgb

    palette_parts = []
    # 1. Reserved 2 Ink slots
    ink_pts = all_rgb[lum < 48.0]
    if len(ink_pts) > 20:
        palette_parts.append(kmeans_centers(ink_pts, 2))
    else:
        palette_parts.append(np.array([[16, 16, 18], [38, 36, 40]], dtype=np.uint8))

    # 2. Reserved Accent slots (3 slots)
    if accent_kind == "amber":
        acc_mask = (f[:, 0] > 165) & (f[:, 1] > 85) & (f[:, 2] < 85) & ((f[:, 0] - f[:, 2]) > 85)
    elif accent_kind == "crimson":
        acc_mask = ((f[:, 0] - np.maximum(f[:, 1], f[:, 2])) > 45) & (f[:, 0] > 105)
    else:
        acc_mask = (lum > 175) & (np.abs(f[:, 0] - f[:, 2]) < 28)

    acc_pts = all_rgb[acc_mask]
    n_acc = min(3, max(0, palette_size - 5))
    if len(acc_pts) > 15 and n_acc > 0:
        palette_parts.append(kmeans_centers(acc_pts, n_acc))
        used_acc = n_acc
    else:
        used_acc = 0

    # 3. Main body colors
    main_k = max(2, palette_size - len(palette_parts[0]) - used_acc)
    body_pts = all_rgb[lum >= 40.0]
    if len(body_pts) < main_k * 4:
        body_pts = all_rgb
    palette_parts.append(kmeans_centers(body_pts, main_k))

    pal = np.concatenate(palette_parts, axis=0)
    # Sort by luminance for tidy palette swatch visualization
    p_lum = 0.299 * pal[:, 0] + 0.587 * pal[:, 1] + 0.114 * pal[:, 2]
    pal = pal[np.argsort(p_lum)]
    return pal


def apply_palette(rgba: np.ndarray, palette_rgb: np.ndarray) -> np.ndarray:
    out = rgba.copy()
    op = rgba[:, :, 3] >= 128
    if not np.any(op):
        return out
    px_lab = rgb_to_lab_flat(rgba[op][:, :3])
    pal_lab = rgb_to_lab_flat(palette_rgb)
    # Compute squared Euclidean distance in CIELAB
    dists = np.sum((px_lab[:, None, :] - pal_lab[None, :, :]) ** 2, axis=2)
    nearest = np.argmin(dists, axis=1)
    mapped = np.zeros_like(rgba[:, :, :3])
    mapped[op] = palette_rgb[nearest]
    out[:, :, :3] = mapped
    return out


def generate_normal_map(rgba_strip: np.ndarray, target_height_px: int = 64) -> np.ndarray:
    """
    Synthesize Unity URP Sprite-Lit-Default tangent-space normal map from silhouette EDT dome
    + gentle interior luminance relief. Background = flat (128, 128, 255).
    """
    h, w = rgba_strip.shape[:2]
    mask = rgba_strip[:, :, 3] >= 128
    rgb = rgba_strip[:, :, :3].astype(np.float32) / 255.0

    # EDT silhouette height dome (scales smoothly for HD continuous sprites, keeps 9.0px for 64px low_discrete)
    dome_radius = 9.0 * max(1.0, float(target_height_px) / 64.0)
    edt = ndimage.distance_transform_edt(mask).astype(np.float32)
    edt_clamped = np.minimum(edt, dome_radius) / dome_radius
    dome = np.power(edt_clamped, 0.62)

    # Subtle interior armor/fold luminance relief
    lum = 0.299 * rgb[:, :, 0] + 0.587 * rgb[:, :, 1] + 0.114 * rgb[:, :, 2]
    lum_smooth = cv2.GaussianBlur(lum, (3, 3), 0.7)
    height = dome * 1.15 + lum_smooth * 0.22 * (edt > 1.2).astype(np.float32)

    # Zero outside foreground + smooth across mask boundary slightly for clean edge slope
    gx = cv2.Sobel(height, cv2.CV_32F, 1, 0, ksize=3) * 0.25
    gy = cv2.Sobel(height, cv2.CV_32F, 0, 1, ksize=3) * 0.25

    # Unity tangent space: +X right, +Y UP (opposite image row index!), +Z out of screen
    nx = -gx * 2.2
    ny = +gy * 2.2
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


# ==============================================================================
# Stage F: Packing, GIF Previews & QA Contact Sheets
# ==============================================================================

def save_palette_swatch(pal: np.ndarray, out_path: str):
    sw = 24
    w = len(pal) * sw
    img = Image.new("RGB", (w, sw))
    draw = ImageDraw.Draw(img)
    for i, c in enumerate(pal):
        draw.rectangle([i * sw, 0, (i + 1) * sw - 1, sw - 1], fill=tuple(int(x) for x in c))
    img.save(out_path)


def save_animated_gif(pixel_cells: List[np.ndarray], durs_ms: List[float], out_path: str, scale: int = 3):
    if not pixel_cells:
        return
    ph, pw = pixel_cells[0].shape[:2]
    # Dark slate checkerboard background for high visibility in macOS Finder / QuickLook
    bg = np.zeros((ph * scale, pw * scale, 3), dtype=np.uint8)
    tile = 8 * scale
    yy, xx = np.meshgrid(np.arange(ph * scale), np.arange(pw * scale), indexing="ij")
    checker = ((yy // tile) + (xx // tile)) % 2 == 0
    bg[checker] = [28, 30, 36]
    bg[~checker] = [38, 41, 49]

    pil_frames = []
    for cell in pixel_cells:
        up = cv2.resize(cell, (pw * scale, ph * scale), interpolation=cv2.INTER_NEAREST)
        a = (up[:, :, 3:4] > 127)
        comp = np.where(a, up[:, :, :3], bg)
        pil_frames.append(Image.fromarray(comp, mode="RGB"))

    pil_frames[0].save(
        out_path,
        save_all=True,
        append_images=pil_frames[1:],
        duration=[max(30, int(round(d))) for d in durs_ms],
        loop=0,
        optimize=False,
    )


def render_qa_contact_sheet(
    entity_id: str,
    entity_cfg: dict,
    clip_results: List[dict],
    out_path: str,
):
    """Build a crisp diagnostic QA sheet showing all animations, floor baselines, pivots & timings."""
    pw, ph = entity_cfg["cell_w_px"], entity_cfg["cell_h_px"]
    px_pivot = entity_cfg["pivot_x_px"]
    py_pivot_bot = entity_cfg["pivot_y_px"]
    scale = 2 if pw <= 180 else 1

    cw, ch = pw * scale, ph * scale
    label_w = 240
    header_h = 26
    pad = 8

    max_cols = max((len(r["pixel_cells"]) for r in clip_results), default=1)
    sheet_w = label_w + max_cols * cw + pad * 2
    row_h = ch + header_h + pad
    sheet_h = 44 + len(clip_results) * row_h + pad

    canvas = Image.new("RGB", (sheet_w, sheet_h), (18, 20, 26))
    draw = ImageDraw.Draw(canvas)
    font = ImageFont.load_default()

    title = (
        f"ENTITY: {entity_id}  |  Cell: {pw}x{ph}px (3x HD: {pw*3}x{ph*3})  |  "
        f"Pivot: ({px_pivot}, {py_pivot_bot})  |  TargetH: {entity_cfg['target_height_px']}px  |  "
        f"Pal: {entity_cfg['palette_size']} cols"
    )
    draw.text((12, 12), title, fill=(235, 240, 245), font=font)

    pivot_y_top = ch - py_pivot_bot * scale
    pivot_x_img = px_pivot * scale

    for row_idx, res in enumerate(clip_results):
        y0 = 44 + row_idx * row_h
        action = res["action"]
        total_ms = int(round(sum(res["frame_durations_ms"])))
        meta_line1 = f"{action}  ({'LOOP' if res['is_loop'] else 'ONCE'})"
        meta_line2 = f"{len(res['pixel_cells'])}f | {total_ms}ms | {res['stretch_ratio_restored']:.2f}x"
        meta_line3 = f"mode: {res['root_mode']}"
        draw.text((12, y0 + header_h + 10), meta_line1, fill=(255, 215, 130), font=font)
        draw.text((12, y0 + header_h + 28), meta_line2, fill=(170, 210, 255), font=font)
        draw.text((12, y0 + header_h + 46), meta_line3, fill=(150, 160, 175), font=font)

        for col_idx, cell in enumerate(res["pixel_cells"]):
            x0 = label_w + col_idx * cw
            yc = y0 + header_h
            # Dark checkerboard box
            box = np.zeros((ch, cw, 3), dtype=np.uint8)
            box[:, :] = (30, 33, 40)
            up = cv2.resize(cell, (cw, ch), interpolation=cv2.INTER_NEAREST)
            a = up[:, :, 3:4] > 127
            comp = np.where(a, up[:, :, :3], box)
            canvas.paste(Image.fromarray(comp, mode="RGB"), (x0, yc))

            # Borders + cyan floor baseline + magenta vertical pivot
            draw.rectangle([x0, yc, x0 + cw - 1, yc + ch - 1], outline=(55, 62, 75))
            draw.line([(x0, yc + pivot_y_top), (x0 + cw - 1, yc + pivot_y_top)], fill=(0, 210, 220), width=1)
            draw.line([(x0 + pivot_x_img, yc), (x0 + pivot_x_img, yc + ch - 1)], fill=(230, 60, 190), width=1)

            f_idx = res["selected_source_frames"][col_idx]
            d_ms = int(round(res["frame_durations_ms"][col_idx]))
            draw.text((x0 + 4, y0 + 6), f"f{f_idx} | {d_ms}ms", fill=(200, 205, 215), font=font)

    canvas.save(out_path)


# ==============================================================================
# Main Pipeline Orchestrator
# ==============================================================================

def load_manual_override_frames(clip_id: str) -> Optional[List[np.ndarray]]:
    """Allow dropping manual override PNGs into design/spritesheets/overrides/<clip_id>/."""
    ov_dir = os.path.join(OVERRIDES_DIR, clip_id)
    if not os.path.isdir(ov_dir):
        return None
    files = sorted(f for f in os.listdir(ov_dir) if f.lower().endswith(".png"))
    if not files:
        return None
    frames = []
    for fn in files:
        im = Image.open(os.path.join(ov_dir, fn)).convert("RGBA")
        frames.append(np.array(im, dtype=np.uint8))
    return frames


def compute_entity_canonical_scale(
    entity_id: str,
    entity_cfg: dict,
    trajectories: dict,
    clips_by_id: dict,
) -> dict:
    """Measure canonical standing height from the entity's cleanest reference clip once."""
    canon_clip_id = entity_cfg.get("canonical_standing_clip")
    canon_ref = entity_cfg.get("canonical_mixamo_ref")
    info = {}
    if canon_clip_id and canon_clip_id in clips_by_id:
        ccfg = clips_by_id[canon_clip_id]
        vpath = os.path.join(ROOT_DIR, ccfg["video_path"])
        frames, _ = load_video_frames(vpath)
        bg = estimate_bg_color(frames)
        hs = []
        for k in range(min(8, len(frames))):
            _, _, cm = key_and_clean_frame(frames[k], bg, ccfg["vfx_policy"])
            m = mask_metrics(cm)
            if not m["empty"]:
                hs.append(m["height"])
        vid_h = float(np.median(hs)) if hs else 150.0
        # Account for 360x640 vs 640x360 so canon_vid_h matches 360p reference height
        vh = frames[0].shape[0]
        info["entity_standing_vid_h"] = vid_h

        # Also measure from the canonical Mixamo video itself (if different clip) so ortho_h matches accurately!
        if canon_ref and canon_ref in trajectories:
            ref_clip = None
            for c in clips_by_id.values():
                if c["entity_id"] == entity_id and c.get("mixamo_ref") == canon_ref:
                    ref_clip = c
                    break
            if ref_clip is not None:
                rvpath = os.path.join(ROOT_DIR, ref_clip["video_path"])
                rframes, _ = load_video_frames(rvpath)
                rbg = estimate_bg_color(rframes)
                rhs = []
                for k in range(min(5, len(rframes))):
                    _, _, rcm = key_and_clean_frame(rframes[k], rbg, ref_clip["vfx_policy"])
                    rm = mask_metrics(rcm)
                    if not rm["empty"]:
                        rhs.append(rm["height"])
                r_vid_h = float(np.median(rhs)) if rhs else vid_h
                info["ref_ortho_h"] = float(trajectories[canon_ref]["ortho_h"])
                info["ref_standing_vid_h"] = r_vid_h
                info["ref_px_per_meter_at_ortho1"] = r_vid_h * info["ref_ortho_h"]
    return info


def process_entity(
    entity_id: str,
    entity_cfg: dict,
    entity_clips: List[dict],
    trajectories: dict,
    out_root: str = OUT_ROOT,
    target_clip_ids: Optional[set] = None,
    supersample: int = 3,
    salience_gamma: float = 0.58,
):
    print(f"\n==================== ENTITY: {entity_id} ({len(entity_clips)} clips) ====================")
    clips_by_id = {c["clip_id"]: c for c in entity_clips}
    canon_info = compute_entity_canonical_scale(entity_id, entity_cfg, trajectories, clips_by_id)
    print(f"  [ScalePrior] {canon_info}")

    out_ent = os.path.join(out_root, entity_id)
    hd_dir = os.path.join(out_ent, "strips_hd")
    px_dir = os.path.join(out_ent, "strips_pixel")
    prev_dir = os.path.join(out_ent, "preview")
    os.makedirs(hd_dir, exist_ok=True)
    os.makedirs(px_dir, exist_ok=True)
    os.makedirs(prev_dir, exist_ok=True)

    pw, ph = int(entity_cfg["cell_w_px"]), int(entity_cfg["cell_h_px"])
    px_piv, py_piv = int(entity_cfg["pivot_x_px"]), int(entity_cfg["pivot_y_px"])
    hw, hh = pw * supersample, ph * supersample
    hx_piv, hy_piv = px_piv * supersample, py_piv * supersample

    stage1_results = []
    entity_palette_samples = []

    for ccfg in entity_clips:
        cid = ccfg["clip_id"]
        if target_clip_ids is not None and cid not in target_clip_ids:
            continue

        # Check manual override PNGs first
        ov_frames = load_manual_override_frames(cid)
        if ov_frames is not None:
            print(f"  [Override] {cid}: using {len(ov_frames)} PNGs from overrides/")
            pixel_cells = ov_frames
            hd_cells = [cv2.resize(c, (hw, hh), interpolation=cv2.INTER_NEAREST) for c in ov_frames]
            sel_idxs = list(range(len(ov_frames)))
            durs_ms = [100.0] * len(ov_frames)
            restore_ratio = 1.0
            stage1_results.append({
                "cfg": ccfg,
                "action": ccfg["action"],
                "clip_id": cid,
                "is_loop": ccfg["is_loop"],
                "root_mode": "manual_override",
                "hd_cells": hd_cells,
                "pixel_raw_cells": pixel_cells,
                "selected_source_frames": sel_idxs,
                "frame_durations_ms": durs_ms,
                "stretch_ratio_restored": restore_ratio,
            })
            if not ccfg.get("exclude_from_entity_palette"):
                entity_palette_samples.extend(pixel_cells)
            continue

        vpath = os.path.join(ROOT_DIR, ccfg["video_path"])
        frames, vid_fps = load_video_frames(vpath)
        bg = estimate_bg_color(frames)

        cleaned_rgbas = []
        render_masks = []
        core_masks = []
        metrics = []
        for frm in frames:
            rgba, rmask, cmask = key_and_clean_frame(frm, bg, ccfg["vfx_policy"])
            cleaned_rgbas.append(rgba)
            render_masks.append(rmask)
            core_masks.append(cmask)
            metrics.append(mask_metrics(cmask))

        traj = trajectories.get(ccfg["mixamo_ref"]) if ccfg.get("mixamo_ref") else None
        scale_to_hd, ax, ay, valid_range = resolve_clip_alignment(
            ccfg, entity_cfg, canon_info, traj, render_masks, core_masks, metrics, target_supersample=supersample
        )
        sel_idxs, durs_ms, restore_ratio = select_keyframes(
            ccfg, render_masks, core_masks, metrics, ax, ay, traj, vid_fps, valid_range, salience_gamma=salience_gamma
        )

        # Render supersampled HD cells + check out-of-bounds margin clipping
        hd_cells = []
        px_raw_cells = []
        clip_warnings = []
        for idx in sel_idxs:
            hdc = warp_frame_to_hd_cell(
                cleaned_rgbas[idx], scale_to_hd, float(ax[idx]), float(ay[idx]), hw, hh, hx_piv, hy_piv
            )
            hd_cells.append(hdc)
            pxc = downsample_nxn_ink_preserving(hdc, factor=supersample)
            px_raw_cells.append(pxc)
            ys, xs = np.where(pxc[:, :, 3] >= 128)
            if len(xs) > 0:
                if np.min(xs) == 0 or np.max(xs) == pw - 1 or np.min(ys) == 0 or np.max(ys) == ph - 1:
                    clip_warnings.append(idx)

        warn_str = f" [CLIP_EDGE:{clip_warnings}]" if clip_warnings else ""
        print(
            f"  [OK] {cid:32s} | scale={scale_to_hd:.3f} | frames={sel_idxs} | total={int(round(sum(durs_ms)))}ms ({restore_ratio:.2f}x){warn_str}"
        )

        stage1_results.append({
            "cfg": ccfg,
            "action": ccfg["action"],
            "clip_id": cid,
            "is_loop": ccfg["is_loop"],
            "root_mode": ccfg["bypass_mode"] or ccfg["root_mode"],
            "hd_cells": hd_cells,
            "pixel_raw_cells": px_raw_cells,
            "selected_source_frames": sel_idxs,
            "frame_durations_ms": durs_ms,
            "stretch_ratio_restored": restore_ratio,
        })
        if not ccfg.get("exclude_from_entity_palette"):
            entity_palette_samples.extend(px_raw_cells)

    if not stage1_results:
        return

    # Fit shared entity-wide master palette (even when building single clip, fallback cleanly to its frames)
    pal = build_entity_palette(
        entity_palette_samples if entity_palette_samples else stage1_results[0]["pixel_raw_cells"],
        int(entity_cfg["palette_size"]),
        entity_cfg["accent_kind"],
    )
    save_palette_swatch(pal, os.path.join(out_ent, "palette.png"))

    atlas_rows_px = []
    atlas_rows_nm = []
    atlas_sprites_meta = []

    # First quantize & export each strip + normal + GIF
    for row_idx, res in enumerate(stage1_results):
        ccfg = res["cfg"]
        cid = res["clip_id"]
        if ccfg.get("palette_override_size"):
            clip_pal = build_entity_palette(res["pixel_raw_cells"], int(ccfg["palette_override_size"]), "crimson")
        else:
            clip_pal = pal

        px_quant_cells = [apply_palette(c, clip_pal) for c in res["pixel_raw_cells"]]
        res["pixel_cells"] = px_quant_cells

        hd_strip = np.concatenate(res["hd_cells"], axis=1)
        px_strip = np.concatenate(px_quant_cells, axis=1)
        nm_strip = generate_normal_map(px_strip, target_height_px=int(entity_cfg["target_height_px"]))

        Image.fromarray(hd_strip, mode="RGBA").save(os.path.join(hd_dir, f"{cid}_hd.png"))
        Image.fromarray(px_strip, mode="RGBA").save(os.path.join(px_dir, f"{cid}.png"))
        Image.fromarray(nm_strip, mode="RGB").save(os.path.join(px_dir, f"{cid}_normal.png"))
        save_animated_gif(px_quant_cells, res["frame_durations_ms"], os.path.join(prev_dir, f"{cid}.gif"), scale=3)

        meta = {
            "clip_id": cid,
            "entity_id": entity_id,
            "action": res["action"],
            "frame_count": len(px_quant_cells),
            "cell_w": pw,
            "cell_h": ph,
            "hd_cell_w": hw,
            "hd_cell_h": hh,
            "ppu_pixel": entity_cfg["ppu_pixel"],
            "ppu_hd": entity_cfg["ppu_hd"],
            "pivot_px": [px_piv, py_piv],
            "pivot_norm": [round(px_piv / float(pw), 6), round(py_piv / float(ph), 6)],
            "is_loop": bool(res["is_loop"]),
            "source_video": ccfg["video_path"],
            "stretch_ratio_restored": round(float(res["stretch_ratio_restored"]), 4),
            "selected_source_frames": res["selected_source_frames"],
            "frame_durations_ms": res["frame_durations_ms"],
            "total_duration_sec": round(sum(res["frame_durations_ms"]) / 1000.0, 4),
        }
        with open(os.path.join(px_dir, f"{cid}_meta.json"), "w", encoding="utf-8") as mf:
            json.dump(meta, mf, indent=2, ensure_ascii=False)

        atlas_rows_px.append(px_strip)
        atlas_rows_nm.append(nm_strip)

    # Assemble Master Atlas (only when all entity clips were processed or full atlas available)
    if target_clip_ids is None:
        max_w = max(r.shape[1] for r in atlas_rows_px)
        total_h = len(atlas_rows_px) * ph
        atlas_px = np.zeros((total_h, max_w, 4), dtype=np.uint8)
        atlas_nm = np.zeros((total_h, max_w, 3), dtype=np.uint8)
        atlas_nm[:, :, 0] = 128
        atlas_nm[:, :, 1] = 128
        atlas_nm[:, :, 2] = 255

        for r_i, (r_px, r_nm, res) in enumerate(zip(atlas_rows_px, atlas_rows_nm, stage1_results)):
            y_top = r_i * ph
            w_row = r_px.shape[1]
            atlas_px[y_top : y_top + ph, :w_row] = r_px
            atlas_nm[y_top : y_top + ph, :w_row] = r_nm
            # Unity texture space uses bottom-up Y!
            y_unity_bottom = total_h - (y_top + ph)
            for c_i in range(len(res["pixel_cells"])):
                atlas_sprites_meta.append({
                    "name": f"{res['clip_id']}_{c_i:02d}",
                    "clip_id": res["clip_id"],
                    "action": res["action"],
                    "frame_index": c_i,
                    "duration_ms": res["frame_durations_ms"][c_i],
                    "rect_unity": [c_i * pw, y_unity_bottom, pw, ph],
                    "pivot_norm": [round(px_piv / float(pw), 6), round(py_piv / float(ph), 6)],
                })

        Image.fromarray(atlas_px, mode="RGBA").save(os.path.join(out_ent, f"{entity_id}_atlas_pixel.png"))
        Image.fromarray(atlas_nm, mode="RGB").save(os.path.join(out_ent, f"{entity_id}_atlas_pixel_normal.png"))
        atlas_json = {
            "entity_id": entity_id,
            "atlas_w": max_w,
            "atlas_h": total_h,
            "cell_w": pw,
            "cell_h": ph,
            "ppu": entity_cfg["ppu_pixel"],
            "pivot_px": [px_piv, py_piv],
            "pivot_norm": [round(px_piv / float(pw), 6), round(py_piv / float(ph), 6)],
            "animations": [
                {
                    "clip_id": r["clip_id"],
                    "action": r["action"],
                    "row_index": i,
                    "frame_count": len(r["pixel_cells"]),
                    "is_loop": bool(r["is_loop"]),
                    "frame_durations_ms": r["frame_durations_ms"],
                    "total_duration_sec": round(sum(r["frame_durations_ms"]) / 1000.0, 4),
                    "sprites": [f"{r['clip_id']}_{k:02d}" for k in range(len(r["pixel_cells"]))],
                }
                for i, r in enumerate(stage1_results)
            ],
            "rects": atlas_sprites_meta,
        }
        with open(os.path.join(out_ent, f"{entity_id}_atlas_pixel.json"), "w", encoding="utf-8") as af:
            json.dump(atlas_json, af, indent=2, ensure_ascii=False)

    render_qa_contact_sheet(
        entity_id, entity_cfg, stage1_results, os.path.join(prev_dir, f"{entity_id}_qa_contact.png")
    )
    print(f"  [SAVED] Atlas & QA Contact Sheet -> {out_ent}")


def apply_hd_continuous_profile(manifest: dict) -> dict:
    """
    Rework profile: 2x world-invariant resolution (128px @ PPU=64 -> 2.0 Unity units),
    2.0-2.2x denser continuous frames, expanded 36-48 color CIELAB palette.
    """
    import copy

    hd_manifest = copy.deepcopy(manifest)
    for eid, ecfg in hd_manifest["entities"].items():
        ecfg["target_height_px"] = int(ecfg["target_height_px"]) * 2
        ecfg["cell_w_px"] = int(ecfg["cell_w_px"]) * 2
        ecfg["cell_h_px"] = int(ecfg["cell_h_px"]) * 2
        ecfg["pivot_x_px"] = int(ecfg["pivot_x_px"]) * 2
        ecfg["pivot_y_px"] = int(ecfg["pivot_y_px"]) * 2
        ecfg["ppu_pixel"] = int(ecfg["ppu_pixel"]) * 2
        ecfg["ppu_hd"] = int(ecfg["ppu_pixel"]) * 2
        ecfg["palette_size"] = max(36, int(ecfg["palette_size"]) * 2)

    for ccfg in hd_manifest["clips"]:
        base_n = int(ccfg["target_frame_count"])
        if ccfg["is_loop"]:
            ccfg["target_frame_count"] = min(12, max(8, base_n * 2))
        else:
            ccfg["target_frame_count"] = min(20, max(8, int(round(base_n * 2.2))))
        if ccfg.get("palette_override_size"):
            ccfg["palette_override_size"] = max(48, int(ccfg["palette_override_size"]))
        # Clear explicit low-res keyframes so HD continuous re-samples densely
        ccfg["explicit_keyframes"] = None
    return hd_manifest


def main():
    parser = argparse.ArgumentParser(description="Build Blood Debt 2D Sprite Sheets & Normal Maps.")
    parser.add_argument("--init-manifest", action="store_true", help="Create/reset pipeline_manifest.json and exit.")
    parser.add_argument("--all", action="store_true", help="Process all 8 entities (50 clips).")
    parser.add_argument("--entity", nargs="+", default=None, help="Process specific entity ID(s).")
    parser.add_argument("--clip", nargs="+", default=None, help="Process specific clip ID(s).")
    parser.add_argument(
        "--profile",
        choices=["low_discrete", "hd_continuous"],
        default="low_discrete",
        help="Output style profile (default: low_discrete 64px @ PPU=32; hd_continuous = 128px @ PPU=64 denser frames).",
    )
    parser.add_argument("--out-dir", default=None, help="Optional custom output directory root.")
    args = parser.parse_args()

    out_root = os.path.abspath(args.out_dir) if args.out_dir else (
        os.path.join(ROOT_DIR, "design", "spritesheets_hd_continuous") if args.profile == "hd_continuous" else OUT_ROOT
    )
    os.makedirs(OUT_ROOT, exist_ok=True)
    os.makedirs(out_root, exist_ok=True)
    if args.init_manifest or not os.path.isfile(MANIFEST_PATH):
        manifest = build_default_manifest()
        with open(MANIFEST_PATH, "w", encoding="utf-8") as mf:
            json.dump(manifest, mf, indent=2, ensure_ascii=False)
        print(f"[INFO] Wrote manifest ({len(manifest['clips'])} clips) -> {MANIFEST_PATH}")
        if args.init_manifest and not (args.all or args.entity or args.clip):
            return
    else:
        with open(MANIFEST_PATH, "r", encoding="utf-8") as mf:
            manifest = json.load(mf)

    if args.profile == "hd_continuous":
        manifest = apply_hd_continuous_profile(manifest)
        supersample = 2
        salience_gamma = 0.20
    else:
        supersample = 3
        salience_gamma = 0.58

    if not os.path.isfile(TRAJ_PATH):
        raise RuntimeError(f"Missing {TRAJ_PATH}. Run: python3 tools/extract_fbx_trajectories.py")
    with open(TRAJ_PATH, "r", encoding="utf-8") as tf:
        trajectories = json.load(tf)

    if not (args.all or args.entity or args.clip):
        parser.print_help()
        return

    clips_by_entity: Dict[str, List[dict]] = {}
    for c in manifest["clips"]:
        clips_by_entity.setdefault(c["entity_id"], []).append(c)

    target_clips = set(args.clip) if args.clip else None
    if args.clip:
        target_entities = [eid for eid, clist in clips_by_entity.items() if any(c["clip_id"] in target_clips for c in clist)]
    elif args.entity:
        target_entities = args.entity
    else:
        target_entities = list(manifest["entities"].keys())

    for eid in target_entities:
        if eid not in manifest["entities"]:
            print(f"[WARN] Unknown entity '{eid}'", file=sys.stderr)
            continue
        process_entity(
            eid,
            manifest["entities"][eid],
            clips_by_entity.get(eid, []),
            trajectories,
            out_root=out_root,
            target_clip_ids=target_clips,
            supersample=supersample,
            salience_gamma=salience_gamma,
        )

    print("\n[ALL DONE]")


if __name__ == "__main__":
    main()
