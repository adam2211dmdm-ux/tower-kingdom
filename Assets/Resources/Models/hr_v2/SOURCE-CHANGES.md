# CHANGES — arabian-horse-tack v2 (193317)

- Packaging only; meshes/weights/UV/anims identical to v1 (193300), re-exported with
  path_mode RELATIVE so FBX texture refs are `../textures/rig_basecolor.jpg` etc.
  Verified: no .fbm in package, Mat_Team_cloth in all 6 FBX, re-import of light LOD1
  gives 27 meshes, 53-bone armature, 5 actions, textures resolve from ../textures/.
- LOD distances: LOD0 0-20 m, LOD1 20-90 m, LOD2 90 m+ (was 20-45 / 45+).
- Pixel measurement method: Blender Cycles, LOD1 horse+tack only, film transparent
  (no ground, no shadow in the count), camera 67.86 m from horse, 48.75 m up,
  looking at (0,0,0.8), vertical FOV 52 deg. Alpha bbox of the rendered PNG:
  1000x750 frame: alpha>=1 -> x490-510, y362-385 = 21 wide x 24 tall;
  alpha>=128 -> 19x22; alpha>=250 (solid core) -> 17x14.
  800x600 frame: alpha>=1 -> 17x19; alpha>=128 -> 15x18.
  Note: with ground+shadow in frame the non-background bbox is 23x30 (shadow included).
  If the engine shows ~50 px in a 600-tall frame, engine scale/camera differs from
  these numbers by ~2.6x — worth checking import scale before install.
