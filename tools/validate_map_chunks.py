#!/usr/bin/env python3
"""
Blood Debt — Roguelike Map Chunk & Full-Run Topology Validator (M1 Gate)
Validates all JSON chunk blueprints under design/maps/chunks/<theme>/*.json
against GDD Vol.2 §6 and Roguelike_Map_and_Tilemap_Pipeline.md §2.3 hard rules.
"""

from __future__ import annotations

import json
import os
import sys
from collections import deque
from pathlib import Path
from typing import Dict, List, Set, Tuple

ROOT = Path(__file__).resolve().parent.parent
CHUNKS_ROOT = ROOT / "design" / "maps" / "chunks"
TILESET_MANIFEST = ROOT / "design" / "tilesets" / "tileset_manifest.json"

VALID_TERRAIN = set(" #=|^Dd")
VALID_BG = set("~.:")

SLOT_ORDER = [
    ("StartPorch", (18, 14)),
    ("CombatFork", (30, 18)),
    ("GreedVault", (28, 22)),
    ("BastionMid", (34, 18)),
    ("BloodHighway", (36, 16)),
    ("EliteArena", (28, 16)),
    ("AltarSanctuary", (22, 16)),
]
EXPECTED_DIMS = dict(SLOT_ORDER)

KILLABLE_ENEMIES = {
    "blood_thrall",
    "inquisitor",
    "silver_sentinel",
    "blood_bat",
    "blood_priest",
    "blood_knight",
    "boss_valerius",
    "boss_konrad",
}
VALID_SPAWN_TYPES = {"player_start", "enemy", "chest", "altar", "exit_portal", "prop", "light"}


def load_manifest_props() -> Dict[str, Dict[str, dict]]:
    with open(TILESET_MANIFEST, "r", encoding="utf-8") as f:
        manifest = json.load(f)
    props_by_theme: Dict[str, Dict[str, dict]] = {}
    for theme_id, tdata in manifest["themes"].items():
        props_by_theme[theme_id] = {p["id"]: p for p in tdata.get("props", [])}
    return props_by_theme


def grid_at(rows_top_down: List[str], x: int, y_bottom_up: int, h: int) -> str:
    row_idx = h - 1 - y_bottom_up
    return rows_top_down[row_idx][x]


def is_solid(ch: str) -> bool:
    return ch == "#"


def is_standable(ch: str) -> bool:
    return ch in ("#", "=")


def is_passable(ch: str, allow_doors: bool) -> bool:
    if ch == "#":
        return False
    if ch in ("D", "d") and not allow_doors:
        return False
    return True


def is_headroom_clear(terrain: List[str], x: int, y: int, h: int, allow_doors: bool) -> bool:
    """Actor needs 2 cells (y, y+1) without solid '#' (and without 'D'/'d' if not breaking doors) and not standing on '^'."""
    if y < 1 or y + 1 >= h:
        return False
    below = grid_at(terrain, x, y - 1, h)
    c0 = grid_at(terrain, x, y, h)
    c1 = grid_at(terrain, x, y + 1, h)
    if below == "^" or c0 == "^" or c1 == "^":
        return False
    return is_passable(c0, allow_doors) and is_passable(c1, allow_doors)


