Tri-count rule (Instinct 194021): raw count from PolygonVertexIndex in the exported FBX itself, sum(len-2), no Blender re-import (= Unity number); duplicate faces removed before export.

# Fishery — Darkness v3 (Instinct 194221/194224 two tweaks, then zip)

2026-12-31. Structure approved as-is (fish ribcage + skull), no redesign.
Two tweaks only:
1. Banner contrast: banner_dark.png redrawn — saturated red cloth with
   baked fold shading, big pale bone disc/ring symbol + pale border +
   stitch line, burnt jagged bottom. Reads as a banner at gameplay
   distance, not a flat red rectangle. Blender-only tint removed so
   the texture itself carries the final colours.
2. Leaping fish enlarged ~44% (s 1.25 -> 1.80, raised, splash ring
   widened) so the fishery reads as fishing from gameplay distance.

## Size
- Exactly 4.465 x 5.075 x 5.106 m at every LOD, base z=0.
  Stone #392E40 / trim #2E2531, purple fire.

## Verification (verify.log, FBX re-import + raw parse)
- Objects: 17 per LOD (11 Static merged per material + 6 Anim_).
- Materials: 12 = 12 textures, none missing.
- Raw FBX tris from PolygonVertexIndex: LOD0 23,984 / LOD1 11,042 /
  LOD2 5,853. Duplicate faces 0 in every exported FBX.
- Lcl Scaling (1,1,1), UnitScaleFactor 100, parents none.

## Anim_ parts
- Anim_Bob_Boat, Anim_Jump_Fish, Anim_Sway_BannerRight,
  Anim_Sway_DryingRack, Anim_Sway_LanternGlow, Anim_Sway_Net
