# Copyright 2026 Demeisen | SPDX-License-Identifier: LicenseRef-Demeisen-AIA-NoClaude-1.0
"""Offline release and dependency checks, with optional byte-for-byte conversion tests."""
from __future__ import annotations

import re
from pathlib import Path
from tempfile import TemporaryDirectory

import buildings
import economy
import scene
from library import decode, image, indexed, member, read, require, sha


def inventory(root: Path, strict: bool) -> set[str]:
    obj = read(member(root, "Inventory.json"))
    require(obj["schema"] == 1 and "Inventory.json" not in obj["files"], "Inventory schema")
    files = obj["files"]
    require(files and len({s.casefold() for s in files}) == len(files), "Ambiguous file names")
    require(len(set(files.values())) == len(files), "Duplicate content")
    for name, digest in files.items():
        path = member(root, name, digest)
        require(name.startswith(("Source/", "Models/", "Docs/")), "Unknown inventory root")
        require(name.startswith("Models/") or path.stat().st_size < 40 * 1024**2, "Oversize repository file")
        if path.suffix == ".json":
            read(path)
        if path.suffix == ".md":
            links(root, path, files)
    if strict:
        actual = {p.relative_to(root).as_posix() for p in root.rglob("*") if p.is_file()}
        require(actual == set(files) | {"Inventory.json"}, "Unexpected files in clean tree")
    return set(files)


def links(root: Path, path: Path, files: dict) -> None:
    doc = path.read_text("utf-8")
    for name in re.findall(r"\]\(([^)]+)\)", doc):
        require(":" not in name and "\\" not in name and "#" not in name, "Use plain relative document links")
        target = (path.parent / name).resolve()
        require(target.is_relative_to(root) and target.relative_to(root).as_posix() in files, "Broken link " + name)


def exercise(file: Path, work: Path, asset: scene.Scene | None) -> None:
    editable = work / "edit"
    rebuilt = work / "new" / file.name
    if asset is None:
        buildings.unpack(file, editable)
        buildings.rebuild(editable, rebuilt)
        buildings.validate(rebuilt.parent, buildings.load(rebuilt))
        out = work / "preview"
        buildings.obj(file, out)
        count = sum(s.startswith("f ") for s in (out / "complete.obj").read_text("utf-8").splitlines())
        require(count == sum(len(p["indices"]) // 3 for p in buildings.load(file)["parts"]), "OBJ triangle count")
    else:
        asset.unpack(editable)
        scene.rebuild(editable, rebuilt)
        require(scene.Scene(rebuilt).albedo() == asset.albedo(), "Rebuilt albedo")
    require(sha(file) == sha(rebuilt), "Round trip " + file.name)


def verify(root: Path, strict=False, roundtrip=False, scratch=None) -> dict:
    files = inventory(root, strict)
    rows = economy.validate(read(member(root, "Source/Data/Mechanics.json")))
    surfaces = read(member(root, "Source/Data/Surfaces.json"))["actors"]
    result = dict(files=len(files), rules=len(rows), bodies=0, equipment=0, buildings=0, clips=0,
                  sites=0, time_keys=0, vertices=0, triangles=0, rebuilt=0)
    used = {"Models/Library.json"}
    names = set()
    dependencies = set()
    animated = set()
    for name, row, meta, file in indexed(root):
        require(row["id"] in rows, "No source record for " + name)
        require(name not in names, "Repeated name " + name)
        names.add(name)
        used.update((row["record"], row["object"]))
        for layer in meta.get("paint", {}).values():
            png = member(root, layer["file"], layer["sha256"])
            image(png.read_bytes())
            used.add(layer["file"])
        for item in (row, meta, meta["source"]):
            if "requires" in item:
                dependencies.add(item["requires"])
        asset = None
        if file.suffix == ".glb":
            asset = scene.Scene(file)
            result["time_keys"] += asset.validate(row, meta)
            require(len(meta["object"]["clips"]) == row["clips"], name + " clip count")
            result["clips"] += row["clips"]
            result["bodies" if row["kind"] == "unit" else "equipment"] += 1
            texture = asset.doc["images"][0]
            if "uri" in texture:
                external = member(file.parent, texture["uri"], meta["object"]["image_sha256"])
                used.add(external.relative_to(root).as_posix())
            if row["clips"]:
                animated.add(name)
                require(surfaces[name]["poses"] == row["poses"] and surfaces[name]["clips"] == row["clips"],
                        "Measured pose count")
                result["sites"] += len(surfaces[name]["sites"])
            n, f = row["vertices"], row["triangles"]
        else:
            require(file.suffix == ".mkmesh" and row["kind"] == "structure", "Unknown model format")
            n, f = buildings.validate(file.parent, buildings.load(file), meta)
            result["buildings"] += 1
        result["vertices"] += n
        result["triangles"] += f
        if roundtrip:
            with TemporaryDirectory(dir=scratch, prefix="tyranids-") as work:
                exercise(file, Path(work).resolve(), asset)
            result["rebuilt"] += 1
        del asset
    require(used == {s for s in files if s.startswith("Models/")}, "Orphaned or unlisted model dependencies")
    require(dependencies <= names and animated == set(surfaces), "Equipment or surface dependencies")
    return result


def bad(call, *args) -> int:
    try:
        call(*args)
    except (ValueError, KeyError):
        return 1
    raise ValueError("A negative control was accepted")


def negative(root: Path) -> int:
    n = bad(decode, b'{"x":1,"x":0}') + bad(decode, b'{"x":NaN}')
    for path in ("../Inventory.json", "/Inventory.json", "Models//Library.json", "Models/nothing.png"):
        n += bad(member, root, path)
    n += bad(member, root, "Models/Library.json", "0"*64)
    data = economy.orders(root)
    rows = economy.validate(data)
    for name in ("gaunt_won", "xeno_upgrade_research_1", "xeno_upgrade_research_2"):
        item = rows["research/tyranids_" + name + ".lua"]["cost"]
        old = item["faith"]
        item["faith"] = 0
        n += bad(economy.validate, data)
        item["faith"] = old
    squad = rows["sbps/races/tyranids/tyranids_squad_termagant.lua"]
    squad["can_upgrade"] = True
    n += bad(economy.validate, data)
    squad["can_upgrade"] = False
    modifier = rows["research/tyranids_gaunt_devourer_research.lua"]["modifiers"][0]
    original = modifier["value"]
    modifier["value"] = 0
    n += bad(economy.validate, data)
    modifier["value"] = original
    economy.validate(data)
    for _, row, meta, file in indexed(root):
        if file.suffix == ".glb" and row["clips"]:
            asset = scene.Scene(file)
            n += bad(image, asset.albedo()[:-1])
            asset.doc["nodes"][0].setdefault("children", []).append(0)
            n += bad(asset.rigs)
            asset.doc["nodes"][0]["children"].pop()
            clip = asset.doc["animations"][0]
            clip["samplers"][0]["interpolation"] = "STEP"
            n += bad(asset.bank, meta)
            asset.doc["images"][0] = dict(uri="missing.png")
            n += bad(asset.albedo)
            break
    for _, _, meta, file in indexed(root):
        if file.suffix == ".mkmesh":
            mesh = buildings.load(file)
            mesh["parts"][0]["indices"][0] = len(mesh["parts"][0]["positions"])
            n += bad(buildings.validate, file.parent, mesh, meta)
            break
    require(n == 17, "Missing negative cases")
    return n