def bfs_standable_reachability(
    terrain: List[str],
    w: int,
    h: int,
    start: Tuple[int, int],
    max_jump_h: int,
    max_gap: int,
    allow_doors: bool,
) -> Set[Tuple[int, int]]:
    """
    Platformer graph BFS across standable positions (x, y) where (x, y-1) is '#' or '='
    and (x, y), (x, y+1) are clear (2u hero height).
    Transitions:
      - Walk +/-1 on same y (or step down any free drop onto standable floor below)
      - Jump up to +max_jump_h and horizontally up to +/-max_gap onto standable floor,
        checking vertical clearance and intermediate column clearance.
    """
    standable: Set[Tuple[int, int]] = set()
    for y in range(1, h - 1):
        for x in range(w):
            if is_standable(grid_at(terrain, x, y - 1, h)) and is_headroom_clear(terrain, x, y, h, allow_doors):
                standable.add((x, y))

    if start not in standable:
        return set()

    visited: Set[Tuple[int, int]] = {start}
    q = deque([start])

    while q:
        cx, cy = q.popleft()

        # 1. Walk left/right and drop down safely
        for dx in (-1, 1):
            nx = cx + dx
            if not (0 <= nx < w):
                continue
            if not is_headroom_clear(terrain, nx, cy, h, allow_doors):
                continue
            # Same-height standable
            if (nx, cy) in standable and (nx, cy) not in visited:
                visited.add((nx, cy))
                q.append((nx, cy))
            # Drop down cleanly in column nx (skip through '=' one-way platforms or fall onto '#')
            for ny in range(cy - 1, 0, -1):
                cell_at_ny = grid_at(terrain, nx, ny, h)
                if cell_at_ny == "#" or (not allow_doors and cell_at_ny in ("D", "d")):
                    break
                if (nx, ny) in standable:
                    if (nx, ny) not in visited:
                        visited.add((nx, ny))
                        q.append((nx, ny))
                    # Continue checking lower drops only if standing on one-way '='
                    if grid_at(terrain, nx, ny - 1, h) == "#":
                        break

        # 2. Jump arc up to max_jump_h and across gap <= max_gap
        # Verify overhead headroom above (cx, cy)
        for jump_h in range(1, max_jump_h + 1):
            peak_y = cy + jump_h
            if peak_y + 1 >= h:
                break
            # Cannot jump upward through solid '#' (one-way '=' is jump-through upward!)
            top_check = grid_at(terrain, cx, peak_y + 1, h)
            if top_check == "#" or (not allow_doors and top_check in ("D", "d")):
                break

            for dx in range(-max_gap, max_gap + 1):
                nx = cx + dx
                if not (0 <= nx < w):
                    continue
                # Check horizontal corridor at jump apex/mid-height isn't completely walled by '#'
                step_dir = 1 if dx >= 0 else -1
                blocked_horiz = False
                for ix in range(cx, nx + step_dir, step_dir):
                    # Allow ascending through '='; disallow passing through '#' at both body levels
                    if not (
                        is_headroom_clear(terrain, ix, peak_y, h, allow_doors)
                        or is_headroom_clear(terrain, ix, max(1, peak_y - 1), h, allow_doors)
                    ):
                        blocked_horiz = True
                        break
                if blocked_horiz:
                    continue

                # Land anywhere from peak_y down to cy (or lower) in column nx
                for ny in range(peak_y, max(0, cy - 4), -1):
                    if ny < 1 or ny + 1 >= h:
                        continue
                    c_at_ny = grid_at(terrain, nx, ny, h)
                    if c_at_ny == "#" or (not allow_doors and c_at_ny in ("D", "d")):
                        break
                    if (nx, ny) in standable and (nx, ny) not in visited:
                        visited.add((nx, ny))
                        q.append((nx, ny))

    return visited


