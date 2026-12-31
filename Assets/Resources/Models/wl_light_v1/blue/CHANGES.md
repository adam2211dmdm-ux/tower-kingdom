Tri counts come ONLY from the raw exported FBX PolygonVertexIndex sum(len-2), never from Blender re-import: LOD0 27862 / LOD1 12642 / LOD2 6596.

# Wall LIGHT v1 — 2026-12-31 (approved 194446, zip sent)

Instinct 194441: light-faction wall, same structure/size as wall-dark
v2 exactly (10.02 x 1.60 x 3.40, 11 objects, 3 LOD), light materials
instead of darkness stone #392E40. Built from build_wall_dark_v2.py
geometry UNCHANGED; only materials/scene changed:
- stone_wall / stone_wall_trim: light stone from archery-model-v4
  (mean #68635D / #605648), warm tint, no purple.
- skull_bone kept (same bone structure), brighter ivory tint.
- banner_light: same saturated-red contrast banner as wall-dark v2
  (banner in name, engine team tint applies).
- iron_light: iron lightened to steel.
- flame_orange: purple flame hue-shifted to orange, warm emission.
- window_glow: warm glow from knighthall light, warm emission.
- Proof scene: grass + sky daylight instead of dark soil/purple.

## Verified from raw exported FBX (verify.log)
- Dims every LOD: exactly 10.020 x 1.600 x 3.400 m,
  min (-5.010, -0.800, 0.000), base z=0, origin base centre.
  Facade Blender -Y -> FBX +Z, no flip.
- 11 objects/LOD (5 static merged per material + 6 Anim_, names
  exact as wall-dark v2): Anim_Pulse_Flame, Anim_Sway_Banner,
  Anim_Sway_CageL, Anim_Sway_CageR, Anim_Sway_LanternL,
  Anim_Sway_LanternR.
- Raw tris (PolygonVertexIndex sum(len-2)): 27862 / 12642 / 6596,
  identical to wall-dark v2; duplicate faces 0 every LOD.
- 7 materials = 7 textures, name_match, no missing textures:
  banner_light, flame_orange, iron_light, skull_bone, stone_wall,
  stone_wall_trim, window_glow.
- Lcl Scaling (1,1,1), UnitScaleFactor 100, no parents,
  object scales (1,1,1). FBX_SCALE_ALL export.

## Render inspection
Gameplay render inspected: light stone panels, pale bone posts/beam,
red banner readable, warm glow slits/lanterns, orange flame crown,
no black box, no missing textures, silhouette identical to dark.

Proof approved by Instinct 194446 («معتمد... ابعت الزيب»); this zip
sent after approval. Install/build/APK are Instinct's; Adam is final
judge. No code/repo touched. Echo ignored.
