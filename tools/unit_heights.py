#!/usr/bin/env python3
"""Generate Assets/Resources/unit-heights.txt: the authored height of every model a unit can be.

Why a checked-in table and not a runtime measurement (main, 2027-01-02 02:12 EET): three faults
in one night had the same shape - the size bridge's drifting median, a skinned bounds read off
unposed bones, and localBounds standing in for the authored body. Each one measured a body
against something that was itself wrong. One table, read out of each FBX once, removes the
measurement from the loop: the bridge, the camera framing and the proof all compare against a
number somebody can see in a diff.

Rows are keyed by the model name Models.Load takes (Resources-relative, no extension), because
that is what a spawned unit actually reports. A model that a unit can resolve to and that is
missing from the list below shows up at runtime as a MISSING row rather than as a silent zero.

Run: python3 tools/unit_heights.py            (writes the table)
     python3 tools/unit_heights.py --check    (fails if the table is stale)
"""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "fbx"))
import fbxworld  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
RES = os.path.join(ROOT, "Assets", "Resources")
OUT = os.path.join(RES, "unit-heights.txt")

# Every model a unit kind can resolve to today, from Models.cs: the Mixamo bodies, the kit
# fallbacks, the two horse packages, the catapults and the dragons. Adding a unit model means
# adding its name here and re-running this script - one row, one diff.
MODELS = [
    # Mixamo bodies (MixamoCharacter)
    "Characters/Brute_raw",
    "Characters/Castle_Guard_01_raw",
    "Characters/Demon_raw",
    "Characters/Erika_Archer_raw",
    "Characters/Knight_D_Pelegrini_raw",
    "Characters/Nightshade_J_Friedrich",
    "Characters/Paladin_J_Nordstrom",
    "Characters/Paladin_J_Nordstrom_raw",
    "Characters/Pete_raw",
    "Characters/doctor/doctor_dark_LOD0",
    "Characters/doctor/doctor_light_LOD0",
    "Characters/spy/spy_light_LOD0",
    "Characters/spy_dark/spy_dark_LOD0",
    "wb_v1/Warrok_dark_beast",
    # kit fallbacks (UnitModel)
    "light_swordsman",
    "light_archer",
    "dwarf_warsmith",
    "dark_mage",
    "goblin_archer",
    "orc_warrior",
    "hero_king",
    "orc_hero",
    "worker",
    "dark_worker",
    "octo_warrior",
    "spy",
    "medic_team",
    "medic_team_dark",
    # horses (HorseModel)
    "hr_v2/light/arabian-horse-light_LOD0",
    "hr_v2/dark/arabian-horse-dark_LOD0",
    # catapults (CatapultModel)
    "cp_v4/catapult-v4_LOD0",
    "ct_v2_blue/ct_v2",
    "ct_v2_red/ct_v2",
    # dragons (UnitModel)
    "dr_v7/dragon-v7-blue_LOD0",
    "dr_v7/dragon-v7-red_LOD0",
    "dr_v4/dragon-v4-blue_LOD0",
    "dr_v4/dragon-v4-red_LOD0",
]


def resolve(model):
    """The FBX a model name loads from: Models/<name>.fbx, else <name>.fbx (Characters/...)."""
    for cand in (os.path.join(RES, "Models", model + ".fbx"),
                 os.path.join(RES, model + ".fbx")):
        if os.path.isfile(cand):
            return cand
    return None


# A unit body is between these. Anything outside is a file this tool cannot read, or a model that
# is not a unit body - and a row saying so is worth more than a number nobody should trust.
PLAUSIBLE = (0.5, 20.0)


def height_of(path):
    """World-space height of the file's geometry, in metres, from its own node transforms.

    Returns None when the file yields nothing readable or a height outside PLAUSIBLE, so the row
    is written as UNREAD with the reason instead of as a number that would then be used as a
    reference. Nine of the Mixamo Characters/*_raw files are FBX 7700 and this parser reads
    nothing from them; that is a gap in the tool, and it is visible in the table rather than
    silently zero.
    """
    lo, hi = fbxworld.world_bbox(path)
    h = hi[1] - lo[1]
    if h <= 0.0:
        return None, "no geometry the parser could read"
    if not (PLAUSIBLE[0] <= h <= PLAUSIBLE[1]):
        return None, "read %.3f m, outside %.1f..%.1f" % (h, PLAUSIBLE[0], PLAUSIBLE[1])
    return h, ""


def build():
    rows = []
    missing = []
    for m in MODELS:
        p = resolve(m)
        if p is None:
            missing.append(m)
            continue
        try:
            h, why = height_of(p)
        except Exception as ex:
            h, why = None, str(ex)
        if h is None:
            rows.append((m, None, why))
            missing.append("%s: %s" % (m, why))
        else:
            rows.append((m, h, ""))
    return rows, missing


def render(rows):
    out = ["# Authored unit heights, in metres, read out of each FBX by tools/unit_heights.py.",
           "# One row per model a unit can resolve to. Regenerate rather than edit by hand;",
           "# tools/prepush_checks.py fails when this table and the FBX files disagree.",
           "# model\tmetres"]
    for m, h, why in rows:
        out.append("%s\t%s" % (m, "UNREAD" if h is None else "%.3f" % h))
    return "\n".join(out) + "\n"


def main():
    rows, missing = build()
    text = render(rows)
    if "--check" in sys.argv:
        try:
            have = open(OUT, encoding="utf-8").read()
        except OSError:
            have = ""
        if have != text:
            print("unit-heights.txt is stale: %d row(s) differ from the FBX files" % len(rows))
            for line in text.splitlines():
                if line.startswith("#"):
                    continue
                if line not in have:
                    print("  new/changed: " + line)
            return 1
        print("unit-heights.txt matches %d model(s), %d unread" % (len(rows), len(missing)))
        return 0
    with open(OUT, "w", encoding="utf-8") as f:
        f.write(text)
    print("wrote %s: %d model(s)" % (OUT, len(rows)))
    if missing:
        print("MISSING (no FBX found or unreadable): " + ", ".join(missing))
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
