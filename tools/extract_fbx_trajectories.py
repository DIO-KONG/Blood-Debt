#!/usr/bin/env python3
"""
Extract deterministic 2D camera projection metadata and per-frame bone trajectories
from all Mixamo .fbx clips matching tools/mixamo_to_omni_ref.py.

Usage:
  python3 tools/extract_fbx_trajectories.py
"""

import json
import math
import os
import shutil
import subprocess
import sys

ROOT_DIR = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
DEFAULT_CONFIG = os.path.join(ROOT_DIR, "tools", "mixamo_jobs_config.json")
DEFAULT_RATIOS = os.path.join(ROOT_DIR, "design", "raw_assets", "mixamo_stretch_ratios.json")
DEFAULT_OUT = os.path.join(ROOT_DIR, "design", "spritesheets", "_cache", "mixamo_bone_trajectories.json")

DEFAULT_BLENDER_PATHS = [
    "/Applications/Blender.app/Contents/MacOS/Blender",
    shutil.which("blender") or "",
]


def find_blender() -> str:
    for path in DEFAULT_BLENDER_PATHS:
        if path and os.path.isfile(path) and os.access(path, os.X_OK):
            return path
    raise RuntimeError("Blender executable not found.")


def run_via_blender():
    blender_bin = find_blender()
    script_path = os.path.abspath(__file__)
    cmd = [
        blender_bin,
        "--background",
        "--factory-startup",
        "--python-exit-code",
        "1",
        "--python",
        script_path,
        "--",
    ] + sys.argv[1:]
    print(f"[INFO] Running FBX trajectory extractor via Blender: {blender_bin}")
    res = subprocess.run(cmd)
    sys.exit(res.returncode)


