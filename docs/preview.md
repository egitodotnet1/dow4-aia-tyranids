# Running the paired preview

[Start here](../README.md) · [Runtime hashes](../Runtime/assets.json) · [C# checks](../Runtime/expected.json) · [Credits](../CREDITS.md)

This is an offline-checked development build. The two manifests and one shared renderer travel together. Both faction releases offer the same [paired archive](https://github.com/egitodotnet1/dow4-aia-tyranids/releases/download/v0.1.0-council.6/AIA-Council-0.1.0-council.6.zip). Download it once. Use the separate model archives for editing or inspection without the game.

## What it contains

| Component | Coverage |
| --- | --- |
| Eldar | 14 squad definitions, 4 with a recruitment entry, 2 building visual overrides |
| Tyranids | 14 squad definitions, 4 with a recruitment entry, 2 building visual overrides |
| Artwork | 28 integrated bodies, 4 building meshes and 32 portraits |
| Animation | 28 pose banks. The renderer checks the model files, manifests and ModKit build before drawing |

A recruitment entry is a declaration in a ModKit manifest. Orders, movement, costs, balance, appearance, AI and multiplayer need runtime checks. Twenty definitions deliberately stay outside starting forces, training menus and AI plans. Several actions and stats use host behavior. The roster shows the source values separately. The six revised population charges in this version keep the derived squad and support capacity costs visible. Stock economy and zero-cost cases still need observation.

## Before you try the preview

Use a separate offline test profile with Dawn of War IV build `7153.120364`, a working BepInEx IL2CPP installation and DoW4 ModKit. The manifests declare `>=0.5.0`. The renderer checks the exact SHA-256 of `BepInEx/plugins/DoW4.ModKit/DoW4.ModKit.dll` and disables its model playback on a mismatch.

```text
b2aaf7a11f69d9267a2a1e11303d0e45e8dea6596aba7b1dc4a95a26f6af00d0
```

Supply these dependencies yourself. The C# companion and the pack data are the only runtime files supplied. The renderer uses BepInEx.Core, BepInEx.Unity.IL2CPP, 0Harmony, Il2CppInterop.Runtime and Il2CppInterop.Common. Review [the source](../Runtime/) before loading any plugin.

1. Extract the archive to an empty folder outside the game. Verify it against the published checksum. Run the offline check below if you have .NET.
2. In a separate profile, back up your existing files. Start with no previous AIA Council directories, EldarUA or TyranidsUA packs, or other packs occupying faction values 7 or 9.
3. With the game closed, copy only the following three directories to the same relative locations in the test profile. Stop on a name conflict. Do not merge different versions of the directories.
4. On the first local skirmish, check that both factions and headquarters load, a starting unit can move, a listed squad can train and each body has a single visible model. Check the BepInEx log for model verification warnings before continuing. Keep your results separate from the offline checks.
5. To roll back, close the game and remove only the three directories you added to the test profile. Restore your previous profile if needed.

```text
BepInEx/plugins/AIA.Council/
BepInEx/plugins/DoW4.ModKit.Packs/EldarUA/
BepInEx/plugins/DoW4.ModKit.Packs/TyranidsUA/
```

## Run the checks without launching the game

Use Python 3.11 or later, the .NET 6 runtime, .NET 6 reference assemblies and a recent Roslyn compiler. Use the folder containing `BepInEx` as the preview argument. The check verifies all 202 runtime files, compiles the trial from source, runs it locally and compares the result with [the reference report](../Runtime/expected.json). It does not start Unity or load the plugin into a game.

```sh
python build.py check --preview "path/to/extracted-preview"
```

For a separate build of the renderer, supply a BepInEx folder with generated interop files and the core assemblies listed in [sources.json](../Runtime/sources.json).

```sh
python build.py plugin --bepinex "path/to/BepInEx"
```

Both commands accept `--csc "path/to/csc.dll"` and `--ref "path/to/ref/net6.0"`. The script writes under `Build/` in this checkout. Compiler versions and reference sets may change the resulting assembly hash. The supplied files are pinned independently.

## Reading the evidence

The playback check passed 335,166 assertions and refused 308 deliberately invalid cases. It also exercised 48,804 movement frames and 8,964 armament steps offline. The reference report carries per-actor state names and loop measurements. A model in the gallery can be newer than the paired runtime. The archive, the two manifests and `Runtime/assets.json` define the exact preview.
