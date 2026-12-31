# Building art contract - Tower Kingdom

For anyone modelling a building for this game. Everything here is what the
code actually does, not general Unity advice. Where a rule is enforced by
code, the file and function are named. Where it is only a convention that
nothing checks, it says so, because those are the ones that bite quietly.

Read section 5 first if you only read one.

---

## 1. Scale and units

**One Unity unit is one metre.** Every building in the tree is authored at
real size: the knighthall is 8.00 x 7.06 x 8.05 m, the cookhouse 9.20 x
7.95 m, the castle 34.01 x 30.08 x 28.30 m. There is no scale factor to
compensate for - a model imported at the wrong scale looks wrong in game and
nothing corrects it.

A unit soldier stands 1.8-2.0 m tall. Use that to judge a building: a
doorway should be about 2 m, a barracks about 7 m to the ridge, a castle
tower 25-30 m.

**Footprints are metres and they are enforced.** Each building kind has a
half-extent rectangle in `GameBootstrap.BuildingHalfExtents(kind, civ)`
(`GameBootstrap.cs:7357`). That rectangle is the collision box, the
path-blocking area, the placement-overlap test and the click target. The
model does not define it - the table does - so a model bigger than its
rectangle is walked through, and a model smaller leaves an invisible wall.

Current half extents (x = half width, z = half depth), light faction:

| kind | half x | half z | full footprint |
|---|---|---|---|
| king (castle) | 17.000 | 15.000 | 34.0 x 30.0 |
| knighthall | 6.090 | 3.535 | 12.2 x 7.1 |
| hospital | 5.382 | 5.672 | 10.8 x 11.3 |
| hunterhut | 5.126 | 2.958 | 10.3 x 5.9 |
| sawmill | 5.005 | 5.905 | 10.0 x 11.8 |
| forge | 4.633 | 4.043 | 9.3 x 8.1 |
| cookhouse | 4.600 | 3.975 | 9.2 x 8.0 |
| port | 4.256 | 5.314 | 8.5 x 10.6 |
| archery | 3.666 | 3.449 | 7.3 x 6.9 |
| barracks | 3.583 | 3.530 | 7.2 x 7.1 |
| archertower (tower) | 3.540 | 3.974 | 7.1 x 7.9 |
| goldstore | 2.933 | 2.766 | 5.9 x 5.5 |

Dark faction overrides three: king 17.0 x 15.0, archertower 3.073 x 3.216,
barracks 5.645 x 3.682.

**The rule that follows:** a new model must fit its rectangle, measured to
the outermost geometry including eaves, banners and the apron. If the design
needs a bigger footprint, the table changes with it - say so, and it is a
one-line change in code. Do not ship a model that assumes it.

---

## 2. Origin and pivot

The model's origin is **the centre of the footprint, at ground level, y = 0.**

- Buildings are placed at the terrain height of their footprint centre, so
  y = 0 in the file lands on the ground.
- The health bar, selection ring and progress bar are placed from the
  model's measured renderer bounds (`e.modelTopY` in `AddStructure`), not
  from a fixed height, so they follow a taller or shorter building
  correctly.

**What goes wrong if the pivot is not at the base centre:** the building
sits half-buried or floating by exactly the offset, every health bar is
offset by the same amount, and the footprint rectangle - which is centred on
the pivot - no longer matches the visible walls, so units path through one
side and stop short of the other. This is the single most common way a
building "sits wrong", and it is invisible in a viewer and obvious in game.

---

## 3. Rotation

The model is placed with a yaw around Y; the pivot is rotated, the geometry
is not re-centred.

**Convention, not enforced:** every building in the tree is authored facing
the same way - the entrance toward the side the default camera looks from -
so at the default yaw the player sees the front of every building. Nothing
in code checks this. A model authored facing the other way appears
backwards in game and in its build card, and no error is raised.

The one exception that IS in code: the wall piece swaps its footprint when
its yaw is between 45 and 135 degrees (`GameBootstrap.cs:2838`), so a wall
model must be symmetric enough to survive being turned a quarter turn.

---

## 4. LODs

**Up to three levels, named by suffix on the file:** `<name>_LOD0`,
`<name>_LOD1`, `<name>_LOD2`. `Models.Spawn` looks for LOD1 and LOD2 beside
the LOD0 file (`Models.cs:410-425`) and builds the LOD group from whatever
it finds.

- If **LOD1 is missing**, the code generates LODs by decimation instead.
  That works, and it is not as good as authored ones.
- If the model's bounding span is **under 3 m**, no LODs are used at all -
  copies cost more than they save. The wall piece is in this class.
- LOD files must sit in the same folder as LOD0 and share its stem. A name
  that does not match is not an error; it is simply never loaded.

Today twelve of the buildings ship three levels and four ship one:
knighthall, farm, waterworks and cookhouse have a single mesh.

