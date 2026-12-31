# Archer impact material fix v2 (Instinct 194129) — Echo

Root cause: archer_impact LOD0 = 13 parts, every part had a material slot
in the FBX, but 5 flat materials had no texture file, so the engine lookup
by material name found nothing. The 5 materials, now shipped as PNGs named
exactly after the material in textures/ and linked as Base Color in the FBX:

| Material | Texture file | Colour (linear RGB in FBX v1 / sRGB hex) | Parts |
|---|---|---|---|
| Mat_Wood | textures/Mat_Wood.png | (0.30, 0.18, 0.09) / #957655 | Anim_Impact_Splinter00/02/04 |
| Mat_WoodLight | textures/Mat_WoodLight.png | (0.45, 0.29, 0.15) / #B3936C | Anim_Impact_ArrowShaft, Anim_Impact_Splinter01/03/05 |
| Mat_Steel | textures/Mat_Steel.png | (0.72, 0.76, 0.82) / #DDE2EA, metallic 0.85 rough 0.35 | Anim_Impact_ArrowTip |
| Mat_Fletching | textures/Mat_Fletching.png | (0.72, 0.10, 0.08) / #DD5950 | Anim_Impact_Fletching0, Anim_Impact_Fletching2 |
| Mat_FletchingWhite | textures/Mat_FletchingWhite.png | (0.92, 0.90, 0.85) / #F6F3ED | Anim_Impact_Fletching1 |
| tex_ground_dust | textures/tex_ground_dust.png | unchanged from v1 | Anim_Rise_DustA, Anim_Rise_DustB |

Same geometry/animation as v1: 18 frames @60fps, origin = impact point,
1.80 m unit scale, stuck arrow 1.0 m, dust fade f1 0 / f5 1 / f14 0.5 / f18 0.
LOD0 13 parts / LOD1 10 / LOD2 6. Fletching quads now double-sided.
Texture paths in FBX are relative (textures/...). No .mat files.
Other five unit impact effects unchanged (reported fine in 194128).
