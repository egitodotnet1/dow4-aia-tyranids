# Copyright 2026 Demeisen | SPDX-License-Identifier: LicenseRef-Demeisen-AIA-NoClaude-1.0
"""Read, rebuild or preview the completed MKM1 structure meshes without changing their pivots."""
from __future__ import annotations

import io
import math
import struct
from pathlib import Path

from library import drop, encode, image, member, read, require


def load(file: Path) -> dict:
    stream = io.BytesIO(file.read_bytes())

    def take(fmt: str) -> tuple:
        wire = struct.Struct("<" + fmt)
        return wire.unpack(stream.read(wire.size))

    def label() -> str:
        n, = take("H")
        require(0 < n < 256, "MKM1 name length")
        return stream.read(n).decode("utf-8")

    magic, materials = take("4si")
    require(magic == b"MKM1" and 1 <= materials <= 32, "MKM1 header")
    rows = [dict(name=label(), albedo=label(), mask=label(), flags=take("B")[0]) for _ in range(materials)]
    count, = take("i")
    require(0 < count <= 128, "Submesh count")
    parts = []
    for _ in range(count):
        slot, n, size = take("iii")
        require(0 <= slot < materials and 0 < n < 500000 and 0 < size < 3000000 and size % 3 == 0, "MKM1 extent")
        parts.append(dict(slot=slot, positions=list(take("3f") for _ in range(n)),
                          normals=list(take("3f") for _ in range(n)), uv=list(take("2f") for _ in range(n)),
                          indices=list(take(str(size) + "I"))))
    require(not stream.read(1), "Trailing MKM1 data")
    return dict(materials=rows, parts=parts)


def validate(folder: Path, source: dict, meta: dict | None = None) -> tuple[int, int]:
    materials = source["materials"]
    for mat in materials:
        require(mat["name"].isalnum(), "Material identifier")
        for field in ("albedo", "mask"):
            name = mat[field]
            png = member(folder, name)
            image(png.read_bytes())
            if meta is not None:
                require(Path(meta["paint"][field]["file"]).name == name, "Paint binding")
    all_points = []
    faces = 0
    for part in source["parts"]:
        n = len(part["positions"])
        require(0 <= part["slot"] < len(materials) and n == len(part["normals"]) == len(part["uv"]), "Part size")
        for field, width in (("positions", 3), ("normals", 3), ("uv", 2)):
            require(all(len(row) == width and all(math.isfinite(x) for x in row) for row in part[field]), field)
        idx = part["indices"]
        require(len(idx) % 3 == 0 and 0 <= min(idx) and max(idx) < n, "Local triangle index")
        all_points.extend(part["positions"])
        faces += len(idx) // 3
    if meta is not None:
        expected = meta["source"]["bounds"]
        require((len(all_points), faces) == (expected["vertices"], expected["triangles"]), "Structure size")
        for label, fn in (("low", min), ("high", max)):
            bounds = (fn(axis) for axis in zip(*all_points))
            require(all(abs(a - b) < 1e-5 for a, b in zip(bounds, expected[label], strict=True)), "Structure pivot")
        require(sum(v[1] < 0 for v in all_points) == expected["below_origin"], "Signed base")
    return len(all_points), faces


def rebuild(folder: Path, target: Path) -> None:
    data = read(member(folder, "mesh.json"))
    validate(folder, data)
    mats = data["materials"]
    raw = bytearray(struct.pack("<4si", b"MKM1", len(mats)))
    for row in mats:
        for key in ("name", "albedo", "mask"):
            text = row[key].encode("utf-8")
            raw.extend(struct.pack("<H", len(text)) + text)
        raw.extend(struct.pack("<B", row["flags"]))
    raw.extend(struct.pack("<i", len(data["parts"])))
    for part in data["parts"]:
        raw.extend(struct.pack("<iii", part["slot"], len(part["positions"]), len(part["indices"])))
        for field, fmt in (("positions", "<3f"), ("normals", "<3f"), ("uv", "<2f")):
            for group in part[field]:
                raw.extend(struct.pack(fmt, *group))
        raw.extend(struct.pack("<" + str(len(part["indices"])) + "I", *part["indices"]))
    if target.parent != folder:
        copy_paint(mats, folder, target.parent)
    drop(target, raw)


def copy_paint(mats: list[dict], directory: Path, folder: Path) -> None:
    for name in sorted({mat[k] for mat in mats for k in ("albedo", "mask")}):
        drop(folder / name, member(directory, name).read_bytes())


def unpack(file: Path, folder: Path) -> None:
    data = load(file)
    validate(file.parent, data)
    drop(folder / "mesh.json", encode(data))
    copy_paint(data["materials"], file.parent, folder)


def obj(file: Path, folder: Path) -> None:
    """Build an OBJ preview in the usual right-handed Y-up frame with bottom-left V origin."""
    data = load(file)
    validate(file.parent, data)
    copy_paint(data["materials"], file.parent, folder)
    library = []
    for r in data["materials"]:
        library.extend(["newmtl " + r["name"], "Kd 1 1 1", "map_Kd " + r["albedo"], ""])
    lines = ["mtllib complete.mtl"]
    offset = 1
    for part in data["parts"]:
        lines.append("usemtl " + data["materials"][part["slot"]]["name"])
        lines.extend(f"v {x} {y} {-z}" for x, y, z in part["positions"])
        lines.extend(f"vn {x} {y} {-z}" for x, y, z in part["normals"])
        lines.extend(f"vt {u} {1-v}" for u, v in part["uv"])
        idx = iter(part["indices"])
        for a, b, c in zip(idx, idx, idx, strict=True):
            face = [i + offset for i in (a, c, b)]
            lines.append("f " + " ".join(f"{i}/{i}/{i}" for i in face))
        offset += len(part["positions"])
    drop(folder / "complete.mtl", ("\n".join(library) + "\n").encode())
    drop(folder / "complete.obj", ("\n".join(lines) + "\n").encode())
