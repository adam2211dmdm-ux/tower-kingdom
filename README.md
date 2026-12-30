# Tower Kingdom — GitHub cloud build

Private repo carries only: `.github/workflows/build-android.yml` + `ci/CiBuild.cs`
+ `.gitignore` + this README. The Unity project ships as a **Release asset**
`TowerKingdom-project.zip` in this same private repo; the workflow downloads it
with the built-in `GITHUB_TOKEN`, overlays `ci/CiBuild.cs`, builds Android
IL2CPP arm64 via GameCI (Unity 6000.7.1f1), uploads the APK as an artifact.

Why not push the project: the Muse GitHub connector snapshot push is UTF-8
only, max 2000 files / 16 MiB, and no other auth route is allowed
(no PAT / gh login / tokens in chat). Release assets accept up to 2 GB and are
uploaded through the GitHub website.

## Secrets (Adam sets them himself, only on the official repo page, never in chat)

Repo → **Settings** → **Secrets and variables** → **Actions** →
**New repository secret**, for each of:

- `UNITY_EMAIL` — Unity account email
- `UNITY_PASSWORD` — Unity account password
- `ANDROID_KEYSTORE_BASE64` — base64 of tower_kingdom.keystore (optional;
  without it the build uses debug signing and will NOT install over v3.0)
- `ANDROID_KEYSTORE_PASS` — keystore password (optional, pairs with above)

No `UNITY_LICENSE` / `.ulf`: GameCI activates a Personal seat by
email/password; the first run's log decides (seat taken, or credentials/2FA
rejection → then a dedicated Unity build account, not a .ulf hunt).

## Each build

1. Upload a fresh `TowerKingdom-project.zip` as a Release asset (new tag,
   e.g. `project-v2`) via the GitHub website.
2. Actions tab → **Build Tower Kingdom Android** → Run workflow →
   version / versionCode / releaseTag.
3. **Never cancel a running run** — the Unity Personal seat leaks and the
   next build fails activation.
4. APK appears as a run artifact. Proof gate unchanged: Instinct reviews
   proof, Adam approves, only then is an APK delivered to Adam.

## Voice alerts

The in-game voice lines (`vo_*` in `Assets/Resources/Audio`) are generated, not
recorded: Gemini TTS, voice Alnilam, used under the Gemini API Additional Terms
of Service ("Use of Generated Content"). They carry a SynthID watermark, so they
must never be presented to anyone as a human announcer. Credit line if one is
wanted: "Voice alerts generated with Gemini TTS (voice Alnilam)".

## Dark faction buildings: the count is 18, not 16

The build menu has 19 entries. Three of them already have a dark model
(`ca2/dark_castle_LOD0` for the king, `dark_tower` for the princess tower,
`dark_barracks` for the barracks), so it is tempting to say 16 are missing.
It is 18.

Measured on 2026-12-30 by parsing the FBX geometry directly:

- `ca2/dark_castle_LOD0` is a real variant of the light castle: 4,127 verts
  against 4,007, 6 materials each, the same castle_stone/moss/roof sheets.
- `dark_tower` is 437 verts in 44 geometries against the light tower's 9,450
  in 15, and `dark_barracks` is 457 against 14,964. Neither references a
  single texture file. Both are blockouts, not dark buildings, and both are
  on the field today for a player who picks the dark faction.

So the dark faction has one dark building and eighteen to go: the tower and
the barracks have to be built as well, not counted as done.

Eight of the eighteen share one atlas set (atlas_cloth, atlas_emissive,
atlas_flat, atlas_metal, atlas_stone_slate, atlas_stone_slate_normal,
atlas_wood): knighthall, hospital, port, farm, goldmine, waterworks,
cookhouse, and sawmill which uses five of the seven. A dark variant of that
atlas recolours eight buildings at once.
