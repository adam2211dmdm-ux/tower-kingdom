Tri counts come ONLY from the raw exported FBX PolygonVertexIndex sum(len-2), never from Blender re-import: LOD0 27862 / LOD1 12642 / LOD2 6596.

# Wall DARKNESS v2 — 2026-12-31 (proof-first, held behind farm, no zip)

v2 = v1 design UNCHANGED, one change only, exactly like
waterworks-dark v2 and farm-dark v2: banner_dark.png replaced with
the fishery-v3 banner contrast standard (saturated red cloth, large
pale bone ring emblem + border readable at gameplay distance, burnt
jagged bottom; file byte-identical to fishery-dark-v3 /
waterworks-dark-v2 / farm-dark-v2, md5 73599c8a9a19fb7a6141b2faa88d07e8,
512x1024 — same 1:2 proportions as the v1 wall banner, so no
adaptation needed) and the Blender banner tint (2.3, 0.55, 0.6)
removed so the banner is not washed out. Design unchanged: five
giant femur posts carry a vertebra spine beam, black-stone panels
hang between them (stone #392E40 / trim #2E2531), skull merlons,
centre horned skull with purple flame crown, red team banner,
glowing arrow slits, cage lanterns, hanging skull cages, chains,
bone teeth, rubble. Tiles end-to-end along X, nothing outside the
10.02 x 1.60 footprint.

Held ready behind farm-dark v2 proof awaiting Instinct approval —
wall is the LAST darkness building in the queue. Nothing sent on
Telegram from this build. Proof-first: no zip before Instinct
approves the proof and asks. Install/build/APK are Instinct's;
Adam is final judge. No approval claimed. No code/repo touched.
Echo ignored.

## Verified from raw exported FBX (verify.log)
- Dims every LOD: exactly 10.020 x 1.600 x 3.400 m,
  min (-5.010, -0.800, 0.000), base z=0 (FBX base y=0 after axis
  conversion), origin base centre, top = centre skull flame tip.
  Facade Blender -Y -> FBX +Z, no flip.
- 11 objects/LOD (5 static merged per material + 6 Anim_, names
  exact as v1): Anim_Pulse_Flame, Anim_Sway_Banner,
  Anim_Sway_CageL, Anim_Sway_CageR, Anim_Sway_LanternL,
  Anim_Sway_LanternR.
- Raw tris (PolygonVertexIndex sum(len-2)): 27862 / 12642 / 6596,
  identical to v1, LOD0 under the 30,000 cap; polygons
  16105 / 9995 / 5983 (LOD1/LOD2 +1 polygon vs v1: decimation
  variance on rebuild, tris/dims/object/Anim/material sets
  identical); duplicate faces 0 every LOD.
- 7 materials = 7 textures, all name_match, no missing textures:
  banner_dark, flame_purple, iron_dark, skull_bone, stone_wall,
  stone_wall_trim, window_glow_dark. Team banner material
  `banner_dark` contains `banner` (engine identity tint applies).
- Lcl Scaling (1,1,1) every mesh node; UnitScaleFactor 100;
  no parents; object scales (1,1,1). FBX_SCALE_ALL export.

## Render inspection
Gameplay / front / closeup renders (same cameras as v1) inspected
visually: banner reads at gameplay distance (saturated red, pale
bone ring + border, jagged burnt bottom), no black box, no
broken/missing textures, silhouette intact (spine beam + skull
merlons on top, femur posts in the panel gaps, purple slits and
lanterns).

## Files
build_wall_dark_v2.py, verify_wall_dark_v2.py, wall-dark-v2.blend,
wall-dark_LOD0/1/2.fbx, textures/ (7 png), renders/
(wall-dark-v2-gameplay.png, wall-dark-v2-front.png,
wall-dark-v2-closeup.png), build.log, verify.log, CHANGES.md.