def blender_main():
    import argparse
    import bpy
    from mathutils import Vector

    argv = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    parser = argparse.ArgumentParser()
    parser.add_argument("--config", default=DEFAULT_CONFIG)
    parser.add_argument("--ratios", default=DEFAULT_RATIOS)
    parser.add_argument("--output", default=DEFAULT_OUT)
    parser.add_argument("--samples", type=int, default=76)
    parser.add_argument("--width", type=int, default=1280)
    parser.add_argument("--height", type=int, default=720)
    parser.add_argument("--fill-ratio", type=float, default=0.62)
    args = parser.parse_args(argv)

    with open(args.config, "r", encoding="utf-8") as f:
        jobs = json.load(f)

    ratios_by_fbx = {}
    if os.path.isfile(args.ratios):
        with open(args.ratios, "r", encoding="utf-8") as f:
            for item in json.load(f):
                ratios_by_fbx[item["source_fbx"]] = item

    def find_armature():
        arms = [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]
        for a in arms:
            if a.animation_data and a.animation_data.action:
                return a
        return arms[0] if arms else None

    def find_bone(armature, names):
        if not armature or not armature.pose:
            return None
        for target in names:
            for pb in armature.pose.bones:
                if target in pb.name.lower():
                    return pb
        return None

    def get_action_frame_range(armature):
        f_start, f_end = None, None
        actions = []
        if armature and armature.animation_data and armature.animation_data.action:
            actions.append(armature.animation_data.action)
        for obj in bpy.context.scene.objects:
            if obj.animation_data and obj.animation_data.action:
                if obj.animation_data.action not in actions:
                    actions.append(obj.animation_data.action)
        for act in actions:
            s, e = act.frame_range
            f_start = s if f_start is None else min(f_start, s)
            f_end = e if f_end is None else max(f_end, e)
        if f_start is None or f_end is None or f_end <= f_start:
            return 1, 48
        return int(round(f_start)), int(round(f_end))

    def create_root_empty():
        root = bpy.data.objects.new("MIXAMO_ROOT", None)
        bpy.context.scene.collection.objects.link(root)
        for obj in list(bpy.context.scene.objects):
            if obj == root:
                continue
            if obj.parent is None and obj.type in ("ARMATURE", "MESH", "EMPTY"):
                mw = obj.matrix_world.copy()
                obj.parent = root
                obj.matrix_world = mw
        return root

    def stabilize_root(root, armature, hips_bone, f_start, f_end, mode):
        scene = bpy.context.scene
        hips_xy = {}
        for f in range(f_start, f_end + 1):
            scene.frame_set(f)
            bpy.context.view_layer.update()
            if armature and hips_bone:
                p = armature.matrix_world @ hips_bone.head
                hips_xy[f] = (p.x, p.y)
            else:
                hips_xy[f] = (0.0, 0.0)

        x0, y0 = hips_xy[f_start]
        x1, y1 = hips_xy[f_end]
        span = max(1, f_end - f_start)

        for f in range(f_start, f_end + 1):
            hx, hy = hips_xy[f]
            if mode == "full":
                ox, oy = -hx, -hy
            elif mode == "detrend":
                t = (f - f_start) / span
                ox, oy = -(x0 + (x1 - x0) * t), -(y0 + (y1 - y0) * t)
            else:
                ox, oy = -x0, -y0
            root.location.x = ox
            root.location.y = oy
            root.keyframe_insert(data_path="location", index=0, frame=f)
            root.keyframe_insert(data_path="location", index=1, frame=f)

        if root.animation_data and root.animation_data.action:
            action = root.animation_data.action
            fcurves = []
            if hasattr(action, "fcurves"):
                fcurves.extend(action.fcurves)
            elif hasattr(action, "layers"):
                for layer in action.layers:
                    for strip in layer.strips:
                        for cb in getattr(strip, "channelbags", ()):
                            fcurves.extend(cb.fcurves)
            for fc in fcurves:
                for kp in fc.keyframe_points:
                    kp.interpolation = "LINEAR"

    def compute_animated_bounds(f_start, f_end):
        scene = bpy.context.scene
        depsgraph = bpy.context.evaluated_depsgraph_get()
        meshes = [obj for obj in scene.objects if obj.type == "MESH"]
        if not meshes:
            return -1.0, 1.0, 0.0, 2.0

        min_y, max_y, min_z, max_z = float("inf"), float("-inf"), float("inf"), float("-inf")
        step = max(1, (f_end - f_start) // 36)
        sample_frames = list(range(f_start, f_end + 1, step))
        if f_end not in sample_frames:
            sample_frames.append(f_end)

        for f in sample_frames:
            scene.frame_set(f)
            bpy.context.view_layer.update()
            depsgraph.update()
            for obj in meshes:
                eval_obj = obj.evaluated_get(depsgraph)
                mw = eval_obj.matrix_world
                for corner in eval_obj.bound_box:
                    wc = mw @ Vector(corner)
                    min_y = min(min_y, wc.y)
                    max_y = max(max_y, wc.y)
                    min_z = min(min_z, wc.z)
                    max_z = max(max_z, wc.z)
        return min_y, max_y, min_z, max_z

    out_data = {}
    aspect = args.width / float(args.height)

    for job in jobs:
        rel_fp = job["input"]
        fp = rel_fp if os.path.isabs(rel_fp) else os.path.join(ROOT_DIR, rel_fp)
        fbx_name = os.path.basename(fp)
        ref_stem = os.path.splitext(fbx_name)[0] + "_ref"
        inplace = job.get("inplace", "full")
        yaw_deg = job.get("yaw", 0.0)
        cycles = max(1, int(job.get("cycles", 0) or 1))
        stretch_to = float(job.get("stretch_to", 3.125))
        s_ov = job.get("start_frame")
        e_ov = job.get("end_frame")

        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(
            filepath=fp,
            use_anim=True,
            ignore_leaf_bones=False,
            automatic_bone_orientation=False,
        )

        armature = find_armature()
        hips_bone = find_bone(armature, ["hips", "pelvis"])
        head_bone = find_bone(armature, ["head"])
        l_toe = find_bone(armature, ["lefttoebase", "lefttoe"])
        r_toe = find_bone(armature, ["righttoebase", "righttoe"])
        l_foot = find_bone(armature, ["leftfoot"])
        r_foot = find_bone(armature, ["rightfoot"])

        f_start, f_end = get_action_frame_range(armature)
        if s_ov is not None:
            f_start = max(f_start, int(s_ov))
        if e_ov is not None:
            f_end = min(f_end, int(e_ov))
        if f_end <= f_start:
            f_end = f_start + 1

        root = create_root_empty()
        root.rotation_euler.z = math.radians(yaw_deg)
        bpy.context.view_layer.update()

        stabilize_root(root, armature, hips_bone, f_start, f_end, inplace)
        min_y, max_y, min_z, max_z = compute_animated_bounds(f_start, f_end)

        span_y = max(0.5, max_y - min_y)
        span_z = max(0.5, max_z - min_z)
        center_y = 0.5 * (min_y + max_y)
        center_z = 0.5 * (min_z + max_z)
        ortho_w = max((span_z / args.fill_ratio) * aspect, span_y / 0.72)
        ortho_h = ortho_w / aspect

        # Setup NLA proportional stretch identical to mixamo_to_omni_ref.py
        scene = bpy.context.scene
        src_frames = max(1, f_end - f_start)
        src_fps = scene.render.fps if scene.render.fps > 0 else 30.0
        single_cycle_sec = src_frames / float(src_fps)
        orig_total_sec = single_cycle_sec * cycles
        target_frames = max(2, int(round(stretch_to * 24)))
        strip_scale = (target_frames - 1) / float(src_frames * cycles)

        for obj in scene.objects:
            if obj.animation_data and obj.animation_data.action:
                act = obj.animation_data.action
                slot = getattr(obj.animation_data, "action_slot", None)
                track = obj.animation_data.nla_tracks.new()
                strip = track.strips.new(act.name, 1, act)
                if slot is not None and hasattr(strip, "action_slot"):
                    strip.action_slot = slot
                strip.action_frame_start = f_start
                strip.action_frame_end = f_end
                strip.repeat = cycles
                strip.scale = strip_scale
                strip.frame_start = 1
                strip.extrapolation = "HOLD_FORWARD"
                obj.animation_data.action = None

        meshes = [o for o in scene.objects if o.type == "MESH"]
        depsgraph = bpy.context.evaluated_depsgraph_get()

        u_hips = []
        v_hips = []
        u_feet_mid = []
        v_feet_min = []
        v_mesh_min = []
        char_heights_m = []

        for k in range(args.samples):
            # Map normalized sample k in [0..samples-1] across rendered frames [1..target_frames]
            f_render = 1.0 + (k / float(args.samples - 1)) * (target_frames - 1)
            f_int = int(round(f_render))
            f_sub = f_render - f_int
            scene.frame_set(f_int, subframe=f_sub)
            bpy.context.view_layer.update()
            depsgraph.update()

            p_hips = armature.matrix_world @ hips_bone.head
            uy = 0.5 + (center_y - p_hips.y) / ortho_w
            vz = 0.5 + (p_hips.z - center_z) / ortho_h
            u_hips.append(round(uy, 5))
            v_hips.append(round(vz, 5))

            foot_pts = []
            for fb in (l_toe, r_toe, l_foot, r_foot):
                if fb:
                    foot_pts.append(armature.matrix_world @ fb.head)
            if foot_pts:
                fy_avg = sum(p.y for p in foot_pts) / len(foot_pts)
                fz_min = min(p.z for p in foot_pts)
                u_feet_mid.append(round(0.5 + (center_y - fy_avg) / ortho_w, 5))
                v_feet_min.append(round(0.5 + (fz_min - center_z) / ortho_h, 5))
            else:
                u_feet_mid.append(round(uy, 5))
                v_feet_min.append(round(vz, 5))

            mz_min, mz_max = float("inf"), float("-inf")
            for o in meshes:
                eo = o.evaluated_get(depsgraph)
                mw = eo.matrix_world
                for c in eo.bound_box:
                    wc = mw @ Vector(c)
                    mz_min = min(mz_min, wc.z)
                    mz_max = max(mz_max, wc.z)
            v_mesh_min.append(round(0.5 + (mz_min - center_z) / ortho_h, 5))
            char_heights_m.append(mz_max - mz_min)

        ratio_info = ratios_by_fbx.get(fbx_name, {})
        # Ground floor Z is minimum mesh Z across clip (for death/fall, frame 0..4 gives standing floor)
        if "death" in fbx_name or "land" in fbx_name:
            ground_z_min = min(v_mesh_min[-12:] if "land" in fbx_name else v_mesh_min[:6])
        else:
            # 10th percentile lowest mesh v to tolerate slight animation bounce while picking stance floor
            sorted_v = sorted(v_mesh_min)
            ground_z_min = sorted_v[max(0, int(0.08 * len(sorted_v)))]

        out_data[ref_stem] = {
            "source_fbx": fbx_name,
            "inplace_mode": inplace,
            "yaw_deg": yaw_deg,
            "cycles": ratio_info.get("cycles", cycles),
            "source_frames": f"{f_start}..{f_end}",
            "orig_single_sec": ratio_info.get("orig_single_sec", round(single_cycle_sec, 3)),
            "orig_total_sec": ratio_info.get("orig_total_sec", round(orig_total_sec, 3)),
            "target_sec": ratio_info.get("target_sec", round((target_frames - 1) / 24.0, 3)),
            "target_frames": target_frames,
            "stretch_ratio": ratio_info.get("stretch_ratio", round(stretch_to / orig_total_sec, 3)),
            "ortho_w": round(ortho_w, 5),
            "ortho_h": round(ortho_h, 5),
            "center_y": round(center_y, 5),
            "center_z": round(center_z, 5),
            "f0_char_height_m": round(char_heights_m[0], 4),
            "max_char_height_m": round(max(char_heights_m), 4),
            "v_ground_floor": round(ground_z_min, 5),
            "u_hips": u_hips,
            "v_hips": v_hips,
            "u_feet_mid": u_feet_mid,
            "v_feet_min": v_feet_min,
            "v_mesh_min": v_mesh_min,
        }
        print(
            f"[EXTRACTED] {ref_stem:34s} | ortho_h={ortho_h:.3f}m | h0={char_heights_m[0]:.3f}m | v_gnd={ground_z_min:.4f} | u_hips=[{min(u_hips):.3f}..{max(u_hips):.3f}]"
        )

    os.makedirs(os.path.dirname(args.output), exist_ok=True)
    with open(args.output, "w", encoding="utf-8") as f:
        json.dump(out_data, f, indent=2, ensure_ascii=False)
    print(f"[DONE] Saved {len(out_data)} FBX trajectories -> {args.output}")


if __name__ == "__main__":
    if "bpy" in sys.modules:
        blender_main()
    else:
        run_via_blender()
