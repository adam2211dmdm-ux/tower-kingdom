# Arabian horse + tack v2 — Echo (193317/193318)

Changes from v1 (193300), per Instinct 193317:
1. Textures in ONE folder only: `textures/` (rig_basecolor.jpg, rig_basecolor_dark.jpg,
   rig_normal.jpg). No .fbm folders, no repeated copies. Every FBX references
   `../textures/<file>` (relative path, verified in FBX strings + re-import resolves).
   Extract part1 and part2 into the SAME root folder so `../textures/` resolves for dark too.
2. LOD switch distances (camera distance to horse) — UPDATED:
   - LOD0: 0-20 m (horse 29,990 tris + tack 11,572)
   - LOD1: 20-90 m (horse 7,999 + tack 6,344)  <- gameplay camera 67.86 m now shows LOD1
   - LOD2: 90 m+ (horse 2,999 + tack 3,456)
3. Pixel measurement (exact, see CHANGES.md): LOD1 horse+tack at real gameplay camera
   (67.86 m, 48.75 m up, 45.9 deg down, FOV 52 vertical), transparent-film render,
   alpha bounding box: 21x24 px in 1000x750 frame; 17x19 px in 800x600 frame.
   The earlier "~15 px" was the solid core only (alpha>=250: 17x14) — understated, corrected here.

## Contents
- part1: light/arabian-horse-light_LOD0/1/2.fbx, textures/, renders/, README, CHANGES
- part2: dark/arabian-horse-dark_LOD0/1/2.fbx, README, CHANGES (textures from part1)
- Blanket = team colour, material `Mat_Team_cloth` in every FBX (light red / dark blue).
- Dark coat: rig_basecolor_dark.jpg, same UVs. 53 bones, anims idle/walk/run/canter/jump.
- Tack: 26 skinned objects (saddle, blanket+gold trim, girth, stirrups, bridle, reins).
- Materials: Material_0, Mat_Team_cloth, Mat_TackLeather, Mat_TackLeatherDark, Mat_TackTrim, Mat_TackMetal.
