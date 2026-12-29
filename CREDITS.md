# AI Apocalypse · Eldar and Tyranids

Demeisen developed the AIA conversions, integration, tools and offline checks with AI assistance. The animation workflow draws on 星辰StarrySky’s description of C# playback. AIA wrote its implementation independently.

The faction repositories follow the organization of narfman0’s [Death Guard](https://github.com/narfman0/dow4-death-guard) and [Thousand Sons](https://github.com/narfman0/dow4-thousand-sons) projects. AIA uses its own ModKit manifests. See [project terms](LICENSE) and [third-party notices](THIRD-PARTY-NOTICES.md).

The two included records identify the authors, teams and source layers for the shared preview. Exporter labels document file history and do not establish authorship on their own.

## Craftworld Eldar credits and source register

The AI Apocalypse project owner has authorized distribution of the converted assets with credit. Original rights and terms remain with their respective holders. This statement records owner authorization. It makes no claim of a written grant from each upstream rights holder or a live game signoff.

© 2026 Demeisen for original AI Apocalypse code, documentation and conversion work. The [AI Apocalypse licence](LICENSE) applies to those original contributions. It leaves third-party materials under their own terms. Keep this notice and the source credits with any permitted copies of the model package.

Warhammer 40,000 and the Craftworld Eldar belong to Games Workshop. Credit for the supplied Dawn of War material goes to Relic Entertainment, the original games' creators and their contributors. Ultimate Apocalypse 18955a hotfix 2 supplies the mod rules, original additions, replacements and shared dependencies. Credit the Ultimate Apocalypse team, its artists, animators and contributors. The conversions preserve source-specific attributions where the supplied files identify them.

### People and source layers

The following names are historical WHM model and WHE motion export fields. They can identify a workstation or the person who exported a file. They do not establish sole authorship. `User` is the literal generic source tag. W40k and DXP2 are the original package names on the supplied Soulstorm installation. UA denotes the supplied Ultimate Apocalypse release above.

| Actor | Model and motion layer | WHM field | WHE field |
|---|---|---|---|
| Bonesinger | W40k | ghornmoen | cdegnan |
| Storm Guardian | UA | User | Marco Melo |
| Guardian Defender | UA | User | User |
| Ranger | DXP2 | Richard.Panholzer | Claudio.Alvaro |
| Howling Banshee and Exarch | UA | User | User |
| Dire Avenger | UA | User | Marco Melo |
| Dire Avenger Exarch | UA | Marco Melo | Marco Melo |
| Wave Serpent and Falcon | UA | Marco Melo | Marco Melo |
| Fire Dragon | DXP2 | adilks | iwells |
| Fire Dragon Exarch | DXP2 | calvaro | calvaro |
| Dark Reaper | UA | ghornmoen | Marco Melo |
| Dark Reaper Exarch | W40k | ghornmoen | calvaro |
| Farseer | UA | Claudio.Alvaro | Claudio.Alvaro |
| Autarch | UA | Unspecified encoding, hex DE CB DF DF DF DF DF DF | Wojtek |
| Wraithlord | DXP2 | calvaro | jason.brackman |
| War Walker | UA | Jack Lingwood | Jack Lingwood |
| Swooping Hawk and Exarch | UA | Alexander | Alexander |
| Nightspinner | UA | Jack Lingwood | Jack Lingwood |
| Webway Assembly | W40k | adilks | michael.yuki |
| Aspect Portal | DXP2 | Claudio.Alvaro | michael.yuki |
| Warp Generator | W40k | tdoggett | Jschober |
| Soul Shrine | W40k | ghornmoen | michael.yuki |
| Support Portal and Webway Gate | W40k | ghornmoen | michael.yuki |
| Advanced Warp Generator | W40k | ghornmoen | Jschober |

### Shared sources

- Ranger and other externally linked tracks retain their original animation references. The W40k Guardian model carries Jschober's export field. Older W40k Dark Reaper records carry ghornmoen and calvaro. The Falcon maps five selected W40k Grav Tank rotations into the UA rig. The Hawks use their named Guardian, earlier Hawk and Codex Hawk references.
- UA supplies the selected Bonesinger and Storm Guardian textures, including the strategic-point flag. DXP2 supplies both Fire Dragon sheets and both Farseer shader sets. The Guardian weapon, Wraithlord armour, War Walker pilot, chassis, grav tank and turret layers keep separate material identities where their original bytes differ.
- The model package records source SHA-256 values and original material identifiers in its descriptors. Source member names document provenance. They never instruct the build to fetch the original files.
- The original local intake used the DoW4-UA-Port readers and AIA tools. The portable C# bake and playback code is adapted from Demeisen's shared AIA readers. The independent paint decoder and checks use Python's standard library. The portable tools do not bundle another mod's code, donor archives or game binaries.

See the [build guide](https://github.com/egitodotnet1/dow4-aia-eldar/blob/main/Workshop/Docs/Build.md), [mechanics](https://github.com/egitodotnet1/dow4-aia-eldar/blob/main/Workshop/Docs/Mechanics.md) and [verification record](https://github.com/egitodotnet1/dow4-aia-eldar/blob/main/Workshop/Docs/Evidence.md) for the exact scope of these conversions.

## Tyranid credits and terms

Converted AI Apocalypse assets are owner-authorized for distribution with original rights retained. The original authors, the Dawn of War Tyranid Mod team, Ultimate Apocalypse, Relic Entertainment, Games Workshop and their respective rights holders retain their rights and conditions. Keep this notice, the upstream acknowledgements and the [AI Apocalypse license](LICENSE) together with the work. The AIA license covers original AIA contributions only.

The supplied material comes from Ultimate Apocalypse 18955a hotfix 2 and its Tyranids_Art dependency. AIA preserves their unit animations, team-colour information and source selections. The derived rules describe that version. The Dawn of War and Warhammer 40,000 names, setting and marks belong to their respective owners. This is a community conversion. It carries no official endorsement. The original mod readme describes its Games Workshop material as used without permission. This export makes no claim of a written grant from any third party.

### Dawn of War Tyranid Mod

In loving memory of Tanspan and Lord Azreal.

| Contribution | Original credit |
| --- | --- |
| Code | Steve “El Perro” Duke, David “Gwalchavad” Pronovost, Marcos “Miros” Simic |
| Modelling | Alex “Stryer” Scoullos, Ching “Typhus22” Lau, Rob “Ministry” Turner |
| Animation | Dave “Kaveman” Marshall, Rob “RobSkib” Skene, Beroc, Marcos “Miros” Simic |
| AI | Edwin “Thudmeizer” Carter and the rest of the Dawn of Skirmish AI team |
| Sound effects and tool tips | Kent “Warlord Kentax” Reister |
| Effects and concept art | Tobias “-X-” Frank, Deviant Ghost |
| Moderation | Kyle “Tarot” Blaes, Alex “Laughing Man” Blaes, Leo “Son_of_Foamy” Knijff, Derek “Zzgashi” Hartwig, Skylin “\|-\|ive Tyrant” Wood, Zaha |
| Dedicated forum members | Chris “Abyss” Chow, Alex “Zaha” Robin, Tom “Krjal” Donnelly, Tomi “Dr.Feelgood” Koskipahta, Mark “anima3000” Ward, Joseph “Broodlord” Vostrejs |
| Credits | Zachary “Pojo” Tom |
| Beta testing | Krisach, Griffon252, azimaith, Brood Lord, Harpu, hivetyrant765, lethdhaos, Makubex, Minaithnir2005, Paddles, Rahl, SHUMA22, Skig, Tyranid Master, VinceDN, wee chrisy0 |
| Special thanks | DOWFILES, Dudeslair, Rhunholm Online, Games Workshop, The Hive Mind, Our Moms |

The team roll comes from English Tyranids.ucs, entries 16025510–16025999. The Tyranid Mod v0.5b3 readme separately credits J_Ray for Hormagaunt and Termagaunt. The exports retain named file labels, including Kavey, David, Marcos2_Admin, Jonathon and Warsmith. A file label records an export operation. It does not establish sole authorship.

### Ultimate Apocalypse

Credit Lord_Cylarne, founder of Ultimate Apocalypse, the UA Mod Team and UA Sub-Team, and the original contributors. The UA credits specifically name the DOW 2 Backporters for Uberfex, Tyrant Guard, Swarm Lord, Lictor Alpha, Capillary Vein, Bio Titan Chamber, Bio Turret, Bio Plasma Hive Node and Tervigon. These acknowledgements span the upstream project. The [evidence table](https://github.com/egitodotnet1/dow4-aia-tyranids/blob/main/Workshop/Docs/Evidence.md) identifies the converted assets actually in this edition.

The official Ultimate Apocalypse credit roll names Corsix’s Mod Studio, Aliaska_RuS, the Daemons Mod Team, the Inquisition Daemonhunt Mod Team, Warsmith / Abaddon, the Steel Legion Mod, boychaos, Winterdyne, Catwell, GreenScorpion, Fuggles, MonkeyXXL, Fedor_Russia, Andrei, deathwatch78, Eranthis Aconite, Soulstormfan, the DOWPro Team, Evil Isador, SYLPH 117 Hacker, Dance Macabre Mod, Gambit, RMX, Cosmocrat, RT2, Hell Stalker / Skinny, Oomperial, Kekoulis, Zany Reaper, Firestorm Over Kaurava, Purgation Over Kaurava, Witch Hunters Mod, LeonardGOOG, Chaos Daemons Mod, GrOrc, Thousand Sons and Orks of Armageddon mod. Keep the upstream credits with any original source materials.

The notice below is from Apocalypse- Credits.ucs, entries 18901152–18901155.

> POWERED BY CLOCKWORK  
> Ultimate Apocalypse mod content, including our logos and content must be used with credit.  
> "Copyright" @ 2017. All rights reserved.

### AI Apocalypse

Copyright 2026 Demeisen. The original AI Apocalypse code, conversion logic, playback checks and documentation are governed by [AIA-LICENSE.txt](LICENSE). This development edition does not contain original mod archives, installers, game binaries, music or the original mod distribution. Supply your own applicable source files if you wish to repeat the optional checks against the original data.

For verification, the English Tyranid credit file has SHA-256 `23543c1b2b6e8d3034ed7d26c29b44f443ed6ca3c61790992d68b470ddc5a809`. The Ultimate Apocalypse credit file has SHA-256 `a617e39e32b7efd99921ddfc85c592e8b7c5f6f6c7b25e6344ca1562ca6bd273`.
