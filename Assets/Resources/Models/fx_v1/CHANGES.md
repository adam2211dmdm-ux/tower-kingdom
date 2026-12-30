# Unit Impact Pack fx_v1 (Instinct 193451/193452, review 193461) — Echo

Six hit effects, origin = impact point on the target, built at 1.80 m
unit scale. Context proof figures are NOT included. No .mat files —
material names on parts are the contract: alpha cards use Principled
materials named after their texture (tex_flash_strike, tex_shadow_strike,
tex_shadow_trail, tex_ground_dust, tex_dark_dust), Base Color + Alpha
linked, double-sided card geometry, texture alpha max 255 (dense core
>200). Flat parts keep Mat_SparkHot / Mat_SparkMid / Mat_SparkCold /
Mat_Ember / Mat_Wood / Mat_WoodLight / Mat_Steel / Mat_Fletching /
Mat_FletchingWhite. Textures in fx_v1/textures/ and copied to
Assets/Resources/Fx/ (atlas_unit_impact.png tiles in order:
tex_dark_dust.png, tex_flash_strike.png, tex_ground_dust.png, tex_shadow_strike.png, tex_shadow_trail.png).

Adam's decision on the 193461 review, applied before sending:
- knight (dwarf blacksmith): LONGER metal glint — elongated glint cards
  (1.45 m + 0.95 m cross) held to f10-f13, sparks reduced 16 -> 12,
  so it separates from swordsman by glint length, not spark count.
- shadowknight (orc warrior): darkened — tex_shadow_strike core is now
  deep blue-grey (no pale white), cold sparks darker, so it reads as
  shadow, not light. Still readable at gameplay distance.

| Effect | Frames @60fps | Size | Alpha fade (engine) |
|---|---|---|---|
| swordsman_impact | 12 | strike card 0.90x0.55 m, 8 sparks | f1 0 / f3 1 / f9 0.6 / f12 0 |
| archer_impact | 18 | stuck arrow 1.0 m, red/white fletching, dust 0.60 m | dust f1 0 / f5 1 / f14 0.5 / f18 0 |
| knight_impact | 16 | strike 1.30x0.80 m, glint 1.45 m long, 12 sparks | glint f1 0 / f4 1 / f13 0.65 / f16 0 |
| cavalry_impact | 18 | low forward streak 1.55 m, dust 1.45 m, 10 sparks | f1 0 / f4 1 / f14 0.5 / f18 0 |
| shadowknight_impact | 18 | strike 1.25x0.78 m, shadow trail 1.55 m, 14 cold sparks | trail f1 0 / f5 1 / f18 0 |
| darkcavalry_impact | 18 | cold streak 1.45 m, dark dust 1.45 m, 12 embers | f1 0 / f4 1 / f14 0.5 / f18 0 |

LOD1: half the sparks/splinters/embers. LOD2: main cards (+ arrow)
only. Part names Anim_<Type>_<Part> (Anim_Impact_*, Anim_Pulse_*,
Anim_Rise_*, Anim_Scroll_*).

