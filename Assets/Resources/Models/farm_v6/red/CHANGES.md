# Farm DARKNESS v2 — 2026-12-31 (proof-first, no zip before Instinct approval)

Raw-FBX tri counts (PolygonVertexIndex, verify_farm_dark_v2.py):
LOD0 25404 / LOD1 11735 / LOD2 6050.

v2 = v1 design UNCHANGED, one change only, exactly like
waterworks-dark v2: banner_dark.png replaced with the fishery-v3
banner contrast standard (saturated red cloth, large pale bone
ring emblem + border readable at gameplay distance, burnt jagged
bottom; file identical to fishery-dark-v3/waterworks-dark-v2) and
the Blender banner tint (2.3, 0.55, 0.6) removed so the banner is
not washed out. Design unchanged: three giant long-bone A-frame
trusses carry the hide roof over the stone barn (stone #392E40 /
trim #2E2531), stone silo with bone bands, hay crane + hanging
bale, bone-spoke cart, dead-wheat crop plot in bone fence, scythe
weathervane, purple-flame lanterns/glow.

Verified from raw exported FBX (verify.log; PolygonVertexIndex +
model transforms + GlobalSettings, not Blender re-import alone):
- Dims every LOD: 4.480 x 5.060 x 7.500 m, base y=0 (z-up 0..7.500).
- 17 objects/LOD (8 Anim_ exact v1/light names + 9 static merged
  per material): Anim_Rise_SmokeVent, Anim_Spin_HayCrane,
  Anim_Spin_Weathervane, Anim_Sway_Banner, Anim_Sway_DoorLeft,
  Anim_Sway_DoorRight, Anim_Sway_HayCraneLoad, Anim_Sway_Lantern.
- Tris raw: 25404 / 11735 / 6050 (LOD0 < 30,000); polys
  14805 / 9522 / 5601; duplicate faces 0 every LOD.
  (LOD2 6050 vs v1 6048: decimation variance on rebuild, dims and
  object/Anim/material sets identical.)
- 12 materials = 12 textures, all name_match, no missing textures:
  banner_dark, crop_dark, dark_timber, flame_purple, hay_dark,
  hide_dark, iron_dark, skull_bone, smoke_dark, stone_wall,
  stone_wall_trim, window_glow_dark.
- Lcl Scaling (1,1,1) every mesh node; UnitScaleFactor 100;
  no parents; object scales (1,1,1).

Proof renders inspected visually (gameplay/front/closeup, same
cameras as v1): banner reads at gameplay distance (saturated red,
pale bone ring + border), no black box, no broken/missing
textures, silhouette intact.

Proof-first: no zip before Instinct approves the proof and asks.
Install/build/APK are Instinct's; Adam is final judge.
No code/repo touched. Echo ignored.
