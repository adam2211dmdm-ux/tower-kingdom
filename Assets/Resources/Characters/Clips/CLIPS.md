# Single-motion clips, 28 Dec 2026

Every file: one motion, FBX Binary (.fbx), **Without Skin**, 30 fps, Keyframe Reduction none.
Verified on every file: zero geometry nodes, one animation stack.

## Soldier — Castle Guard 01
| File | Mixamo motion | Pack it came from |
|---|---|---|
| soldier_idle.fbx | Sword And Shield Idle (the "Sword Play Idle" variant) | Pro Sword and Shield Pack |
| soldier_walk.fbx | Sword And Shield Walk | Pro Sword and Shield Pack |
| soldier_run.fbx | Sword And Shield Run | Pro Sword and Shield Pack |
| soldier_attack.fbx | Sword And Shield Slash | Pro Sword and Shield Pack |
| soldier_hit.fbx | Sword And Shield Impact | Pro Sword and Shield Pack |
| soldier_death.fbx | Sword And Shield Death | Pro Sword and Shield Pack |

## Archer — Erika Archer With Bow/Arrow
| File | Mixamo motion | Pack |
|---|---|---|
| archer_idle.fbx | Standing Idle 01 | Pro Longbow Pack |
| archer_walk.fbx | Standing Walk Forward | Pro Longbow Pack |
| archer_run.fbx | Standing Run Forward | Pro Longbow Pack |
| archer_shoot.fbx | Standing Draw Arrow | Pro Longbow Pack |
| archer_death.fbx | Standing Death Forward 01 | Pro Longbow Pack |

## Brute — Warrok W Kurniawan
| File | Mixamo motion | Pack |
|---|---|---|
| brute_idle.fbx | Mutant Idle | Creature Pack |
| brute_walk.fbx | Mutant Walking | Creature Pack |
| brute_run.fbx | Mutant Run | Creature Pack |
| brute_attack.fbx | Standing Melee Attack Downward (two-handed club swing) | Pro Melee Axe Pack |
| brute_death.fbx | Mutant Dying | Creature Pack |

## Worker / civilian — Peasant Man
| File | Mixamo motion | Pack |
|---|---|---|
| worker_idle.fbx | Idle (unarmed) | Locomotion Pack |
| worker_walk.fbx | Walking | Locomotion Pack |
| worker_run.fbx | Running | Locomotion Pack |
| worker_work.fbx | Dig And Plant Seeds | Farming Pack |
| worker_death.fbx | Standing Death Backward 01 | Pro Longbow Pack |

## Substitutions, and why

1. **Brute locomotion.** Mixamo has "Orc Idle" and "Orc Walk" as single motions, but they sit in no pack, and a single-motion export needs the motion's model id, which only the pack route exposes. So the brute uses the Creature set (Mutant Idle / Walking / Run / Dying): a heavy, hunched creature gait that suits a brute better than the human locomotion set anyway. If the orc-specific walk is wanted, it has to be pulled by hand from the site.
2. **Brute attack.** "Standing Melee Attack Downward" from Pro Melee Axe Pack — a two-handed overhead swing, which reads as a club. A "Mutant Punch" also exists if a punch is preferred.
3. **Worker work loop.** "Dig And Plant Seeds" is the only farming motion that reads as labour in a loop. The pack has no chop and no pickaxe.
4. **Worker death.** "Standing Death Backward 01", so it is not the same clip as the archer's.
5. **Soldier idle.** Mixamo carries four motions named "Sword And Shield Idle"; the one used is the plain standing sword-and-shield idle.

## Import note

These are humanoid Mixamo clips. In Unity the character's rig must be set to Humanoid (or use the clip's own avatar) for them to drive the body.