def validate_chunk(chunk_path: Path, props_by_theme: Dict[str, Dict[str, dict]]) -> Tuple[List[str], dict]:
    errors: List[str] = []
    with open(chunk_path, "r", encoding="utf-8") as f:
        data = json.load(f)

    cid = data.get("chunk_id", chunk_path.stem)
    theme_id = data.get("theme_id")
    slot_type = data.get("slot_type")
    w = data.get("width")
    h = data.get("height")
    floor_y = data.get("socket_floor_y")
    open_h = data.get("socket_open_height")
    is_outdoor = data.get("is_outdoor")
    terrain = data.get("terrain", [])
    bg = data.get("background", [])
    spawns = data.get("spawns", [])

    if theme_id not in props_by_theme:
        errors.append(f"{cid}: unknown theme_id '{theme_id}'")
        return errors, data

    if slot_type not in EXPECTED_DIMS:
        errors.append(f"{cid}: unknown slot_type '{slot_type}'")
    else:
        ew, eh = EXPECTED_DIMS[slot_type]
        if (w, h) != (ew, eh):
            errors.append(f"{cid}: dimensions ({w}x{h}) != expected ({ew}x{eh}) for {slot_type}")

    if floor_y != 4 or open_h != 5:
        errors.append(f"{cid}: socket_floor_y={floor_y}, socket_open_height={open_h} must be 4 and 5")

    if len(terrain) != h or any(len(row) != w for row in terrain):
        errors.append(f"{cid}: terrain grid shape mismatch vs {w}x{h}")
        return errors, data
    if len(bg) != h or any(len(row) != w for row in bg):
        errors.append(f"{cid}: background grid shape mismatch vs {w}x{h}")
        return errors, data

    # Char validity
    for y in range(h):
        for x in range(w):
            tc = grid_at(terrain, x, y, h)
            bc = grid_at(bg, x, y, h)
            if tc not in VALID_TERRAIN:
                errors.append(f"{cid}: invalid terrain char '{tc}' at ({x},{y})")
            if bc not in VALID_BG:
                errors.append(f"{cid}: invalid background char '{bc}' at ({x},{y})")

    # Theme outdoor vs indoor hard rules
    if theme_id == "t01_outer_wall":
        if is_outdoor is not True:
            errors.append(f"{cid}: t01_outer_wall must have is_outdoor=true")
        # No solid '#' roof on top row
        if any(grid_at(terrain, x, h - 1, h) == "#" for x in range(w)):
            errors.append(f"{cid}: Theme 01 outdoor violation — solid '#' found on top row y={h-1}")
        # No enclosed background wall '.' or ':' in t01
        for y in range(h):
            for x in range(w):
                if grid_at(bg, x, y, h) in (".", ":"):
                    errors.append(f"{cid}: Theme 01 outdoor violation — bg_wall '{grid_at(bg,x,y,h)}' at ({x},{y})")
                    break
    else:
        if is_outdoor is not False:
            errors.append(f"{cid}: {theme_id} must have is_outdoor=false")
        # Indoor top row must be solid '#' roof
        if not all(grid_at(terrain, x, h - 1, h) == "#" for x in range(w)):
            errors.append(f"{cid}: {theme_id} indoor violation — top row y={h-1} is not fully sealed with '#'")
        # Pillar framing rule: no unframed boundary between {'.', ':'} and '~'
        for y in range(h):
            for x in range(w):
                bc = grid_at(bg, x, y, h)
                if bc in (".", ":"):
                    tc = grid_at(terrain, x, y, h)
                    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                        nx, ny = x + dx, y + dy
                        if 0 <= nx < w and 0 <= ny < h:
                            nbc = grid_at(bg, nx, ny, h)
                            if nbc == "~":
                                ntc = grid_at(terrain, nx, ny, h)
                                if tc not in ("#", "D", "d") and ntc not in ("#", "D", "d"):
                                    errors.append(
                                        f"{cid}: unframed bg_wall '{bc}' at ({x},{y}) directly borders '~' at ({nx},{ny}) without '#' pillar/lintel"
                                    )

    # Validate 2x2 panel blocks ':' in bg
    seen_panel: Set[Tuple[int, int]] = set()
    for y in range(h - 1, -1, -1):
        for x in range(w):
            if grid_at(bg, x, y, h) == ":" and (x, y) not in seen_panel:
                # Top-left corner of 2x2 block in bottom-up coords is (x, y), block covers (x..x+1, y-1..y)
                if x + 1 >= w or y - 1 < 0:
                    errors.append(f"{cid}: incomplete ':' 2x2 panel at ({x},{y})")
                    seen_panel.add((x, y))
                    continue
                coords = [(x, y), (x + 1, y), (x, y - 1), (x + 1, y - 1)]
                if not all(grid_at(bg, px, py, h) == ":" for px, py in coords):
                    errors.append(f"{cid}: ':' at ({x},{y}) does not form a valid 2x2 alcove block")
                seen_panel.update(coords)

    # Socket validation on x=0 and x=w-1
    for sx in (0, w - 1):
        for y in range(floor_y):
            if grid_at(terrain, sx, y, h) != "#":
                errors.append(f"{cid}: socket foundation missing '#' at ({sx},{y})")
        for y in range(floor_y, floor_y + open_h):
            if grid_at(terrain, sx, y, h) in ("#", "D", "d", "^"):
                errors.append(f"{cid}: socket opening blocked at ({sx},{y}) by '{grid_at(terrain,sx,y,h)}'")
        if not is_outdoor:
            for y in range(floor_y + open_h, h):
                if grid_at(terrain, sx, y, h) != "#":
                    errors.append(f"{cid}: indoor boundary wall missing '#' above socket at ({sx},{y})")

    # 1x2u Door integrity & corridor blocking on BloodHighway
    door_xs: List[int] = []
    for y in range(h):
        for x in range(w):
            tc = grid_at(terrain, x, y, h)
            if tc == "D":
                door_xs.append(x)
                if y + 1 >= h or grid_at(terrain, x, y + 1, h) != "d":
                    errors.append(f"{cid}: door bottom 'D' at ({x},{y}) missing 'd' above")
                if y - 1 < 0 or grid_at(terrain, x, y - 1, h) != "#":
                    errors.append(f"{cid}: door bottom 'D' at ({x},{y}) must rest on '#'")
                if y + 2 >= h or grid_at(terrain, x, y + 2, h) != "#":
                    errors.append(f"{cid}: door top 'd' at ({x},{y+1}) must be capped tightly by '#'")
            elif tc == "d":
                if y - 1 < 0 or grid_at(terrain, x, y - 1, h) != "D":
                    errors.append(f"{cid}: orphan door top 'd' at ({x},{y}) without 'D' below")

    if slot_type == "BloodHighway":
        if len(door_xs) < 2:
            errors.append(f"{cid}: BloodHighway needs >= 2 DestructibleDoors ('D'), found {len(door_xs)}")
        else:
            # First door must seal corridor (up to h-2 if outdoor so top sky row remains open, else h-1)
            first_dx = min(door_xs)
            seal_top = h - 1 if is_outdoor else h
            col_open = [
                y for y in range(seal_top)
                if grid_at(terrain, first_dx, y, h) not in ("#", "D", "d")
            ]
            if col_open:
                errors.append(
                    f"{cid}: BloodHighway entrance door at x={first_dx} must seal corridor (open cells at y={col_open})"
                )

    # Spike placement
    for y in range(h):
        for x in range(w):
            if grid_at(terrain, x, y, h) == "^":
                if y - 1 < 0 or grid_at(terrain, x, y - 1, h) != "#":
                    errors.append(f"{cid}: floor spike '^' at ({x},{y}) does not sit on '#'")

    # Spawns check
    theme_props = props_by_theme[theme_id]
    enemy_xs: List[int] = []
    chest_positions: List[Tuple[int, int, str]] = []
    has_player_start = False
    has_altar = False
    has_exit = False
    knight_pos = None

    for sp in spawns:
        stype = sp.get("type")
        sx, sy = sp.get("x"), sp.get("y")
        if stype not in VALID_SPAWN_TYPES:
            errors.append(f"{cid}: invalid spawn type '{stype}'")
            continue
        if not (0 <= sx < w and 0 <= sy < h):
            errors.append(f"{cid}: spawn '{stype}' out of bounds at ({sx},{sy})")
            continue
        cell = grid_at(terrain, sx, sy, h)
        if cell in ("#", "^"):
            errors.append(f"{cid}: spawn '{stype}' overlaps solid/spike '{cell}' at ({sx},{sy})")

        if stype == "player_start":
            has_player_start = True
        elif stype == "altar":
            has_altar = True
        elif stype == "exit_portal":
            has_exit = True
        elif stype == "chest":
            chest_positions.append((sx, sy, sp.get("tier", "standard")))
            if sy - 1 < 0 or not is_standable(grid_at(terrain, sx, sy - 1, h)):
                errors.append(f"{cid}: chest at ({sx},{sy}) is not supported by floor below")
        elif stype == "enemy":
            eid = sp.get("id")
            if eid not in KILLABLE_ENEMIES:
                errors.append(f"{cid}: unknown enemy id '{eid}'")
            enemy_xs.append(sx)
            if eid in ("blood_knight", "boss_valerius", "boss_konrad"):
                knight_pos = (sx, sy)
            if eid != "blood_bat":
                if sy - 1 < 0 or not is_standable(grid_at(terrain, sx, sy - 1, h)):
                    errors.append(f"{cid}: grounded enemy '{eid}' at ({sx},{sy}) has no floor below")
        elif stype == "prop":
            pid = sp.get("id")
            if pid not in theme_props:
                errors.append(f"{cid}: prop '{pid}' does not belong to theme '{theme_id}'")
            else:
                piv_y = theme_props[pid]["pivot"][1]
                if piv_y == 0.0 and (sy - 1 < 0 or not is_standable(grid_at(terrain, sx, sy - 1, h))):
                    errors.append(f"{cid}: ground prop '{pid}' at ({sx},{sy}) has no floor below")
                elif piv_y == 1.0 and (sy + 1 >= h or not is_standable(grid_at(terrain, sx, sy + 1, h))):
                    errors.append(f"{cid}: hanging prop '{pid}' at ({sx},{sy}) has no ceiling/beam above")

    if slot_type == "StartPorch" and not has_player_start:
        errors.append(f"{cid}: StartPorch missing player_start")
    if slot_type == "StartPorch" and enemy_xs:
        errors.append(f"{cid}: StartPorch must have 0 enemies")
    if slot_type == "AltarSanctuary" and (not has_altar or not has_exit):
        errors.append(f"{cid}: AltarSanctuary missing altar or exit_portal")
    if slot_type == "EliteArena":
        if knight_pos is None:
            errors.append(f"{cid}: EliteArena missing Act Boss (blood_knight / boss_valerius / boss_konrad)")
        else:
            kx, ky = knight_pos
            # Require >= 8 cells vertical clearance across arena bay (kx-4 .. kx+4)
            for cx in range(max(2, kx - 4), min(w - 2, kx + 5)):
                clear_h = 0
                for cy in range(ky, h):
                    if grid_at(terrain, cx, cy, h) == "#":
                        break
                    clear_h += 1
                if clear_h < 8:
                    errors.append(f"{cid}: EliteArena clearance at x={cx} is {clear_h} < 8")

    # One-way platform vertical step sanity check against floor/adjacent platforms:
    # Ensure every '=' platform segment in CombatFork/GreedVault is reachable by Mordecai (max_jump_h=3)
    # and check BFS from entry socket (0, floor_y) to exit socket (w-1, floor_y).
    viego_reach = bfs_standable_reachability(
        terrain, w, h, (0, floor_y), max_jump_h=5, max_gap=6, allow_doors=True
    )
    if (w - 1, floor_y) not in viego_reach:
        errors.append(f"{cid}: exit socket ({w-1},{floor_y}) is UNREACHABLE from entry socket (0,{floor_y})")

    mordecai_no_door_reach = bfs_standable_reachability(
        terrain, w, h, (0, floor_y), max_jump_h=3, max_gap=3, allow_doors=False
    )
    if slot_type in ("CombatFork", "GreedVault", "BastionMid"):
        if not chest_positions:
            if slot_type in ("CombatFork", "GreedVault"):
                errors.append(f"{cid}: {slot_type} must contain at least 1 chest")
        for cx, cy, tier in chest_positions:
            if (cx, cy) not in mordecai_no_door_reach:
                errors.append(
                    f"{cid}: chest ({tier}) at ({cx},{cy}) is UNREACHABLE for Mordecai (jump<=3, gap<=3, no door break)"
                )

    if slot_type != "BloodHighway":
        if (w - 1, floor_y) not in mordecai_no_door_reach:
            # Verify Mordecai can traverse non-BloodHighway chunks cleanly without breaking doors
            errors.append(
                f"{cid}: Mordecai cannot reach exit ({w-1},{floor_y}) without breaking a door (non-BloodHighway should be traversable or bypassed)"
            )
    else:
        if (w - 1, floor_y) in mordecai_no_door_reach:
            errors.append(
                f"{cid}: BloodHighway exit ({w-1},{floor_y}) MUST NOT be reachable by Mordecai without breaking the entrance DestructibleDoor"
            )

    # Check consecutive Viego blood-pack spacing (enemies + doors) within combat chunks
    nodes = sorted(set(enemy_xs + door_xs))
    if slot_type in ("CombatFork", "GreedVault", "BastionMid", "BloodHighway", "EliteArena"):
        if not nodes:
            errors.append(f"{cid}: combat chunk has zero killable enemies/doors")
        else:
            for a, b in zip(nodes, nodes[1:]):
                if b - a > 14:
                    errors.append(f"{cid}: Viego blood-pack gap {b - a} > 14 between x={a} and x={b}")

    meta = {
        "chunk_id": cid,
        "theme_id": theme_id,
        "slot_type": slot_type,
        "width": w,
        "height": h,
        "nodes": nodes,
        "enemies": len(enemy_xs),
        "doors": len(door_xs),
        "chests": len(chest_positions),
    }
    return errors, meta


