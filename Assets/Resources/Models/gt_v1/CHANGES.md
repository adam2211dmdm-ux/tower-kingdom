# Gate v1 — 2026-12-29 (Instinct order relayed by Adam 07:42 EET)

Real gate slotting into the wall: same recipe/palette/materials as the
fixed wall segment (wall-model-v1), centre segment in proof renders,
scene tiles = plain wall so joint/walkway/merlon continuity shows.
Base script: wall-gate-v1-20261226 (Instinct 188056 frame), adapted:
door leaves separate, blue variant, material-named textures, atlas pass.

## Dimensions (metres, x across strip, front = -y, z up)
- Strip 10.00 wide (x -5..5), base depth 2.55, curtain 1.78 — identical
  to plain wall segment; overall bounds 10.39 x 4.17 x 7.31 (end panels,
  lanterns/threshold, pennant finials).
- Clear passage 3.20 wide, 2.90 at jambs to 3.40 arch crown; segmental
  arch 9 voussoirs + keystone; gate piers 1.10 wide, depth 2.30.
- Doors: double timber leaves 1.56 x 2.85 x 0.14 each, recessed reveal,
  iron bands/studs/strap hinges/ring handles, meeting stile + drop bolt
  on right leaf, arched transom + grille above.

## Movable / separate parts (every LOD, plain + atlas, red + blue)
- `Anim_Sway_DoorLeft` origin (-1.58, 0.44, 0) = hinge axis, 2,864 tris LOD0
- `Anim_Sway_DoorRight` origin (1.58, 0.44, 0) = hinge axis, 2,912 tris LOD0
- `Anim_Sway_Banner` shield banner separate object; `Pennants_Team` separate.
- Instinct animates doors in code; nothing merged into static body.

## Counts (limit 35,000)
- Plain red/blue: 16 objects, tris 13,728 / 7,978 / 4,508 LOD0/1/2
- Atlas red/blue: 9 objects, tris 13,728 / 8,022 / 4,400 LOD0/1/2

## Team colours
Red = dusty dark red (banner/cloth tint baked into textures).
Blue = cloth/banner material swap only (BannerBlue/BlueCloth,
AtlasClothBlue); geometry identical. Both FBX sets exported.

## Textures
`textures/<Material>.png` for every plain material (tints baked, node
tints do not export) + stone normal/rough companions; `atlases/` =
wall atlases + atlas_cloth_blue.png. Zip withheld until Instinct
approves proof and asks (his rule); split shape/textures if >20 MB.

## Proof renders (visually inspected 2026-12-29)
gameplay (opening + threshold read at distance), front, closeup
(door planks/bands/rings/arch/shield read), blue gameplay (centre
segment blue, scene wall tiles stay red), darkgrass.

## Approval 2026-12-29
Instinct approved proof (191701), condition: door leaves must be two
separate parts with clear names so code can open/close them. Verified
in all 12 FBX (plain+atlas, red+blue, LOD0/1/2): Anim_Sway_DoorLeft
and Anim_Sway_DoorRight present as separate objects, origins on hinge
axes. Zip sent after approval per his request.
