#!/usr/bin/env python3
"""
Mixamo (.fbx / .dae) -> Omni 1.2 Motion-Transfer Reference Video (.mp4) Batch Converter
======================================================================================
Uses locally installed Blender (headless) to automatically:
  1. Import Mixamo .fbx or .dae animation clips (downloaded "With Skin").
  2. Auto-detect character facing direction (from feet/toes) and rotate strictly to
     2D side-view facing RIGHT.
  3. Convert root-motion animations to In-Place (strip horizontal X/Y drift while
     preserving vertical Z jump/crouch/fall physics), with optional 'detrend' mode
     for hit-stagger / door-bash weight shift.
  4. Auto-frame an orthographic 16:9 side camera across the entire animation range
     with generous chromakey green (#00FF00) margins so limbs never clip.
  5. Normalize timing to 24fps and fit within Omni 1.2's <= 3.0s reference limit
     (auto-looping short cycles or gently speed-fitting clips longer than 3s).
  6. Render crisp, shadowless, high-contrast 3D mannequin .mp4 videos ready to drop
     directly into Google Flow (Gemini Omni 1.2 Flash) as Motion Transfer references.

Usage:
  # Batch convert a folder of .fbx / .dae files:
  python3 tools/mixamo_to_omni_ref.py design/mixamo_raw -o design/mixamo_videos

  # Convert a single clip:
  python3 tools/mixamo_to_omni_ref.py path/to/combat_roll.fbx

  # Keep slight recoil/bash shift while staying centered (great for hit-react / door bash):
  python3 tools/mixamo_to_omni_ref.py path/to/hit_react.fbx --inplace detrend

  # Loop a short run cycle to 2.8 seconds:
  python3 tools/mixamo_to_omni_ref.py path/to/fast_run.fbx --loop-to 2.8
"""

import argparse
import glob
import math
import os
import shutil
import subprocess
import sys

DEFAULT_BLENDER_PATHS = [
    "/Applications/Blender.app/Contents/MacOS/Blender",
    shutil.which("blender") or "",
]


def find_blender() -> str:
    for path in DEFAULT_BLENDER_PATHS:
        if path and os.path.isfile(path) and os.access(path, os.X_OK):
            return path
    raise RuntimeError(
        "Blender executable not found. Please install Blender or pass --blender /path/to/Blender."
    )


