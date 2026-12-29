# Tyranids · AI Apocalypse

Gaunt broods, Synapse creatures and living artillery for Dawn of War IV, drawn from the Ultimate Apocalypse 18955a hotfix 2 roster.

**[Model workshop ZIP](https://github.com/egitodotnet1/dow4-aia-tyranids/releases/download/v0.1.0-council.6/AIA-Tyranids-Workshop-0.1.0-council.6.zip) · [Paired runtime ZIP](https://github.com/egitodotnet1/dow4-aia-tyranids/releases/download/v0.1.0-council.6/AIA-Council-0.1.0-council.6.zip)** · [Release files and checksums](https://github.com/egitodotnet1/dow4-aia-tyranids/releases/tag/v0.1.0-council.6)

[AI Apocalypse](https://github.com/egitodotnet1/dow4-ai-apocalypse) · [Companion faction · Eldar](https://github.com/egitodotnet1/dow4-aia-eldar) · [Credits](CREDITS.md) · [Build guide](Workshop/Docs/Build.md)

## Trygon and Tervigon

[View the two conversions](https://github.com/egitodotnet1/dow4-ai-apocalypse/tree/reserve-0.1.0/Workshop/Reserve/) or [download the shared four-model viewer](https://github.com/egitodotnet1/dow4-ai-apocalypse/releases/download/reserve-0.1.0/AIA-Workshop-Reserve-01.zip). The reserve adds 95 skeletal clips for this faction. Extract the ZIP outside the game and open `Workshop/Reserve/Review.html`. Use the [Trygon files](https://github.com/egitodotnet1/dow4-ai-apocalypse/tree/reserve-0.1.0/Workshop/Reserve/tyranids_trygon) or the [Tervigon files](https://github.com/egitodotnet1/dow4-ai-apocalypse/tree/reserve-0.1.0/Workshop/Reserve/tyranids_carnifex_tervigon) for individual GLBs and textures.

The reserve is an offline art preview. It leaves the .6 unit list and recruitment unchanged.

## What’s ready in .6

The workshop includes 20 GLBs, including 18 base actors and two equipment files, 580 named clips and seven finished building meshes. The [roster table](docs/roster.tsv) covers **28 squads and 18 buildings**. Open `index.html` after extraction for a searchable comparison of prices, producers, prerequisites, portraits and renders.

The paired development preview includes **14 Tyranids squad definitions**, four with recruitment entries, and two building visual overrides. The four listed squads are **Hormagaunt**, **Ripper Swarm**, **Spinegaunt**, **Termagant**. Host templates still supply parts of the economy, movement and combat. Offline checks cover the converted data and playback. In-game appearance, balance and orders remain unverified.

| If you want to… | Start here |
| --- | --- |
| Inspect or edit models | [Download the workshop](https://github.com/egitodotnet1/dow4-aia-tyranids/releases/download/v0.1.0-council.6/AIA-Tyranids-Workshop-0.1.0-council.6.zip) and extract it. Keep `Workshop/Models` together with `Workshop/Source` and `Workshop/Docs`. |
| Review costs and prerequisites | Browse [squads and entities](pack/units.json), [buildings](pack/buildings.json), [research](pack/research.json) or [abilities](pack/abilities.json). |
| Try the preview | Read the [dependency, installation and removal guide](docs/preview.md). Both factions use the same [paired download](https://github.com/egitodotnet1/dow4-aia-tyranids/releases/download/v0.1.0-council.6/AIA-Council-0.1.0-council.6.zip). |
| Reproduce the checks | Follow the [workshop guide](Workshop/Docs/Build.md) and [C# playback instructions](docs/preview.md#run-the-checks-without-launching-the-game). |

The library also contains Lictor Alpha and Screamer Killer. They are available for model work. Their rows are still in the source stage of the integrated preview. The Hive Tyrant equipment GLB needs the adjacent albedo file.

## Commanders

| | | |
| :---: | :---: | :---: |
| [![Vectori Broodlord](docs/units/BroodlordCommander.png)](docs/units/BroodlordCommander.png)<br>**Vectori Broodlord**<br>Definition only · 24 clips | [![Hive Tyrant](docs/units/HiveTyrant.png)](docs/units/HiveTyrant.png)<br>**Hive Tyrant**<br>Definition only · 34 clips |  |

## Units

| | | |
| :---: | :---: | :---: |
| [![Hormagaunt](docs/units/HormagauntUA.png)](docs/units/HormagauntUA.png)<br>**Hormagaunt**<br>Training entry · 50 clips | [![Ripper Swarm](docs/units/RipperSwarm.png)](docs/units/RipperSwarm.png)<br>**Ripper Swarm**<br>Training entry · 26 clips | [![Spinegaunt](docs/units/Spinegaunt.png)](docs/units/Spinegaunt.png)<br>**Spinegaunt**<br>Training entry · 50 clips |
| [![Termagant](docs/units/TermagantUA.png)](docs/units/TermagantUA.png)<br>**Termagant**<br>Training entry · 40 clips | [![Carnifex](docs/units/Carnifex.png)](docs/units/Carnifex.png)<br>**Carnifex**<br>Definition only · 16 clips | [![Genestealers](docs/units/Genestealer.png)](docs/units/Genestealer.png)<br>**Genestealers**<br>Definition only · 28 clips |
| [![Lictor](docs/units/Lictor.png)](docs/units/Lictor.png)<br>**Lictor**<br>Definition only · 32 clips | [![Ravener](docs/units/Ravener.png)](docs/units/Ravener.png)<br>**Ravener**<br>Definition only · 47 clips | [![Spore Cluster](docs/units/SporeCluster.png)](docs/units/SporeCluster.png)<br>**Spore Cluster**<br>Definition only · 4 clips |
| [![Tyrant Guard](docs/units/TyrantGuard.png)](docs/units/TyrantGuard.png)<br>**Tyrant Guard**<br>Definition only · 21 clips | [![Warrior](docs/units/Warrior.png)](docs/units/Warrior.png)<br>**Warrior**<br>Definition only · 71 clips | [![Zoanthrope](docs/units/Zoanthrope.png)](docs/units/Zoanthrope.png)<br>**Zoanthrope**<br>Definition only · 17 clips |
| [![Biovores](docs/units/Biovore.png)](docs/units/Biovore.png)<br>**Biovores**<br>Model review · 33 clips | [![Gargoyles](docs/units/Gargoyle.png)](docs/units/Gargoyle.png)<br>**Gargoyles**<br>Model review · 12 clips |  |

## Buildings

| | | |
| :---: | :---: | :---: |
| [![Gaunt Hive](docs/buildings/gaunt_hive.png)](docs/buildings/gaunt_hive.png)<br>**Gaunt Hive**<br>Building visual | [![Hive Spire](docs/buildings/hq.png)](docs/buildings/hq.png)<br>**Hive Spire**<br>Building visual | [![Brood Hive](docs/buildings/warrior_hive.png)](docs/buildings/warrior_hive.png)<br>**Brood Hive**<br>Model review |
| [![Carnifex Chamber](docs/buildings/carnifex_hive.png)](docs/buildings/carnifex_hive.png)<br>**Carnifex Chamber**<br>Model review | [![Gestation Pod](docs/buildings/biomorph_hive.png)](docs/buildings/biomorph_hive.png)<br>**Gestation Pod**<br>Model review | [![Manipulator Hive](docs/buildings/xeno_hive.png)](docs/buildings/xeno_hive.png)<br>**Manipulator Hive**<br>Model review |
| [![Reclamation Pool](docs/buildings/digest_pool.png)](docs/buildings/digest_pool.png)<br>**Reclamation Pool**<br>Model review |  |  |

These are offline renders from the AIA model tools. **Training entry** means the pack lists a producer. **Definition only** means the pack contains a squad outside the training menus. **Model review** means the art is available for inspection. **Building visual** is a staged building override. The [full roster](docs/roster.tsv) also lists entries without a render.

## Folder guide

| Path | Contents |
| --- | --- |
| [pack](pack/) | [ModKit manifest](pack/aia-tyranids.modkit.json), [unit mapping](pack/mapping.json), [names](pack/names.json), [sources](pack/sources.json), [paint](pack/paint.json), [schemes](pack/schemes.json) and [voice status](pack/voices.json) |
| [pack/roster.json](pack/roster.json) | 30 entity records, 72 weapons, 105 research entries, 86 abilities and 31 add-ons |
| [Workshop/Source](Workshop/Source/) | Offline readers, validation tools and derived data |
| [Workshop/Docs](Workshop/Docs/) | [Source credits](Workshop/Docs/Credits.md), [mechanics](Workshop/Docs/Mechanics.md) and [test evidence](Workshop/Docs/Evidence.md) |
| `Workshop/Models` | GLBs, textures and dependencies in the workshop release. [Member hashes](Workshop/Inventory.json) cover the export. |
| [Runtime](Runtime/) | Source for the common renderer, [file hashes](Runtime/assets.json) and [playback report](Runtime/expected.json) |
| [docs](docs/) | [Render index](docs/shots.json), squad previews, portraits and building previews |

The `pack` directory is organized for browsing. Only the `.modkit.json` manifest uses the DoW4 ModKit operation format. The other JSON files document decisions and source data. Use the release archive for the matching runtime directory structure.

## Download from a clone

The full model library travels as a release download. GitHub’s automatic source archive contains the code, data and pictures. From the repository root with Python 3.11 or newer, the following command downloads and verifies the workshop. It extracts to a new folder.

```sh
python download.py --download AIA-Tyranids-Workshop-0.1.0-council.6.zip --extract Extracted
cd Extracted/Workshop
python -I -B Source/tyranids.py verify --roundtrip
```

To check the runtime instead, run these commands from the repository root after setting up the [.NET dependencies](docs/preview.md).

```sh
python download.py --download AIA-Council-0.1.0-council.6.zip --extract Preview
python build.py check --preview Preview
```

Run `python download.py` for the available files. Use `--verify` with `--folder` for an offline checksum check. The tool never installs the pack or starts the game.

## Credits and use

Demeisen, 2026. Keep the [source register](CREDITS.md) and [third-party notices](THIRD-PARTY-NOTICES.md) with the assets. The [project license](LICENSE) applies to original AIA contributions. The faction layout takes inspiration from narfman0’s [Death Guard](https://github.com/narfman0/dow4-death-guard) and [Thousand Sons](https://github.com/narfman0/dow4-thousand-sons) repositories.
