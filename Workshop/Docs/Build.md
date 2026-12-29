# Build and inspect the Tyranid development library

Start with the repository's `Source`, `Docs` and `Inventory.json`. Extract the matching model download alongside them so `Models/Library.json` is directly under the same root. Keep the directory names and their case. The commands below run at that root. They require Python 3.11 or later and its standard library. No game installation, network, modelling package or third-party Python dependencies are needed.

## Verify a download

```text
python -I -B Source/tyranids.py verify --roundtrip
python -I -B Source/tyranids.py list
python -I -B Source/tyranids.py show ScreamerKiller
python -I -B Source/tyranids.py order research/tyranids_gaunt_won.lua
```

The verifier checks the SHA-256 map, names, document links, checksummed PNGs, model dependencies, weighted vertices, indexed faces, both UV sets, per-clip sample clocks, rotations, prices and measured control records. It runs deliberate failure cases. With `--roundtrip`, every body, equipment file and building is converted to an editable project and back. The regenerated SHA-256 values must match the originals. The operation uses one temporary directory per asset, removed after comparison. Set `--scratch work` for an existing directory with room for the largest expanded asset.

Use `--strict` only on a clean export containing the inventory and exactly its listed files. The default mode permits additional repository files such as this project's top-level documentation and host runtime. To verify the distribution, compare the inventory digest with the supplied release digest before trusting the file list.

## Edit a converted actor

```text
python -I -B Source/tyranids.py unpack Spinegaunt work/spinegaunt
python -I -B Source/tyranids.py paint Spinegaunt work/spinegaunt-paint
python -I -B Source/tyranids.py pack work/spinegaunt work/output/Spinegaunt.glb
```

The unpacker writes a standard `scene.gltf` and `payload.bin`. The GLB's embedded animation bank, rig, sockets and PNG view remain in the packed buffer. The separate paint command writes the base image and associated mask layers. Hive Tyrant equipment uses one relative image, copied beside the glTF and rebuilt GLB. Its eight scenes hold independent combinations. Merge a scene only when the associated purchase is delivered. The standalone part file has no animation bank. Play the base rig to drive its skinned parts.

The packer preserves the packed layout, including the buffer padding. An unedited round trip is exact. If using another authoring tool, keep one packed buffer, a single albedo and linear animation samplers on a common clock per clip. A change of accessor layout may need a separate normalization step. A modified model will no longer match the distribution's recorded byte counts and SHA-256 values. Keep the original export as a reference. The commands refuse existing output files.

## Edit or preview a structure

```text
python -I -B Source/tyranids.py unpack GestationPod work/pod
python -I -B Source/tyranids.py pack work/pod work/rebuilt/Complete.mkmesh
python -I -B Source/tyranids.py obj GestationPod work/pod-obj
```

The first command exposes `mesh.json` and the two paint files referenced by the MKM1 material. The pack command recreates the little-endian MKM1 stream. Each part stores positions, normals, UVs and local triangle indices in separate arrays. The OBJ and MTL preview reflects Z, reverses triangle order and changes V origin for right-handed viewers. Keep the original signed Y coordinates, including buried foundation vertices. Use the JSON project for lossless conversion. Extra source paint channels are available through `paint`.

## Check the compiled prices against supplied material

```text
python -I -B Source/tyranids.py compare-costs path/to/attrib
```

This optional pass expects the independently supplied effective Ultimate Apocalypse 18955a hotfix 2 `attrib` tree. Its direct children include `ebps`, `sbps`, `research`, `addons`, `weapon` and `abilities`. Supply the active lowercase member hierarchy for case-sensitive systems. The tree is excluded from this project. The parser verifies the recorded source hashes and the v1 chunk checksums, then decodes numeric attributes. It never loads executable scripts. A version mismatch stops the check. All other commands use the included converted models or [derived records](../Source/Data/Mechanics.json).

## Independently replay the skins

Use a local .NET 8 SDK and its installed reference assemblies. The project has no package dependencies.

```text
dotnet run --project Source/CSharp/Inspect.csproj -- .
dotnet run --project Source/CSharp/Inspect.csproj -- . --all-keys
```

The first command samples each animation at 0, 25, 50, 75 and 100 percent of its duration. The second uses every stored key time. Both reconstruct the bone hierarchy and apply inverse bind transforms, weighted skinning and normal transforms. The reader casts rays from recorded cameras onto real triangles, checks the targets and follows the same barycentric points during animation. It skins the Hive Tyrant equipment against the base rig. The test checks each part independently. A single model does not wear every upgrade at once.

A .NET build normally adds `obj` and `bin` directories. Use a development copy or alternate build directory when running strict inventory checks. Generated binaries and caches do not belong in the source distribution.

The [mechanics guide](Mechanics.md), [measurements](Evidence.md) and [upstream notices](Credits.md) explain what the source supports. This library covers conversion and inspection. Host registration and live gameplay require their own integration checks.
