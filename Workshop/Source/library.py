# Copyright 2026 Demeisen | SPDX-License-Identifier: LicenseRef-Demeisen-AIA-NoClaude-1.0
"""Shared file checks for the Tyranid development library. Uses Python 3.11 or later."""
from __future__ import annotations

import binascii
import hashlib
import json
import re
import struct
from pathlib import Path, PurePosixPath

ROOT = Path(__file__).resolve().parents[1]


def require(ok: bool, message: str) -> None:
    if not ok:
        raise ValueError(message)


def sha(path: Path) -> str:
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def member(root: Path, name: str, expected: str | None = None) -> Path:
    path = PurePosixPath(name)
    require(bool(name) and not path.is_absolute() and ".." not in path.parts
            and str(path) == name and "\\" not in name and ":" not in name, "Local asset name " + name)
    file = root.joinpath(*path.parts)
    require(file.is_file() and file.resolve() == file and file.is_relative_to(root), "Missing asset " + name)
    if expected is not None:
        require(re.fullmatch(r"[0-9a-f]{64}", expected) is not None and sha(file) == expected, "SHA-256 " + name)
    return file


def unique(pairs: list[tuple]) -> dict:
    obj = dict(pairs)
    require(len(obj) == len(pairs), "Repeated JSON key")
    return obj


def decode(raw: bytes) -> dict:
    def invalid(n):
        raise ValueError("Non-finite JSON value " + n)
    return json.loads(raw.decode("utf-8"), object_pairs_hook=unique, parse_constant=invalid)


def read(path: Path) -> dict:
    return decode(path.read_bytes())


def encode(data: dict) -> bytes:
    return json.dumps(data, ensure_ascii=False, allow_nan=False, separators=(",", ":")).encode("utf-8")


def image(raw: bytes) -> tuple[int, int]:
    require(raw[:8] == b"\x89PNG\r\n\x1a\n", "PNG signature")
    position = 8
    width = height = 0
    saw_data = False
    while position + 12 <= len(raw):
        size, kind = struct.unpack_from(">I4s", raw, position)
        start = position + 4
        end = start + 4 + size
        require(end + 4 <= len(raw), "Truncated PNG")
        check, = struct.unpack_from(">I", raw, end)
        require(binascii.crc32(raw[start:end]) == check, "PNG checksum")
        if kind == b"IHDR":
            require(position == 8 and size == 13, "PNG header")
            width, height = struct.unpack_from(">II", raw, start + 4)
            require(0 < width <= 8192 and 0 < height <= 8192, "Image dimensions")
        elif kind == b"IDAT":
            saw_data = True
        elif kind == b"IEND":
            require(size == 0 and end + 4 == len(raw) and saw_data and width, "PNG trailer")
            return width, height
        position = end + 4
    raise ValueError("Missing PNG trailer")


def indexed(root: Path):
    index = read(member(root, "Models/Library.json"))
    require(index["schema"] == 1 and index["faction"] == "Tyranids", "Wrong library")
    for group in ("units", "buildings"):
        for key, entry in index[group].items():
            meta = read(member(root, entry["record"], entry["sha256"]))
            require(meta["schema"] == 1 and key == meta["name"] and meta["kind"] == entry["kind"]
                    and entry["object"] == meta["object"]["file"], "Index record " + key)
            item = meta["object"]
            yield key, entry, meta, member(root, item["file"], item["sha256"])


def drop(path: Path, raw: bytes) -> None:
    require(path.resolve() == path and not path.exists() and not path.is_symlink(),
            "Choose a new destination for " + path.name)
    path.parent.mkdir(parents=True, exist_ok=True)
    with path.open("xb") as output:
        output.write(raw)
