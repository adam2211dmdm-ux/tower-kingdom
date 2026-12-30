# Arabian horse + tack — Echo (193300)

## Answers
1. Blanket = team colour. Material renamed to `Mat_Team_cloth` in every FBX (verified in FBX strings).
   Light team: red blanket. Dark team: blue blanket. Tint/replace that one material per team.
2. Dark-side version included: `dark/` — charcoal-black coat texture `rig_basecolor_dark.jpg`
   (derived from the original basecolor, same UVs) + blue `Mat_Team_cloth`.
   Light version in `light/` — original grey coat + red blanket.
3. LOD switch distances (camera distance to horse):
   - LOD0: 0–20 m (horse 29,990 tris + tack 11,572)
   - LOD1: 20–45 m (horse 7,999 + tack 6,344)
   - LOD2: 45 m+ (horse 2,999 + tack 3,456)
   Real gameplay camera is 67.86 m away, so LOD2 is what shows in game; at that distance
   the horse is ~15 px tall in a 750 px frame (see renders/horse_lod2_gameplay.png + crop),
   mane/tail faceting is not readable. No alpha cards needed.
4. Thin line under the blanket = gold trim tube (`Tack_BlanketTrim_L/R`, `Mat_TackTrim`),
   not a broken edge. It read greenish because the trim was metallic; now warm gold,
   metallic 0.05 — see renders/horse_light_saddle.png.

## Contents
- light/arabian-horse-light_LOD0/1/2.fbx (+ .fbm textures)
- dark/arabian-horse-dark_LOD0/1/2.fbx (+ .fbm textures)
- textures/ rig_basecolor.jpg, rig_basecolor_dark.jpg, rig_normal.jpg
- renders/ light side+saddle, dark side+saddle, LOD2 gameplay + crop
- 53 bones, animations: idle, walk, run, canter, jump (takes in each FBX)
- Tack (26 objects, skinned): saddle seat/pommel/cantle/flaps/knee rolls, blanket+trim,
  girth, stirrup leathers+irons, bridle (headstall/browband/cheekpieces/noseband/
  throatlash/bit rings+bar), reins bit->pommel.
- Materials: Material_0 (horse), Mat_Team_cloth (blanket), Mat_TackLeather,
  Mat_TackLeatherDark, Mat_TackTrim, Mat_TackMetal.
