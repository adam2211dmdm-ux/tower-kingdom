Tri-count rule (Instinct 194021): raw count from PolygonVertexIndex in the exported FBX itself, sum(len-2), no Blender re-import (= Unity number); duplicate faces removed before export.

# Port — Darkness v3 (Instinct 194199 closeup fixes, replaces v2)

2026-12-31. Same structure/design, no redesign. Two fixes only:
1. Boat reads as a boat: tall plank hull sides with pale bone gunwale,
   two bone strake lines and 7 rib bones proud of the outside face,
   bow skull and stern post rising clear of the deck; sail smaller
   and higher (bottom 3.24) so it sits above the hull, not instead
   of it. Anim_Bob_BoneBoat unchanged name.
2. Chimney pennant is now a triangular streaming cloth with waves,
   not a flat red rectangle. Team banner folds from v2 kept.

## Size
- Exactly 6.74 x 6.96 x 8.70 m at every LOD, base z=0,
  min (-3.370, -3.480, 0.000). Stone #392E40 / trim #2E2531.

## Verification (verify.log, FBX re-import + raw parse)
- Objects: 17 per LOD (12 static + 5 Anim_).
- Materials: 12 = 12 textures, none missing. Team banner material
  `banner_dark` contains `banner`.
- Raw FBX tris from PolygonVertexIndex: LOD0 23,610 / LOD1 12,674 /
  LOD2 6,213. Duplicate faces 0 in every exported FBX.
- Lcl Scaling (1,1,1), UnitScaleFactor 100, parents none.

## Anim_ parts
- Anim_Sway_CraneCrate, Anim_Bob_BoneBoat, Anim_Sway_BannerRight,
  Anim_Pulse_LanternGlow, Anim_Sway_DockNet

## Files
- port-dark_LOD0.fbx / port-dark_LOD1.fbx / port-dark_LOD2.fbx
- port-dark-v3.blend, textures/ (12), this CHANGES.md