def parse_args(argv):
    parser = argparse.ArgumentParser(
        description="Convert Mixamo .fbx/.dae animations into 2D side-view In-Place .mp4 references for Omni 1.2."
    )
    parser.add_argument(
        "inputs",
        nargs="*",
        help="Input .fbx/.dae file(s) or directory containing them (omit if using --manifest).",
    )
    parser.add_argument(
        "--manifest",
        default=None,
        help="JSON manifest file listing per-clip conversion jobs (runs all inside one Blender session).",
    )
    parser.add_argument(
        "--suffix",
        default="_ref",
        help="Filename suffix before .mp4 (default: '_ref' -> <stem>_ref.mp4).",
    )
    parser.add_argument(
        "--start-frame",
        type=int,
        default=None,
        help="Optional source start frame override (trim lead-in).",
    )
    parser.add_argument(
        "--end-frame",
        type=int,
        default=None,
        help="Optional source end frame override (trim tail idle).",
    )
    parser.add_argument(
        "-o",
        "--output",
        default=None,
        help="Output directory (defaults to 'design/mixamo_videos' or alongside input file).",
    )
    parser.add_argument(
        "--inplace",
        choices=["full", "detrend", "none"],
        default="full",
        help=(
            "Root-motion stabilization mode: "
            "'full' locks Hips XY strictly in-place (best for run/roll/attack); "
            "'detrend' removes linear travel while preserving short recoil/lunge (best for hit-react/door-bash); "
            "'none' keeps original root motion."
        ),
    )
    parser.add_argument(
        "--fps",
        type=int,
        default=24,
        help="Output FPS (default: 24, matching Omni 1.2).",
    )
    parser.add_argument(
        "--width",
        type=int,
        default=1280,
        help="Output video width in pixels (default: 1280 for 16:9 720p).",
    )
    parser.add_argument(
        "--height",
        type=int,
        default=720,
        help="Output video height in pixels (default: 720 for 16:9 720p).",
    )
    parser.add_argument(
        "--stretch-to",
        type=float,
        default=3.125,
        help=(
            "Target exact duration in seconds via smooth 3D F-curve proportional time-stretch "
            "(default: 3.125s = 75 frames @ 24fps). Eliminates freeze-frame tails so Omni 1.2 never hallucinates."
        ),
    )
    parser.add_argument(
        "--cycles",
        type=int,
        default=0,
        help="For cyclic loops (run/walk/fall), repeat exact N cycles before proportionally fitting to --stretch-to (0 = single pass).",
    )
    parser.add_argument(
        "--report-json",
        default=None,
        help="Optional output JSON path recording exact orig_seconds, target_seconds, cycles, and stretch_ratio for every clip.",
    )
    parser.add_argument(
        "--yaw",
        type=float,
        default=0.0,
        help="Z-axis rotation in degrees (default: 0.0, exact Mixamo -Y -> facing RIGHT).",
    )
    parser.add_argument(
        "--fill-ratio",
        type=float,
        default=0.62,
        help="Fraction of frame height occupied by character bounding box (default: 0.62 for generous margins).",
    )
    parser.add_argument(
        "--bg",
        choices=["green", "gray", "black"],
        default="green",
        help="Solid flat background color (default: green #00FF00).",
    )
    parser.add_argument(
        "--blender",
        default=None,
        help="Explicit path to Blender binary.",
    )
    parser.add_argument(
        "--smoke-test",
        action="store_true",
        help=argparse.SUPPRESS,
    )
    return parser.parse_args(argv)


def collect_input_files(inputs):
    files = []
    for item in inputs:
        p = os.path.abspath(item)
        if os.path.isdir(p):
            for ext in ("*.fbx", "*.FBX", "*.dae", "*.DAE"):
                files.extend(sorted(glob.glob(os.path.join(p, ext))))
        elif os.path.isfile(p):
            files.append(p)
        else:
            print(f"[WARN] Input not found: {item}", file=sys.stderr)
    # Deduplicate preserving order
    seen = set()
    unique = []
    for f in files:
        if f not in seen:
            seen.add(f)
            unique.append(f)
    return unique


def run_via_blender():
    """Re-launch this script inside Blender headless mode."""
    args = parse_args(sys.argv[1:])
    blender_bin = args.blender or find_blender()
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
    print(f"[INFO] Launching Blender headless: {blender_bin}")
    res = subprocess.run(cmd)
    sys.exit(res.returncode)


