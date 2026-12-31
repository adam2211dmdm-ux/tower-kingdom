# Meat store — Darkness v2 (proof sent 194273/194275/194276)

2026-12-31. v2 = v1 design unchanged, one change only: banner_dark.png
replaced with the fishery-v3 contrast standard (saturated red cloth,
pale bone disc/ring symbol + border, burnt jagged bottom) and the
Blender banner tint removed, per Instinct 194221/194224/194226 banner
contrast notes. Proof sent to Instinct, no zip before his approval.
Adam is final judge; no approval claimed.

## Design (darkness language B, bone fortress)
Four giant femur leg-bones are the load-bearing corner pillars of
this tall narrow store: bowed shafts with paired condyle knobs and
iron collars stand in stone sockets and carry the heavy hide roof
cap on rib-bone rafters tied by side rails and a vertebra ridge
beam — remove the femurs and the roof falls. A rib-bone rail
between the front femurs carries curved hooks with two cured
joints, a ribbed carcass and a sausage string under the eave.
Storefront is an iron cage (bars, rails, lintel spikes) over a
purple cold-glow interior with three hanging joints, timber
counter with chopping block and cleaver, hide awning with bone
teeth, red team banner, bone sign plaque with meat relief, two
purple lanterns, side door, stone chimney with bone/iron rings
and purple-grey smoke. Stone #392E40 / trim #2E2531 (Instinct
193815), purple fire/glow. Not a recolour of the light meat store;
distinct from cookhouse carcass ribs + skull oven, port bone
boat/crane, fishery giant fish ribcage.

## Size (Instinct 193913 standing size, 193914 height rule)
- Exactly 2.850 x 3.200 x 6.000 m at every LOD, base z=0,
  min (-1.425, -1.600, 0.000). Topmost point = top of the chimney
  smoke at 6.00. Facade Blender -Y -> FBX +Z, no flip.

## Budget / verification (verify.log, FBX re-import + raw parse)
- Objects: 17 per LOD (7 static merged per material + 10 Anim_).
- Materials: 11, every material name = a textures/*.png basename,
  none missing. Team banner material `banner_dark` contains
  `banner` (engine identity tint applies).
- Raw FBX tris from PolygonVertexIndex in the exported files:
  LOD0 18,326 / LOD1 8,519 / LOD2 4,421. LOD0 under the 30,000 cap.
- Duplicate faces removed before export; raw check finds
  0 duplicate faces in every exported FBX.
- Raw node Lcl Scaling (1,1,1), UnitScaleFactor 100, parents none,
  object scales (1,1,1) at every LOD. FBX_SCALE_ALL export.

## Anim_ parts (separate, pivots baked)
Exact light meatstore v4 names reused (all 10):
- Anim_Rise_ChimneySmoke (4 smoke puffs over the chimney)
- Anim_Sway_Awning (hide awning + bone edge/teeth/ribs)
- Anim_Sway_Banner (red team banner, left front femur)
- Anim_Sway_Door (right side door, pivot at hinge edge)
- Anim_Sway_Lantern (2 purple lantern flames)
- Anim_Sway_MeatCarcass (eave carcass + centre cage joint)
- Anim_Sway_MeatJoint1 (left eave joint + left cage joint)
- Anim_Sway_MeatJoint2 (right eave joint + right cage joint)
- Anim_Sway_MeatSausages (sausage string on the eave rail)
- Anim_Sway_Sign (bone sign plaque, right front femur)

## Render inspection
Gameplay / front / closeup renders inspected and fixed over three
builds (cage joints moved in front of the glow plane so they read
behind the bars, glow toned down, chimney moved to the front roof
slope so smoke reads, awning lowered with bone ribs, diagonal
brace removed from the door side, bamboo-like femur rings removed,
lanterns/femurs pulled inside the footprint, cameras pulled back
so the full 6.00 m height and both footprint rulers are in frame).
Remaining known defects for Instinct/Adam to judge: femur shafts
still read smooth/pole-like at gameplay distance and condyles are
ball-like; smoke is dark and cap-like rather than fading; awning
still slightly slab-like and the carcass tip nearly touches it;
sign plaque and banner partly occluded by femur/meat; cage glow
still bright lavender; cleaver reads as a dark wedge.

## Files
- meatstore-dark_LOD0.fbx / meatstore-dark_LOD1.fbx /
  meatstore-dark_LOD2.fbx
- meatstore-dark-v1.blend, textures/ (11), build/verify scripts
  + logs
- renders/meatstore-dark-v1-gameplay.png, -front.png, -closeup.png
  (visually inspected; full 6.00 m height and both footprint
  rulers in frame)
