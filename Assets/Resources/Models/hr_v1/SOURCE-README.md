# Arabian horse for Tower Kingdom, Unity Built-in pipeline

Source: Grab3D, Arabian Horse (rigged variant), https://grab3d.com/models/animals/arabian-horse/
Licence: CC0 1.0 Universal (public domain). Commercial use allowed, no attribution required,
no credit line has to go anywhere in the game. A source link in a readme is courtesy only.

Files
- arabian-horse-30k.fbx   the horse, decimated, skinned, 5 animation takes
- arabian-horse-30k.fbm/  the base colour and normal maps the FBX points at (Blender wrote these)
- textures/               the same maps plus the Unity packed map, see Materials below
- renders/                Cycles renders of this exact file after decimation

Numbers measured from the delivered FBX, re-imported
- 29,990 triangles
- 53 bones, 53 vertex groups, weights intact after decimation
- 1 mesh, 1 material, 3 textures at 2048x2048
- takes: idle (49 frames), walk (17), run (10), canter (16), jump (16) at 24 fps
- size 0.91 x 2.62 x 2.14 m, hooves at 0 on the ground plane

What was done to it
1. The published rigged GLB is 300,000 triangles with 193,095 vertices. That is a render mesh,
   not a unit. It also carried a stray 42-vertex icosphere node, which is removed.
2. Weld: remove doubles at 1.5 mm. This drops the count to 140,198 vertices and closes the
   overlapping shells that made the surface tear open when it was simply decimated.
3. Decimate (collapse, triangulate) to 30,000 triangles. Without the weld step the same target
   left visible slits and holes across the barrel and through the mane.
4. Smooth shading, then export to FBX with the armature, the skin weights and every action as a take.

Unity import settings that matter
- Model tab: Scale Factor 1, Convert Units on (the file is in metres), Rig = Generic,
  Animation Type = Generic, Avatar Definition = Create From This Model.
- Animation tab: the five takes come in as one clip each. Loop Time on idle, walk, run, canter.
  Jump is not looping.
- No root motion is baked in; the clips are in place, which is what Battle.cs expects.
- Materials tab: Import Materials via Standard. The importer brings Material_0 in on the Standard
  shader with the base colour and normal already assigned.
- Then, on that material: assign textures/grab_metallic_smoothness.png to the Metallic slot.
  It is packed the way the Standard shader wants it, R = metallic, A = smoothness, made from the
  source metallic-roughness map (B channel into R, 1 minus G into A). Without it the horse reads
  flat and slightly plastic, because the Standard shader has no separate roughness slot.

Performance note for the APK
- 30,000 triangles is the LOD0 number. One cavalry figure at 30k is roughly four times the block
  horse it replaces. If a battle puts several cavalry on screen, decimate a second copy to about
  8,000 triangles and set it as LOD1 in the importer, or reuse this file with a lower ratio.
  The renders show 30k still holds its silhouette; 8k is where the mane starts to collapse into
  flat cards, so keep LOD1 at gameplay distance only.

What is missing and has to be authored, not faked
- Death: neither this horse nor the vinish.dev one has a death animation. The rig can be posed
  into a fall, or Battle.cs can keep doing what it does now (play the last clip and drop the
  model), but there is no authored death clip in the file.
- Saddle and tack: the Arabian is bare. No saddle, bridle, reins, barding or caparison.
- Rider socket: there is no dedicated saddle socket bone. The rider would parent to spine_04 or
  chest, which exist in the 53-bone rig, and would need its own seat offset.
- A warhorse look: this is a light dapple-grey Arabian. It is not an armoured destrier. If the
  cavalry unit is meant to read as heavy cavalry, that is a recolour and tack problem, not a
  mesh problem.

Honest quality read
- At gameplay distance in the isometric view it reads as a real horse: muscle in the shoulder and
  haunch, a full tail, sculpted mane locks, four hooves with a proper sole.
- In a close-up review render next to a realistic human it does not hold: the head is soft, the
  jaw and cheekbone have no definition, the eye is a smooth socket with a dark disc, the ears are
  small, and the mane locks are thick tubes with hard edges. The face is the tell.
- It is clearly better than the vinish.dev war horse, whose legs are smooth tubes with no tendon
  or knee definition and whose hooves are stubs. See renders/runner-up-vinish-*.png.

Runner-up, not delivered as the pick
- vinish.dev "War Horse", https://vinish.dev/free-3d-models/horses
- Licence CC BY 4.0, which requires this exact credit line wherever the game credits are:
  "War Horse" by vinish.dev (https://vinish.dev/free-3d-models/), CC BY 4.0
  (that string is also stored in the GLB's own copyright field)
- 116,487 triangles, 32 bones, 6 clips (Idle, Walk, Trot, Gallop, Graze, Rear), 13 materials,
  saddle, bridle, caparison and plate already modelled. Decimated to 30,000 it holds together
  with no visible damage. It loses on anatomy, and its licence is a claim on a personal blog
  rather than a documented release.
