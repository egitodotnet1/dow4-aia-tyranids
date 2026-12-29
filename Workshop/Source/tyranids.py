# Copyright 2026 Demeisen | SPDX-License-Identifier: LicenseRef-Demeisen-AIA-NoClaude-1.0
"""Offline CLI for the converted Tyranid library and compiled source prices."""
import argparse
import json
import sys
from pathlib import Path

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))

import buildings
import economy
import scene
import verify
from library import ROOT, drop, member, read, require


def path(value: str) -> Path:
    return Path(value).expanduser().resolve()


def entry(name: str):
    index = read(member(ROOT, "Models/Library.json"))
    entries = index["units"] | index["buildings"]
    require(name in entries, "Unknown model " + name)
    row = entries[name]
    meta = read(member(ROOT, row["record"], row["sha256"]))
    obj = meta["object"]
    return row, meta, member(ROOT, obj["file"], obj["sha256"])


def parse():
    parser = argparse.ArgumentParser(description=__doc__)
    modes = parser.add_subparsers(dest="command", required=True)
    check = modes.add_parser("verify", help="Check inventory, paint, geometry, clips, sources and failure cases")
    check.add_argument("--strict", action="store_true", help="Require an isolated export with no extra files")
    check.add_argument("--roundtrip", action="store_true", help="Rebuild every model in temporary folders")
    check.add_argument("--scratch", type=path, help="Existing parent folder for temporary round trips")
    modes.add_parser("list", help="Print the model catalogue and embedded clip counts")
    cost = modes.add_parser("order", help="Show one compiled record by its full ID or unique final stem")
    cost.add_argument("id")
    original = modes.add_parser("compare-costs", help="Check prices against independently supplied compiled attributes")
    original.add_argument("attrib", type=path)
    show = modes.add_parser("show", help="Print a converted model record, including its motion and event data")
    show.add_argument("name")
    for action, hint in (
        ("unpack", "Split a model into editable glTF or structure JSON"),
        ("paint", "Extract the PNG layers associated with an actor or structure"),
        ("obj", "Export a right-handed OBJ preview of a completed structure"),
    ):
        mode = modes.add_parser(action, help=hint)
        mode.add_argument("name")
        mode.add_argument("folder", type=path)
    pack = modes.add_parser("pack", help="Build a new .glb or .mkmesh from an editable project")
    pack.add_argument("folder", type=path)
    pack.add_argument("file", type=path)
    return parser.parse_args()


def convert(args):
    if args.command == "pack":
        require(not args.file.exists(), "Output file exists")
        if args.file.suffix == ".glb":
            scene.rebuild(args.folder, args.file)
        else:
            require(args.file.suffix == ".mkmesh", "Select a .glb or .mkmesh output")
            buildings.rebuild(args.folder, args.file)
        return
    _, meta, model = entry(args.name)
    if args.command == "show":
        print(json.dumps(meta, ensure_ascii=False, indent=2))
        return
    require(not args.folder.exists(), "Choose a new destination folder")
    if args.command == "obj":
        require(model.suffix == ".mkmesh", "OBJ preview requires a building")
        buildings.obj(model, args.folder)
    elif args.command == "unpack":
        if model.suffix == ".glb":
            scene.Scene(model).unpack(args.folder)
        else:
            buildings.unpack(model, args.folder)
    elif args.command == "paint":
        if model.suffix == ".glb":
            drop(args.folder / "base.png", scene.Scene(model).albedo())
        if "paint_from" in meta:
            _, meta, _ = entry(meta["paint_from"])
        for key, layer in meta["paint"].items():
            require(key.replace("_", "").isalnum(), "Paint name")
            png = member(ROOT, layer["file"], layer["sha256"])
            drop(args.folder / (key + ".png"), png.read_bytes())


def main():
    args = parse()
    if args.command == "verify":
        result = verify.verify(ROOT, args.strict, args.roundtrip, args.scratch)
        result["rejected"] = verify.negative(ROOT)
        print(json.dumps(result, indent=2))
    elif args.command == "list":
        library = read(member(ROOT, "Models/Library.json"))
        for name, row in (library["units"] | library["buildings"]).items():
            print(f"{name:<24} {row['kind']:<10} {row.get('clips', 0):>3} clips   {row['id']}")
    elif args.command == "order":
        data = economy.orders(ROOT)
        rows = economy.validate(data)
        choices = [v for k, v in rows.items() if args.id in (k, Path(k).stem)]
        require(len(choices) == 1, "Use an unambiguous order ID")
        print(json.dumps(choices[0], ensure_ascii=False, indent=2))
    elif args.command == "compare-costs":
        checked = economy.refresh(economy.orders(ROOT), args.attrib)
        print(f"Matched {checked} compiled price records")
    else:
        convert(args)


if __name__ == "__main__":
    try:
        main()
    except (OSError, ValueError, KeyError, IndexError) as err:
        sys.exit(f"Check failed  {err}")
