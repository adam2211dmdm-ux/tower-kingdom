# Fishery model v5 — 2026-12-29 (Instinct order 191706, 07:57 EET)

Real fish farm, not a house (the game was putting a plain house model
in its place; v4's tall hut is replaced). Same style/materials as the
port model. Models only: no code touched, no install, no repo push,
no APK. Proof first; zip withheld until Instinct approves and asks.

## Layout (metres, front = -Y, origin ground centre)
- Two raised fish ponds dominate the front: pond A 1.82x1.86 at
  (-1.09,-1.18) with a sagging net stretched over it on four posts,
  cork floats, jumping fish; pond B 1.66x1.66 at (1.17,-1.28) with a
  small boat floating in it + buoy. Stone basin walls, wet dark plank
  cladding + rim caps (WetWood, port style), dark calm water with
  broken foam edge strips, shine streaks, ripple rings, fish shadows
  under the surface, reeds at the corners, sluice channel + gate
  between the ponds under the central wet-plank walkway.
- Back-left: low OPEN shelter (lean-to shingle roof on posts, plank
  back/side walls, work bench with fish, fish crates, barrels, sack,
  two team banners + hanging lantern on the front beam, team flag on
  the ridge). Back-right: drying rack with diamond net, cork floats
  and 4 hanging fish (v4 fish body, forked tails up), fish crates and
  barrel below, second small boat on trestles in front of it, spare
  oars, hoist post over the walkway lifting a fish crate.
- Bounds 4.26 x 4.56 x 4.54, mins [-2.13,-2.25,-0.10] maxs
  [2.13,2.31,4.44] vs code rect 4.21x4.57 (half 2.104x2.284): the
  ~3 cm x / ~3 cm back overhang is roof/rim overhang; pilings sit
  10 cm below ground. Height 4.44 to flag finial (v4 was 7.51).

## Counts (limit 35,000)
- Plain red/blue: 38 objects, tris 26,252 / 12,950 / 6,280 LOD0/1/2.
- Atlas red/blue: 24 objects (6 atlas groups + TeamBanner + anim),
  tris 26,252 / 12,930 / 6,230 LOD0/1/2.
- Geometry identical red/blue; blue = TeamBanner cloth swap only
  (dusty dark red / dusty dark blue, tints baked).

## Movable parts (separate, unmerged, every LOD, plain + atlas,
## red + blue — 19 Anim objects, strings-verified in all 12 FBX)
Anim_Bob_Boat (1.17,-1.30,0.46), Anim_Bob_BoatDry (1.12,0.18,0.62),
Anim_Bob_Buoy (1.78,-1.86,0.54), Anim_Jump_Fish (-0.55,-0.62,0.50),
Anim_Sway_Banner (-1.58,0.58,2.32), Anim_Sway_BannerRight
(-0.46,0.58,2.32), Anim_Sway_DryingRack (1.18,1.78,0.14),
Anim_Sway_Fish01-04 (x 0.66/1.02/1.38/1.74, 1.73, 3.28),
Anim_Sway_Flag (-1.02,2.18,4.18), Anim_Sway_HoistLoad (0.08,-0.56,2.28),
Anim_Sway_Lantern + LanternGlow (-1.02,0.58,2.40),
Anim_Sway_Net + NetFloats (1.18,1.66,1.94),
Anim_Sway_NetPond + NetPondFloats (-1.09,-1.18,1.42).

## Textures
`textures/<Material>.png` for every plain material (tints baked) plus
the source texture names; `atlases/` = fishery atlases (atlas_flat
carries dark water/fish). Zip withheld until Instinct approves proof
and asks; split shape/textures if over 20 MB.

## Proof renders (visually inspected 2026-12-29)
gameplay (two ponds + net + boats + hanging fish read at distance,
not a house), closeup (wet planks, foam edge, crates, banners,
lantern read), blue gameplay, darkgrass. Grayscale check done.
First build's shelter roof sloped the wrong way and floated — fixed
(+13 deg, seated on the beam) and rebuilt before sending.
