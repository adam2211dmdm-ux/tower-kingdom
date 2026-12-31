Tri-count rule (Instinct 194021): raw count from PolygonVertexIndex in the exported FBX itself, sum(len-2), no Blender re-import (= Unity number); duplicate faces removed before export.

# Elixir store — Darkness v3 (Instinct 194226/194229: banner contrast + under cap, then zip)

2026-12-31. v2 structure approved as-is (glowing purple tank in iron
cage, giant bone claw over the dome), no redesign. Two changes only:
1. Banner contrast (194226): banner_dark.png is now the fishery-v3
   standard — saturated red cloth, baked fold shading, big pale bone
   disc/ring symbol + pale border, burnt jagged bottom; Blender-only
   tint removed so the texture carries the final colours. Both red
   banners read at gameplay distance.
2. LOD0 triangles under the 30,000 cap (194229): decimate ratio
   0.74 -> 0.735, raw LOD0 30,114 -> 29,940. No shape change.

## Size
- Exactly 9.729 x 7.603 x 6.536 m at every LOD, base z=0.
  Stone #392E40 / trim #2E2531, purple fire.

## Verification (verify.log, FBX re-import + raw parse)
- Objects: 14 per LOD (8 Static merged per material + 6 Anim_).
- Materials: 11 = 11 textures, none missing.
- Raw FBX tris from PolygonVertexIndex: LOD0 29,940 / LOD1 15,142 /
  LOD2 7,858. Duplicate faces 0 in every exported FBX.
- Lcl Scaling (1,1,1), UnitScaleFactor 100, parents none.

## Anim_ parts
- Anim_Rise_Bubbles, Anim_Rise_ChimneySmoke, Anim_Spin_ValveWheelLeft,
  Anim_Spin_ValveWheelRight, Anim_Sway_Banner, Anim_Sway_Lantern
