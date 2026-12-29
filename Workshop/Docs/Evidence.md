# Tyranid model evidence

The current library has 18 base actors, two equipment files and 7 completed building meshes. The 19 animated files contain 580 clips. A separate Hive Tyrant part file supplies 17 meshes in eight scenes. Each model has a single supplied mesh resolution. This edition adds no synthetic detail levels.

## Independent playback

The portable C# reader evaluated 122,818 stored key times and 170 recorded surface sites. The largest rigid registration error was 3.208e-06 in the model's own units. The original offline conversion reviews sampled 245,055 poses in total, including intermediate times. The two counts describe different sample schedules. Run the [playback check](Build.md) to repeat the portable measurement.

| Animated file | Scale | Joints | Vertices | Triangles | Clips | Key times | Surface sites | Earlier poses |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Spinegaunt | 1 | 51 | 1,913 | 1,912 | 50 | 3,388 | 3 | 6,726 |
| RipperSwarm | 1 | 135 | 4,344 | 4,740 | 26 | 1,927 | 3 | 3,828 |
| TermagantUA | 1 | 59 | 1,355 | 1,593 | 40 | 2,472 | 2 | 4,904 |
| HormagauntUA | 1 | 49 | 1,263 | 1,842 | 50 | 3,292 | 3 | 6,534 |
| BroodlordCommander | 1.125 | 56 | 3,680 | 4,881 | 24 | 830 | 5 | 1,636 |
| SporeCluster | 1 | 15 | 3,736 | 1,246 | 4 | 364 | 3 | 724 |
| Warrior | 1 | 134 | 2,239 | 3,211 | 71 | 4,753 | 10 | 9,435 |
| Carnifex | 0.8 | 113 | 3,689 | 6,002 | 16 | 1,174 | 10 | 2,331 |
| Genestealer | 0.8 | 56 | 3,001 | 3,112 | 28 | 8,288 | 12 | 16,548 |
| Lictor | 1 | 68 | 2,823 | 5,270 | 32 | 6,725 | 11 | 13,418 |
| HiveTyrant | 0.7 | 140 | 3,447 | 3,830 | 34 | 11,507 | 12 | 22,980 |
| TyrantGuard | 1 | 38 | 5,551 | 4,036 | 21 | 7,333 | 16 | 14,645 |
| Ravener | 1 | 46 | 2,754 | 3,630 | 47 | 20,699 | 12 | 41,351 |
| Zoanthrope | 1 | 50 | 3,163 | 4,036 | 17 | 3,679 | 12 | 7,341 |
| Gargoyle | 1 | 47 | 1,756 | 1,314 | 12 | 5,269 | 12 | 10,526 |
| Biovore | 1 | 42 | 1,828 | 2,395 | 33 | 13,642 | 12 | 27,251 |
| ScreamerKiller | 0.65 | 113 | 3,689 | 6,002 | 7 | 2,337 | 10 | 4,667 |
| LictorAlpha | 1 | 58 | 6,463 | 4,771 | 34 | 21,328 | 12 | 42,622 |
| WarriorVenomCannon | 1 | 134 | 2,124 | 3,091 | 34 | 3,811 | 10 | 7,588 |

The [control data](../Source/Data/Surfaces.json) records the actual cameras and measurement poses. The Gargoyle reference is 0.10666667 seconds into Move. The remaining controls use the start of Idle0. Three mirrored Gargoyle wing sites use reverse views. The opening four actors use stored 25-point grids. The reader recasts each point and tracks it without assuming a rigid joint. Other actors use nine samples per selected triangle and the recorded joint transform. The earlier measurements also retained full 81-point grids and 256 edge samples for these sites.

Each Unit.json records the local source axes. On the GLB actors the X reflection changes handedness, and reversed triangle winding keeps the face orientation. Unit scale and display lift are separate from the skin. An absent lift is unspecified. Hovering units retain the vertical movement in their clips. A new ground fit must allow for tails and claws crossing the origin.

## Completed buildings

| Model | Vertices | Triangles | Low Y | High Y | Vertices below zero |
| --- | ---: | ---: | ---: | ---: | ---: |
| HiveSpire | 989 | 1,618 | -3.3526 | 9.0706 | 116 |
| GauntHive | 3,872 | 5,048 | -0.1755 | 4.7845 | 947 |
| ReclamationPool | 1,574 | 2,480 | -0.7793 | 4.6589 | 487 |
| GestationPod | 3,161 | 5,549 | -0.6964 | 3.7223 | 366 |
| WarriorHive | 2,102 | 3,699 | -0.5034 | 4.8230 | 436 |
| CarnifexHive | 2,803 | 4,033 | -2.0332 | 6.4312 | 901 |
| BioManipulator | 2,586 | 4,024 | -0.6865 | 9.2889 | 520 |

Building.json retains construction information and completion visibility separately. Complete.mkmesh represents the finished form. Do not infer a playable construction animation from static geometry. Signed elevations retain foundation depth and the material slots preserve their texture names.

## Scope of the conversion

The [source identities](../Source/Data/Provenance.json) record the active archive member names and SHA-256 values. They are identifiers for independently supplied files. The original archives are excluded. The converted Library.json names each model and its record, including animations, source cues and material dependencies. GLB geometry, joint and animation payloads were compared byte for byte with the reviewed conversions. Only provenance metadata and the relative Hive Tyrant equipment paint link changed. The paid Warrior variant retains its own clip order.

A controller may refer to an unavailable event marker, a conditional layer or an action sharing another clip. Preserve these distinctions. The visibility and firing events recorded here describe the source. They have no automatic authority to emit a projectile, play media, grant an upgrade, or detach a member. The model review measures geometry and playback offline. It does not establish live game behavior, audio, collision or terrain clearance.

See [source mechanics](Mechanics.md) and [author credits and terms](Credits.md).
