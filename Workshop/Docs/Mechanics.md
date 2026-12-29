# Tyranid mechanics in the development data

The [compiled tables](../Source/Data/Mechanics.json) represent Ultimate Apocalypse 18955a hotfix 2. They contain 18 producers, 39 entities, 37 squads, 72 weapon records, 105 studies, 31 add-ons and 86 abilities. Nine extra squad and entity pairs came from mobile production. The table is intentionally broader than the converted model set. Presence in a source table never enables a host command.

## From the opening to a fighting brood

Normal resources start at 1,200 requisition (R), 100 power (P), 400 population and zero faith and souls. The Hive Spire and one Ripper Swarm already exist. The source base has 10 squad and 5 support capacity. Population grows at one unit per second toward its starting cap of 400. It has a separate ledger from squad and support space.

Use a Ripper for construction. Complete the Gaunt Hive for 170 R over 70 seconds before applying its one-time 100 R gift. Its six Spinegaunts cost 45 R total over 18 seconds. A six-member Termagant or Hormagaunt brood costs 180 R over 12 seconds. Each of these orders reserves two squad points. A new Ripper costs 50 R over 10 seconds. Its three visible creatures are a single member in the roster.

The initial order multiplies the compiled price and duration of one member by `unit_min`. Reinforcement uses its own rate, price, size limit and combat multiplier. The [price compiler](../Source/economy.py) keeps all five resource fields, including zeroes. It also keeps squad leaders and reinforcement orders separate from recruitment. Reserve capacity and currency before the job starts, refund cancelled reservations once, and grant any building gift only when construction completes.

| Structure | Base purchase | Completion or restriction |
| --- | --- | --- |
| Reclamation Pool | 150 R, 50 s | Grants 50 P once and 1 P/s. Six per completed Spire, including pending Pool orders. |
| Gestation Pod | 150 R, 60 s | Grants 100 R once. Its Devourer research is in slot 13. |
| Brood Hive | 180 R, 35 s | Grants 100 R once. Its source identifier uses Warrior Hive. |
| Carnifex Chamber | 400 R, 40 s | Grants 100 R once. Its source identifier uses Carnifex Hive. |
| Manipulator Hive | 290 R, 60 s | Source identifier uses Xeno Hive. The model directory is BioManipulator. |

A placement control radius describes the completed structure. Check the site itself against the owning player's control before buying. Keep display requirements separate from enforced gates. A Pod has no Pool ratio. Its extra technology field `0xD4B92019` identifies slot 24 and references Warrior extended carapace. Preserve the original field and the observed reference when comparing loaders.

## Equipment, abilities and the synapse network

* A Termagant begins with its Fleshborer. Gaunt Devourer research costs 100 P and takes 45 seconds. The Devourer weapon's required research field points to this study. The weapon record lists 10 R and one second, but the ordinary squad has no manual upgrade slot. Completing the study advances its default first hardpoint from slot 01 to slot 02. Do not charge a separate weapon fee or change the global Termagant, which lacks that modifier.
* The Warrior Venom Cannon variant costs 50 R and four seconds. Bind the replacement skin and muzzle to the paid member on delivery. Keep all other Warriors on their issued equipment. The cannon has range 40 and a 1.5-second reload.
* The HQ Hive Tyrant needs the first add-on on that specific Spire and costs 380 R over 75 seconds. The Tyrant Guard is purchased separately at the Carnifex Chamber for 500 R and 45 seconds, with global Spire II and four support capacity. Linking is a separate action after delivery. Keep the Tyrant's optional equipment scenes out of its default state.
* The general Synapse Aura checks owned targets within 35 units each second. The ordinary building aura has radius 25. Their source modifiers include different regeneration values and damage factors, armour filters and removal on exit. Hive Tyrant synapse has its own Toxic Miasma research gate. Apply modifiers only to eligible targets and retain each source's expiry and stacking behavior. A blanket bonus would lose these distinctions.
* Spore Cluster production at the Gaunt Hive starts six members for 150 R over 18 seconds. Treat contact, detonation, the consumed member and the visible death clip as separate events. A visibility key cannot authorize damage.

## Higher tiers and unresolved access

* Spire I increases the Ravener maximum from seven to nine. The starting four cost 180 R over 28 seconds. A reinforcement is 50 R over five seconds, doubled to ten seconds in combat. Two Zoanthropes need 360 R and 120 P over 64 seconds, Arrival III and global Spire II.
* Five Gargoyles cost 225 R over 20 seconds. Their two identically named Fleshborer slots reference research and cannot be manually upgraded. Default attack eligibility remains ambiguous. Flight clips and the conditional movement state are distinct. Two Biovores cost 400 R and 100 P over 40 seconds. Their mortar alternatives each retain a separate weapon, arc and ordnance dependency.
* Screamer Killer is Carnifex Chamber slot 02 at 325 R over 25 seconds, using two support. Ordinary Carnifex at slot 03 costs 700 R and 150 P over 45 seconds, using four support. Their shared source rig is displayed at different scales. Lictor Alpha uses Brood Hive slot 08 at 240 R over 55 seconds. Its source model differs from the ordinary Lictor in slot 01 at 150 R over 25 seconds.
* The Relic Hive is required for the normal Trygon and Tervigon route. Their base orders each spend 200 population, in addition to 1,000 R over 90 seconds for Trygon or 1,100 R over 60 seconds for Tervigon. Uberfex costs 1,250 R and 300 population. Sharing an animator does not merge orders. A Tervigon grants three squad and three support points on completion. Its five mobile production slots still have purchase conditions.
* The compiled Gaunt WoN study charges 75 R and 60 faith. Xeno I and II charge 150 R and 25 faith, then 230 R and 45 faith. All three last 75 seconds. They have no verified menu entry and stay unavailable. Two production auras contain an 800-soul fire cost. No free activation is assumed.
* One Zoanthrope leader path contains a repeated directory prefix. Three Swarmlord ability references use the misspelled directory `abilitys`. The four original references and possible alternatives remain under `issues`. A matching name elsewhere does not resolve an invalid reference.

Read the [build guide](Build.md) to check any row by its full source ID. The [visual evidence](Evidence.md) covers selected actors and the [credits](Credits.md) identify their sources. This data describes source behavior and offline studies. Actual command availability, combat timing and map interactions depend on the separately integrated runtime.