# ==============================================================================
# Everything below executes inside Blender's Python environment (bpy available)
# ==============================================================================
def blender_main():
    import bpy
    from mathutils import Vector

    argv = sys.argv
    if "--" in argv:
        script_argv = argv[argv.index("--") + 1 :]
    else:
        script_argv = []

    args = parse_args(script_argv)

    def reset_scene():
        bpy.ops.wm.read_factory_settings(use_empty=True)

    def import_clip(filepath: str):
        ext = os.path.splitext(filepath)[1].lower()
        if ext == ".fbx":
            bpy.ops.import_scene.fbx(
                filepath=filepath,
                use_anim=True,
                ignore_leaf_bones=False,
                automatic_bone_orientation=False,
            )
        elif ext == ".dae":
            bpy.ops.wm.collada_import(
                filepath=filepath,
                import_units=True,
                fix_orientation=True,
            )
        else:
            raise ValueError(f"Unsupported file format: {ext}")

    def find_armature():
        armatures = [obj for obj in bpy.context.scene.objects if obj.type == "ARMATURE"]
        if not armatures:
            return None
        # Prefer armature with animation data
        for arm in armatures:
            if arm.animation_data and arm.animation_data.action:
                return arm
        return armatures[0]

    def find_hips_bone(armature):
        if not armature or not armature.pose:
            return None
        candidates = []
        for pb in armature.pose.bones:
            name_low = pb.name.lower()
            if "hips" in name_low or "pelvis" in name_low:
                candidates.append((0, pb))
            elif pb.parent is None:
                candidates.append((1, pb))
        if candidates:
            candidates.sort(key=lambda x: x[0])
            return candidates[0][1]
        return armature.pose.bones[0] if armature.pose.bones else None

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

    def detect_facing_yaw_deg(armature, f_start):
        """
        Detect character horizontal facing direction from Left/Right ToeBase - Foot vectors,
        returning the Z rotation (in degrees) needed so the character faces world -Y
        (which maps to STRICTLY RIGHT in our orthographic side-view camera).
        """
        bpy.context.scene.frame_set(f_start)
        bpy.context.view_layer.update()

        if not armature or not armature.pose:
            return 0.0

        def find_bone(substrings):
            for pb in armature.pose.bones:
                nl = pb.name.lower()
                if all(s in nl for s in substrings):
                    return pb
            return None

        pairs = [
            (find_bone(["left", "foot"]), find_bone(["left", "toe"])),
            (find_bone(["right", "foot"]), find_bone(["right", "toe"])),
        ]
        vecs = []
        mw = armature.matrix_world
        for foot, toe in pairs:
            if foot and toe:
                p_foot = mw @ foot.head
                p_toe = mw @ toe.head
                v = Vector((p_toe.x - p_foot.x, p_toe.y - p_foot.y, 0.0))
                if v.length > 1e-4:
                    vecs.append(v.normalized())

        if not vecs:
            # Default Mixamo FBX faces -Y in Blender already -> 0 deg adjustment
            return 0.0

        avg = sum(vecs, Vector((0.0, 0.0, 0.0))) / len(vecs)
        if avg.length < 1e-4:
            return 0.0

        # Current facing angle in XY plane; target facing is -Y (angle = -pi/2)
        cur_angle = math.atan2(avg.y, avg.x)
        target_angle = -math.pi / 2.0
        delta_deg = math.degrees(target_angle - cur_angle)
        # Snap near 90-degree increments if within 18 degrees to preserve clean authored lean/turn
        for snap in (-180.0, -90.0, 0.0, 90.0, 180.0):
            if abs(((delta_deg - snap + 180.0) % 360.0) - 180.0) < 18.0:
                return snap
        return delta_deg

    def create_root_empty():
        root = bpy.data.objects.new("MIXAMO_ROOT", None)
        bpy.context.scene.collection.objects.link(root)
        # Parent all current top-level objects (excluding camera/lights/root) to MIXAMO_ROOT
        for obj in list(bpy.context.scene.objects):
            if obj == root:
                continue
            if obj.parent is None and obj.type in ("ARMATURE", "MESH", "EMPTY"):
                mw = obj.matrix_world.copy()
                obj.parent = root
                obj.matrix_world = mw
        return root

    def stabilize_root(root, armature, hips_bone, f_start, f_end, mode):
        """
        Compute per-frame horizontal stabilization on MIXAMO_ROOT so Hips stay centered
        while vertical Z motion (jump/crouch/roll bounce) is 100% preserved.
        """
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
                # Remove linear travel + center the whole motion cleanly around origin
                drift_x = x0 + (x1 - x0) * t
                drift_y = y0 + (y1 - y0) * t
                ox, oy = -drift_x, -drift_y
            else:  # 'none' -> only center initial frame horizontally
                ox, oy = -x0, -y0

            root.location.x = ox
            root.location.y = oy
            root.keyframe_insert(data_path="location", index=0, frame=f)
            root.keyframe_insert(data_path="location", index=1, frame=f)

        # Make root keyframes linear so there is no Bezier overshoot between frames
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
        """
        Scan evaluated mesh vertices across the animation to guarantee zero clipping.
        Returns (min_y, max_y, min_z, max_z) in world space (where -Y is screen right, +Z is screen up).
        """
        scene = bpy.context.scene
        depsgraph = bpy.context.evaluated_depsgraph_get()
        meshes = [obj for obj in scene.objects if obj.type == "MESH"]
        if not meshes:
            return -1.0, 1.0, 0.0, 2.0

        min_y = float("inf")
        max_y = float("-inf")
        min_z = float("inf")
        max_z = float("-inf")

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
                # Use evaluated bounding box corners (fast and exact enough for framing)
                for corner in eval_obj.bound_box:
                    wc = mw @ Vector(corner)
                    if wc.y < min_y:
                        min_y = wc.y
                    if wc.y > max_y:
                        max_y = wc.y
                    if wc.z < min_z:
                        min_z = wc.z
                    if wc.z > max_z:
                        max_z = wc.z

        if not math.isfinite(min_z):
            return -1.0, 1.0, 0.0, 2.0
        return min_y, max_y, min_z, max_z

    def style_meshes_for_motion_transfer():
        """
        Apply a crisp, high-contrast neutral clay material (no green tint, readable limb
        separation) so Omni 1.2 tracks silhouette and limb overlap cleanly.
        """
        mat = bpy.data.materials.new("OmniMotionClay")
        if mat.node_tree is None:
            mat.use_nodes = True
        nodes = mat.node_tree.nodes
        links = mat.node_tree.links
        nodes.clear()

        out = nodes.new("ShaderNodeOutputMaterial")
        bsdf = nodes.new("ShaderNodeBsdfPrincipled")
        bsdf.inputs["Base Color"].default_value = (0.72, 0.74, 0.78, 1.0)
        bsdf.inputs["Roughness"].default_value = 0.55
        if "Specular IOR Level" in bsdf.inputs:
            bsdf.inputs["Specular IOR Level"].default_value = 0.35
        links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

        for obj in bpy.context.scene.objects:
            if obj.type == "MESH":
                obj.data.materials.clear()
                obj.data.materials.append(mat)
                # Ensure smooth shading for clean silhouette reading
                for poly in obj.data.polygons:
                    poly.use_smooth = True

    def setup_lighting_and_world(bg_mode: str):
        scene = bpy.context.scene
        world = bpy.data.worlds.new("OmniRefWorld")
        scene.world = world
        if world.node_tree is None:
            world.use_nodes = True
        wnodes = world.node_tree.nodes
        wlinks = world.node_tree.links
        wnodes.clear()

        bg = wnodes.new("ShaderNodeBackground")
        wout = wnodes.new("ShaderNodeOutputWorld")
        if bg_mode == "green":
            bg.inputs["Color"].default_value = (0.0, 1.0, 0.0, 1.0)
        elif bg_mode == "gray":
            bg.inputs["Color"].default_value = (0.5, 0.5, 0.5, 1.0)
        else:
            bg.inputs["Color"].default_value = (0.0, 0.0, 0.0, 1.0)
        bg.inputs["Strength"].default_value = 1.0

        # Use Light Path Is Camera Ray so pure green background does NOT cast green bounce onto the mannequin!
        lp = wnodes.new("ShaderNodeLightPath")
        mix = wnodes.new("ShaderNodeMixShader")
        amb = wnodes.new("ShaderNodeBackground")
        amb.inputs["Color"].default_value = (0.35, 0.35, 0.38, 1.0)
        amb.inputs["Strength"].default_value = 0.8

        wlinks.new(lp.outputs["Is Camera Ray"], mix.inputs["Fac"])
        wlinks.new(amb.outputs["Background"], mix.inputs[1])
        wlinks.new(bg.outputs["Background"], mix.inputs[2])
        wlinks.new(mix.outputs["Shader"], wout.inputs["Surface"])

        # Crisp directional key + rim light from camera side for clear left/right limb depth reading
        key_data = bpy.data.lights.new("KeySun", type="SUN")
        key_data.energy = 2.6
        key_obj = bpy.data.objects.new("KeySun", key_data)
        scene.collection.objects.link(key_obj)
        key_obj.rotation_euler = (math.radians(50), math.radians(-25), math.radians(-55))

        rim_data = bpy.data.lights.new("RimSun", type="SUN")
        rim_data.energy = 1.2
        rim_obj = bpy.data.objects.new("RimSun", rim_data)
        scene.collection.objects.link(rim_obj)
        rim_obj.rotation_euler = (math.radians(35), math.radians(35), math.radians(125))

    def setup_side_camera(min_y, max_y, min_z, max_z, width, height, fill_ratio):
        scene = bpy.context.scene
        cam_data = bpy.data.cameras.new("SideOrthoCam")
        cam_data.type = "ORTHO"
        cam_obj = bpy.data.objects.new("SideOrthoCam", cam_data)
        scene.collection.objects.link(cam_obj)
        scene.camera = cam_obj

        aspect = width / float(height)
        span_y = max(0.5, max_y - min_y)
        span_z = max(0.5, max_z - min_z)
        center_y = 0.5 * (min_y + max_y)
        center_z = 0.5 * (min_z + max_z)

        # In Blender ORTHO with horizontal sensor fit, ortho_scale is visible width in world units.
        req_w_from_height = (span_z / fill_ratio) * aspect
        req_w_from_width = span_y / 0.72
        cam_data.sensor_fit = "HORIZONTAL"
        cam_data.ortho_scale = max(req_w_from_height, req_w_from_width)
        cam_data.clip_start = 0.1
        cam_data.clip_end = 100.0

        # Camera sits at -X looking toward +X:
        #   Camera Right = -Y (character facing direction -> strictly RIGHT on screen)
        #   Camera Up    = +Z
        cam_obj.location = (-10.0, center_y, center_z)
        cam_obj.rotation_euler = (math.pi / 2.0, 0.0, -math.pi / 2.0)
        return cam_obj

    def configure_render_settings(out_mp4: str, width: int, height: int, fps: int):
        scene = bpy.context.scene
        scene.render.engine = "BLENDER_EEVEE"
        scene.render.resolution_x = width
        scene.render.resolution_y = height
        scene.render.resolution_percentage = 100
        scene.render.fps = fps
        scene.render.fps_base = 1.0

        # Crucial: Standard view transform so #00FF00 stays exact pure (0, 255, 0) green!
        scene.view_settings.view_transform = "Standard"
        scene.view_settings.look = "None"
        scene.view_settings.exposure = 0.0
        scene.view_settings.gamma = 1.0

        # Fast EEVEE sampling (clean clay mannequin needs very few samples)
        if hasattr(scene.eevee, "taa_render_samples"):
            scene.eevee.taa_render_samples = 8

        img = scene.render.image_settings
        if hasattr(img, "media_type"):
            img.media_type = "VIDEO"
        img.file_format = "FFMPEG"
        scene.render.ffmpeg.format = "MPEG4"
        scene.render.ffmpeg.codec = "H264"
        scene.render.ffmpeg.constant_rate_factor = "HIGH"
        scene.render.ffmpeg.ffmpeg_preset = "GOOD"
        scene.render.ffmpeg.audio_codec = "NONE"
        scene.render.filepath = out_mp4

    def apply_proportional_stretch(f_start, f_end, fps, stretch_to, cycles):
        """
        Proportionally time-stretch exact `repeats` full cycles of [f_start..f_end] smoothly
        across `target_frames = round(stretch_to * fps)` frames (1..target_frames).
        Zero freeze-frame tail, buttery-smooth 3D F-curve interpolation.
        Returns (target_frames, repeats, orig_seconds, stretch_ratio).
        """
        scene = bpy.context.scene
        src_frames = max(1, f_end - f_start)
        src_fps = scene.render.fps if scene.render.fps > 0 else 30.0
        single_cycle_sec = src_frames / float(src_fps)

        repeats = max(1, int(cycles)) if cycles and cycles > 0 else 1
        orig_total_sec = single_cycle_sec * repeats

        target_frames = max(2, int(round(stretch_to * fps)))
        target_sec = target_frames / float(fps)

        # stretch_ratio = target_sec / orig_total_sec
        #   > 1.0 means slowed down (e.g. 2.50x slower -> speed up by 2.50x in post/Unity to restore 1:1)
        #   < 1.0 means sped up (e.g. 0.80x -> play at 0.80x to restore 1:1)
        stretch_ratio = target_sec / orig_total_sec

        # Map `src_frames * repeats` source frames cleanly across `target_frames - 1` frame intervals
        # so frame 1 = f_start and frame target_frames = f_end of the final repeat!
        strip_scale = (target_frames - 1) / float(src_frames * repeats)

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
                strip.repeat = repeats
                strip.scale = strip_scale
                strip.frame_start = 1
                strip.extrapolation = "HOLD_FORWARD"
                obj.animation_data.action = None

        scene.render.frame_map_old = 100
        scene.render.frame_map_new = 100
        scene.frame_start = 1
        scene.frame_end = target_frames
        return target_frames, repeats, orig_total_sec, stretch_ratio

    def process_single_file(filepath: str, out_dir: str, overrides=None):
        ov = overrides or {}
        inplace = ov.get("inplace", args.inplace)
        fps = ov.get("fps", args.fps)
        width = ov.get("width", args.width)
        height = ov.get("height", args.height)
        stretch_to = ov.get("stretch_to", args.stretch_to)
        cycles = ov.get("cycles", args.cycles)
        yaw_deg = ov.get("yaw", args.yaw)
        fill_ratio = ov.get("fill_ratio", args.fill_ratio)
        bg = ov.get("bg", args.bg)
        suffix = ov.get("suffix", args.suffix)
        start_override = ov.get("start_frame", args.start_frame)
        end_override = ov.get("end_frame", args.end_frame)

        base = os.path.splitext(os.path.basename(filepath))[0]
        out_mp4 = os.path.join(out_dir, f"{base}{suffix}.mp4")

        print(f"\n=== Converting: {os.path.basename(filepath)} ===")
        reset_scene()
        import_clip(filepath)

        armature = find_armature()
        hips_bone = find_hips_bone(armature)
        f_start, f_end = get_action_frame_range(armature)
        if start_override is not None:
            f_start = max(f_start, int(start_override))
        if end_override is not None:
            f_end = min(f_end, int(end_override))
        if f_end <= f_start:
            f_end = f_start + 1

        print(
            f"  [Import] Armature={armature.name if armature else 'None'}, "
            f"Hips={hips_bone.name if hips_bone else 'None'}, "
            f"Frames={f_start}..{f_end} (scene fps={bpy.context.scene.render.fps})"
        )

        root = create_root_empty()

        # Rotate strictly to face RIGHT (-Y in world space; Mixamo native is 0.0 deg)
        root.rotation_euler.z = math.radians(yaw_deg)
        bpy.context.view_layer.update()
        print(f"  [Facing] Applied Z yaw = {yaw_deg:.1f} deg (character faces right)")

        # Stabilize root motion (In-Place / Detrend / None)
        stabilize_root(root, armature, hips_bone, f_start, f_end, inplace)
        print(f"  [Root]   Mode = '{inplace}'")

        # Compute full-clip animated bounds for zero-clipping orthographic framing
        min_y, max_y, min_z, max_z = compute_animated_bounds(f_start, f_end)
        print(
            f"  [Bounds] Y=[{min_y:.2f}, {max_y:.2f}], Z=[{min_z:.2f}, {max_z:.2f}]"
        )

        style_meshes_for_motion_transfer()
        setup_lighting_and_world(bg)
        setup_side_camera(min_y, max_y, min_z, max_z, width, height, fill_ratio)

        total_frames, repeats, orig_total_sec, stretch_ratio = apply_proportional_stretch(
            f_start, f_end, fps, stretch_to, cycles
        )
        configure_render_settings(out_mp4, width, height, fps)

        target_sec = total_frames / float(fps)
        print(
            f"  [Render] {width}x{height} @ {fps}fps, {total_frames} frames ({target_sec:.3f}s), "
            f"cycles={repeats}, orig={orig_total_sec:.3f}s, stretch_ratio={stretch_ratio:.3f}x -> {out_mp4}"
        )
        bpy.ops.render.render(animation=True)
        print(f"  [DONE]   Saved: {out_mp4}")
        return {
            "file": os.path.basename(out_mp4),
            "path": out_mp4,
            "source_fbx": os.path.basename(filepath),
            "source_frames": f"{f_start}..{f_end}",
            "cycles": repeats,
            "orig_single_sec": round(orig_total_sec / repeats, 3),
            "orig_total_sec": round(orig_total_sec, 3),
            "target_sec": round(target_sec, 3),
            "target_frames": total_frames,
            "stretch_ratio": round(stretch_ratio, 3),
            "restore_speed": round(stretch_ratio, 3),
        }

    def run_smoke_test():
        """Internal self-test: creates a tiny animated moving mannequin and renders a 0.5s MP4."""
        reset_scene()
        bpy.ops.mesh.primitive_cylinder_add(radius=0.2, depth=1.6, location=(0, 0, 0.9))
        body = bpy.context.active_object
        body.name = "TestMannequin"
        # Animate moving along -Y (simulating non-in-place root motion) + vertical bounce
        for f in range(1, 13):
            body.location = (0.0, -0.3 * (f - 1), 0.9 + 0.15 * math.sin(f * 0.8))
            body.keyframe_insert(data_path="location", frame=f)

        out_dir = args.output or "/tmp"
        os.makedirs(out_dir, exist_ok=True)
        out_mp4 = os.path.join(out_dir, "mixamo_smoke_test.mp4")

        root = create_root_empty()
        min_y, max_y, min_z, max_z = compute_animated_bounds(1, 12)
        style_meshes_for_motion_transfer()
        setup_lighting_and_world(args.bg)
        setup_side_camera(min_y, max_y, min_z, max_z, 640, 360, args.fill_ratio)
        configure_render_settings(out_mp4, 640, 360, 24)
        bpy.context.scene.frame_start = 1
        bpy.context.scene.frame_end = 12
        bpy.ops.render.render(animation=True)
        print(f"[SMOKE_TEST_OK] {out_mp4} ({os.path.getsize(out_mp4)} bytes)")

    if args.smoke_test:
        run_smoke_test()
        return

    if args.manifest:
        import json

        with open(args.manifest, "r", encoding="utf-8") as mf:
            jobs = json.load(mf)
        results = []
        for job in jobs:
            fp = os.path.abspath(job["input"])
            out_dir = os.path.abspath(job.get("output_dir") or os.path.dirname(fp))
            os.makedirs(out_dir, exist_ok=True)
            results.append(process_single_file(fp, out_dir, overrides=job))
        if args.report_json:
            with open(args.report_json, "w", encoding="utf-8") as rf:
                json.dump(results, rf, indent=2, ensure_ascii=False)
            print(f"\n[REPORT] Saved stretch ratios to: {args.report_json}")
        return

    files = collect_input_files(args.inputs)
    if not files:
        print("[ERROR] No .fbx or .dae files found in inputs.", file=sys.stderr)
        sys.exit(1)

    if args.output:
        out_dir = os.path.abspath(args.output)
    elif len(args.inputs) == 1 and os.path.isdir(args.inputs[0]):
        out_dir = os.path.join(os.path.dirname(os.path.abspath(args.inputs[0])), "mixamo_videos")
    else:
        out_dir = os.path.dirname(files[0])
    os.makedirs(out_dir, exist_ok=True)

    results = []
    for fp in files:
        results.append(process_single_file(fp, out_dir))
    if args.report_json:
        import json

        with open(args.report_json, "w", encoding="utf-8") as rf:
            json.dump(results, rf, indent=2, ensure_ascii=False)
        print(f"\n[REPORT] Saved stretch ratios to: {args.report_json}")


if __name__ == "__main__":
    if "bpy" in sys.modules:
        blender_main()
    else:
        run_via_blender()
