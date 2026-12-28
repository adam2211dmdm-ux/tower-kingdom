# Mixamo animation clips

Twenty-one single-motion clips, imported Humanoid so one motion drives any of the four
characters. They are named `<role>_<state>.fbx` and the state set loads them by that name -
drop a replacement in with the same name and nothing else changes. `CLIPS.md` is the manifest
the clips came with: the Mixamo motion behind each file, the pack it came from, and the
substitutions.

| role | character it drives | clips |
|------|--------------------|-------|
| `soldier_` | Castle_Guard_01, and Paladin_J_Nordstrom (heavy knight) | idle, walk, run, attack, hit, death |
| `archer_` | Erika archer (no character installed yet) | idle, walk, run, shoot, death |
| `brute_` | Warrok_W_Kurniawan | idle, walk, run, attack, hit, death |
| `worker_` | Peasant_Man | idle, walk, run, work, chop, death |

## Known gaps, on purpose

- `soldier_hit` is the flinch for the soldier, the Paladin and the worker. The brute has its
  own, `brute_hit` (Standing React Large From Front), a full-body reaction that suits Warrok
  better than a sword-and-shield impact.
- `worker_work` is Mixamo's **Dig And Plant Seeds**, played at its authored speed.
- `worker_chop` is **not a chop**. It is Standing Melee Attack Downward from the axe pack - the
  same motion as `brute_attack`, one clip driving two bodies. Mixamo has no chopping and no
  mining motion at all: 476 motion names across all 38 packs were searched for chop, wood,
  lumber, mine, pickaxe, pick, hammer, anvil, smith, saw, shovel, hoe, axe, craft, work and
  build, and the only hit was the letters "mine" inside "examine". The swing therefore
  connects with nothing: the contact has to be carried by placing the worker at the trunk or
  the rock face and firing the hit or chip effect on the swing. Do not try to fix it in the
  animator, and do not speed the clip up to fake an impact.
- `brute_` locomotion is the Creature set (Mutant Idle / Walking / Run / Dying): a heavy
  hunched gait, chosen because the orc-specific walk is not reachable as a single motion.
- The Paladin and the Castle Guard share `soldier_`, so they move identically. Armour and team
  colour carry the difference for now. If the hero reads as the soldier in a better suit, the
  answer is a heavier clip set for the Paladin later, not a different model and not a faked
  pose.

## When a clip is missing

The state is skipped and the reason is logged once (`[TKMX] no clip for state=move`). The
character still stands and renders. Nothing falls back to a code-authored pose: the motion in
this project is motion capture, never transforms.