**Budget:** LOD0 in the tree runs 7,764 to 22,418 triangles (measured on
every building). That is the range to aim at, not a limit. The wall is 840.

---

## 5. Material naming - read this one

This is the rule that decides whether your textures appear at all.

The code does not read a material's texture from the FBX. It looks for a
**texture file named after the material**, inside the model's own folder or
its `textures/` subfolder, and assigns it at load time
(`Models.TemporaryTextureBinding`, `Models.cs:700+`). The match is on the
normalised name: lower case, **letters only - digits and punctuation are
dropped** (`Models.NormName`, `Models.cs:725`).

So:

- Material `StoneWall` → texture file `StoneWall.png` (or `.jpg`). Case does
  not matter.
- Material `ShingleA` → `ShingleA.png`. The `A` survives, the name matches.
- Material `IronPlate2` → normalises to `ironplate`, and **`IronPlate2.png`
  and `IronPlate.png` both normalise to the same thing**. Two materials
  whose names differ only by a number will fight over one texture. Do not
  number materials; name them.

**What happens when a name is wrong:** the material stays untextured. The
building draws with a flat colour where that part should be stone or wood,
and the log carries one line naming the model, the material and the missing
file. Nothing crashes, nothing falls back to another texture, and on a phone
at gameplay zoom it reads as "that building looks cheap" rather than "that
texture is missing".

This is why the first impact pack landed without a round of fixes and the
body sheets did not: the pack's texture files were named after its
materials, exactly.

---

## 6. Textures

- **Location:** inside the model's own folder, or a `textures/`
  subfolder of it. Not in a shared folder elsewhere in the project - the
  loader only searches the model's folder and one level below.
- **Sizes in the tree today:** 512 x 512 for props and detail, 1024 x 1024
  for ground-scale surfaces. Stay at or under 1024 unless there is a reason;
  this ships to phones.
- **Format:** PNG. The tree also carries a few JPGs; either works.
- **Budget per building:** the atlas-sharing buildings use 6-8 textures for
  the whole building because they share one atlas set. The heavy ones run
  25-39 (forge 39, hunterhut 26, meatstore 25). A new building should aim at
  the atlas end, not the forge end.
- **Sharing is the cheapest win available:** eight buildings already draw
  from one atlas set (`atlas_cloth`, `atlas_emissive`, `atlas_flat`,
  `atlas_metal`, `atlas_stone_slate`, `atlas_stone_slate_normal`,
  `atlas_wood`). A new building that draws from an existing atlas costs one
  model, not a texture set.

---

## 7. Files and folders

```
Assets/Resources/Models/<pack>/<name>_LOD0.fbx
Assets/Resources/Models/<pack>/<name>_LOD1.fbx
Assets/Resources/Models/<pack>/<name>_LOD2.fbx
Assets/Resources/Models/<pack>/textures/*.png
```

- One folder per pack, named with a short code and a version: `fg_v11`,
  `kh_v5`, `ar_v4`, `gm_v7`. A new version is a new folder; the old one
  stays until the code points at the new one.
- The file stem must carry the `_LOD0` suffix. A bare folder name loads
  nothing and the entity falls back to its own label - that has happened to
  the forge and the port already.
- The path the game asks for is registered in `Models.Building(kind, team,
  civ)` (`Models.cs:878`). That is the one line that decides which file a
  building uses; a new pack is a change there, not a guess.

---

## 8. Things the code does that a modeller will not expect

- **Per-team recolour.** Some buildings are one model for both sides and the
  team colour is swapped at runtime: the barracks' red cloth and banner take
  the blue sheets on the player's side (`BlueBanner`, `RecolourPreviewModel`
  in GameBootstrap). If your model carries team colour, it must live in a
  material whose name contains `team` or `banner` for that swap to find it.
- **A banner is added by code** on the wall and the hospital
  (`Models.TeamMark`) - do not model one there, you will get two.
- **The card render is a live 3D render** for any kind without an icon file,
  so your model is also the card art until a painted icon exists.
- **Nothing auto-scales a building.** `BuildingScale` exists for a couple of
  special cases, but a building is placed at the scale it was authored.
- **Materials are imported External/Standard** (`BuildScript.ConfigureImporters`),
  so an embedded material in the FBX is not what ships; the loader's
  name-matched texture is. Model your materials as if they will be empty.
- **The wall has no texture at all.** It is six material colours, changed in
  code. A wall model that needs a texture is a different job.

---

## The short version

Metres. Origin at the base centre, y = 0. Fit the footprint in the table.
Facing the default camera side. Name every texture exactly after its
material, letters and digits, and never two materials differing only by a
number. One folder per pack, `_LOD0` on the stem, LOD1 and LOD2 beside it.
Aim at the atlas end of the texture budget.