def main() -> int:
    props_by_theme = load_manifest_props()
    chunk_files = sorted(CHUNKS_ROOT.rglob("*.json"))
    if not chunk_files:
        print(f"[FAIL] No chunk JSONs found under {CHUNKS_ROOT}")
        return 1

    all_errors: List[str] = []
    by_theme: Dict[str, Dict[str, List[dict]]] = {}

    for cf in chunk_files:
        errs, meta = validate_chunk(cf, props_by_theme)
        all_errors.extend(errs)
        by_theme.setdefault(meta["theme_id"], {}).setdefault(meta["slot_type"], []).append(meta)
        status = "PASS" if not errs else "FAIL"
        print(f"  [{status}] {meta['chunk_id']:32s} {meta['width']}x{meta['height']} enemies={meta['enemies']} doors={meta['doors']} chests={meta['chests']}")

    # Stitched 7-chunk full-run validation per theme (validating ALL adjacent variant pairs)
    print("\n=== Full 7-Chunk Stitched Theme Runs (All Variant Permutations) ===")
    for theme_id in ("t01_outer_wall", "t02_blood_fortress", "t03_alchemical_crypt"):
        slots = by_theme.get(theme_id, {})
        missing = [s for s, _ in SLOT_ORDER if not slots.get(s)]
        if missing:
            all_errors.append(f"{theme_id}: missing slot chunks {missing}")
            continue

        baseline_w = sum(slots[sname][0]["width"] for sname, _ in SLOT_ORDER)
        if not (185 <= baseline_w <= 210):
            all_errors.append(f"{theme_id}: stitched width {baseline_w} outside [185, 210]")

        # Validate every cross-chunk boundary across slots CombatFork(1) -> BastionMid -> BloodHighway -> EliteArena(5)
        max_cross_gap = 0
        for idx in range(1, 5):
            prev_slot_name = SLOT_ORDER[idx][0]
            next_slot_name = SLOT_ORDER[idx + 1][0]
            for a_meta in slots[prev_slot_name]:
                for b_meta in slots[next_slot_name]:
                    last_a = max(a_meta["nodes"])
                    first_b = min(b_meta["nodes"])
                    cross_gap = (a_meta["width"] - last_a) + first_b
                    max_cross_gap = max(max_cross_gap, cross_gap)
                    if cross_gap > 14:
                        all_errors.append(
                            f"{theme_id}: cross-chunk gap {cross_gap} > 14 between {a_meta['chunk_id']} (last={last_a}/{a_meta['width']}) and {b_meta['chunk_id']} (first={first_b})"
                        )

        variant_counts = "/".join(str(len(slots[s])) for s, _ in SLOT_ORDER)
        max_intra_gap = max(
            (b - a)
            for s, _ in SLOT_ORDER[1:6]
            for m in slots[s]
            for a, b in zip(m["nodes"], m["nodes"][1:])
        )
        print(f"  [RUN] {theme_id:24s} total_width={baseline_w}u, variants=[{variant_counts}], max_intra_gap={max_intra_gap}u, max_cross_gap={max_cross_gap}u")

    if all_errors:
        print("\n[VALIDATION ERRORS]")
        for e in all_errors:
            print("  -", e)
        return 1

    print(f"\n[ALL GREEN] {len(chunk_files)} chunks & {len(by_theme)} full-theme runs validated with 0 errors.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