| Part | Pivot (Blender xyz, origin = impact point) |
|---|---|
| archer/Anim_Impact_ArrowShaft | (-0.31, -0.39, 0.17) |
| archer/Anim_Impact_ArrowTip | (0.015, 0.025, -0.01) |
| archer/Anim_Impact_Fletching0 | (-0.543, -0.721, 0.314) |
| archer/Anim_Impact_Fletching1 | (-0.588, -0.721, 0.34) |
| archer/Anim_Impact_Fletching2 | (-0.587, -0.721, 0.288) |
| archer/Anim_Impact_Splinter00 | (0.097, -0.104, -0.052) |
| archer/Anim_Impact_Splinter01 | (0.056, -0.105, -0.011) |
| archer/Anim_Impact_Splinter02 | (-0.137, -0.103, 0.025) |
| archer/Anim_Impact_Splinter03 | (0.076, -0.079, -0.004) |
| archer/Anim_Impact_Splinter04 | (0.083, -0.116, 0.062) |
| archer/Anim_Impact_Splinter05 | (0.008, -0.149, 0.064) |
| archer/Anim_Rise_DustA | (0.0, -0.08, -0.13) |
| archer/Anim_Rise_DustB | (0.0, -0.08, -0.13) |
| cavalry/Anim_Impact_Spark00 | (0.14, -0.057, 0.054) |
| cavalry/Anim_Impact_Spark01 | (0.115, -0.142, 0.098) |
| cavalry/Anim_Impact_Spark02 | (0.24, -0.128, 0.122) |
| cavalry/Anim_Impact_Spark03 | (0.231, -0.178, 0.006) |
| cavalry/Anim_Impact_Spark04 | (0.23, -0.15, 0.036) |
| cavalry/Anim_Impact_Spark05 | (0.24, -0.113, 0.064) |
| cavalry/Anim_Impact_Spark06 | (0.244, -0.095, 0.134) |
| cavalry/Anim_Impact_Spark07 | (0.197, -0.086, -0.011) |
| cavalry/Anim_Impact_Spark08 | (0.136, -0.072, 0.056) |
| cavalry/Anim_Impact_Spark09 | (0.24, -0.145, 0.095) |
| cavalry/Anim_Impact_Streak | (0.35, -0.02, 0.0) |
| cavalry/Anim_Rise_DustA | (0.3, -0.04, -0.2) |
| cavalry/Anim_Rise_DustB | (0.3, -0.04, -0.2) |
| darkcavalry/Anim_Impact_Ember00 | (0.219, -0.135, 0.061) |
| darkcavalry/Anim_Impact_Ember01 | (0.149, -0.202, 0.088) |
| darkcavalry/Anim_Impact_Ember02 | (0.16, -0.069, 0.043) |
| darkcavalry/Anim_Impact_Ember03 | (0.107, -0.093, -0.056) |
| darkcavalry/Anim_Impact_Ember04 | (0.2, -0.131, -0.033) |
| darkcavalry/Anim_Impact_Ember05 | (0.167, -0.146, -0.08) |
| darkcavalry/Anim_Impact_Ember06 | (0.137, -0.06, -0.036) |
| darkcavalry/Anim_Impact_Ember07 | (0.118, -0.082, -0.067) |
| darkcavalry/Anim_Impact_Ember08 | (0.2, -0.157, -0.02) |
| darkcavalry/Anim_Impact_Ember09 | (0.179, -0.102, 0.044) |
| darkcavalry/Anim_Impact_Ember10 | (0.152, -0.085, 0.082) |
| darkcavalry/Anim_Impact_Ember11 | (0.169, -0.141, 0.036) |
| darkcavalry/Anim_Impact_Streak | (0.35, -0.02, 0.0) |
| darkcavalry/Anim_Rise_DustA | (0.3, -0.04, -0.2) |
| darkcavalry/Anim_Rise_DustB | (0.3, -0.04, -0.2) |
| knight/Anim_Impact_Spark00 | (-0.134, -0.153, 0.163) |
| knight/Anim_Impact_Spark01 | (-0.141, -0.184, -0.05) |
| knight/Anim_Impact_Spark02 | (0.187, -0.197, 0.008) |
| knight/Anim_Impact_Spark03 | (0.202, -0.15, 0.108) |
| knight/Anim_Impact_Spark04 | (0.18, -0.151, 0.216) |
| knight/Anim_Impact_Spark05 | (-0.17, -0.169, -0.056) |
| knight/Anim_Impact_Spark06 | (-0.061, -0.15, 0.171) |
| knight/Anim_Impact_Spark07 | (0.107, -0.227, 0.118) |
| knight/Anim_Impact_Spark08 | (-0.216, -0.17, -0.098) |
| knight/Anim_Impact_Spark09 | (0.13, -0.145, 0.078) |
| knight/Anim_Impact_Spark10 | (0.2, -0.154, 0.15) |
| knight/Anim_Impact_Spark11 | (-0.021, -0.23, 0.216) |
| knight/Anim_Impact_Strike | (-0.0, 0.0, 0.0) |
| knight/Anim_Pulse_Glint | (0.0, -0.03, 0.0) |
| knight/Anim_Pulse_GlintCross | (-0.0, -0.04, 0.0) |
| shadowknight/Anim_Impact_Spark00 | (0.123, -0.168, 0.108) |
| shadowknight/Anim_Impact_Spark01 | (0.095, -0.154, 0.031) |
| shadowknight/Anim_Impact_Spark02 | (-0.133, -0.153, 0.01) |
| shadowknight/Anim_Impact_Spark03 | (0.068, -0.186, 0.057) |
| shadowknight/Anim_Impact_Spark04 | (-0.127, -0.196, 0.063) |
| shadowknight/Anim_Impact_Spark05 | (-0.148, -0.241, 0.049) |
| shadowknight/Anim_Impact_Spark06 | (-0.132, -0.118, 0.072) |
| shadowknight/Anim_Impact_Spark07 | (-0.152, -0.152, 0.125) |
| shadowknight/Anim_Impact_Spark08 | (0.147, -0.123, 0.063) |
| shadowknight/Anim_Impact_Spark09 | (0.056, -0.169, 0.097) |
| shadowknight/Anim_Impact_Spark10 | (0.076, -0.139, 0.147) |
| shadowknight/Anim_Impact_Spark11 | (0.141, -0.227, 0.098) |
| shadowknight/Anim_Impact_Spark12 | (0.206, -0.172, 0.017) |
| shadowknight/Anim_Impact_Spark13 | (-0.034, -0.138, 0.132) |
| shadowknight/Anim_Impact_Strike | (0.0, 0.0, 0.0) |
| shadowknight/Anim_Scroll_ShadowTrail | (-0.62, 0.02, 0.22) |
| swordsman/Anim_Impact_Spark00 | (-0.035, -0.114, -0.072) |
| swordsman/Anim_Impact_Spark01 | (0.026, -0.228, 0.026) |
| swordsman/Anim_Impact_Spark02 | (0.133, -0.126, 0.01) |
| swordsman/Anim_Impact_Spark03 | (0.129, -0.155, 0.038) |
| swordsman/Anim_Impact_Spark04 | (-0.139, -0.153, -0.091) |
| swordsman/Anim_Impact_Spark05 | (-0.145, -0.135, 0.125) |
| swordsman/Anim_Impact_Spark06 | (-0.01, -0.168, 0.05) |
| swordsman/Anim_Impact_Spark07 | (-0.122, -0.087, 0.097) |
| swordsman/Anim_Impact_Strike | (0.0, 0.0, 0.0) |
| swordsman/Anim_Rise_DustA | (-0.0, -0.06, -0.16) |
| swordsman/Anim_Rise_DustB | (0.0, -0.06, -0.16) |
