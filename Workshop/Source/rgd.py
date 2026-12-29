# Copyright 2026 Demeisen | SPDX-License-Identifier: LicenseRef-Demeisen-AIA-NoClaude-1.0
"""Read-only Soulstorm RGD v1 attributes. No game code or scripts run."""
from functools import cache
import math
import re
from struct import Struct
import zlib

HEADER = Struct("<16sII8sIIIII")
U32 = Struct("<I")
F32 = Struct("<f")
COLUMN = Struct("<III")
MASK = (1 << 32) - 1


@cache
def field_id(key):
    """Relic's lookup2 field numbering (little-endian, no seed)."""
    if re.fullmatch("0x[0-9a-fA-F]{8}", key):
        return int(key, 16)
    raw = key.encode("ascii")
    acc = [0x9e3779b9, 0x9e3779b9, 0]
    for pos in range(0, len(raw) + 1, 12):
        part = raw[pos:pos + 12]
        last = len(part) < 12
        if last:
            part = part[:8].ljust(8, b"\0") + b"\0" + part[8:].ljust(3, b"\0")
            acc[2] += len(raw)
        acc = [(a + b) & MASK for a, b in zip(acc, COLUMN.unpack(part))]
        for i, shift in enumerate((13, -8, 13, 12, -16, 5, 3, -10, 15)):
            prior = acc[(i+2) % 3]
            bits = prior >> shift if shift > 0 else prior << -shift
            acc[i % 3] = ((acc[i % 3] - prior - acc[(i+1) % 3]) ^ bits) & MASK
    return acc[2]


def names_for(files):
    """Use only field names from the local editor files, never their assigned values."""
    keys = {"$REF"}
    key_rx = re.compile(rb'\["([A-Za-z0-9_ .$+-]+)"\]')
    for file in files:
        keys.update(key.decode("ascii") for key in key_rx.findall(file.read_bytes()))
    names = {}
    for name in sorted(keys):
        value = field_id(name)
        if value in names and not names[value].startswith("0x") and not name.startswith("0x"):
            raise ValueError(f"Ambiguous game attribute {name} / {names[value]}")
        if value not in names or not name.startswith("0x"):
            names[value] = name
    return names


def load(raw, names):
    """Reject truncated, damaged, overlapping, or unsupported attribute tables."""
    if len(raw) < HEADER.size + 4:
        raise ValueError("short header")
    magic, version, marker, chunk, rev, size, desc, check, payload = HEADER.unpack_from(raw)
    if (magic, version, marker, chunk, rev, desc) != (b"Relic Chunky\r\n\x1a\0", 1, 1, b"DATAAEGD", 1, 0):
        raise ValueError("not an attribute v1 chunk")
    if size != payload + 8 or len(raw) != HEADER.size + payload:
        raise ValueError("bad chunk size")
    if zlib.crc32(raw[HEADER.size:]) != check:
        raise ValueError("bad chunk CRC")
    return _table(raw, names, HEADER.size, len(raw), 0)


def _table(raw, names, start, end, depth):
    if depth > 64 or start + 4 > end:
        raise ValueError("invalid table span")
    count = U32.unpack_from(raw, start)[0]
    base = start + 4 + count * COLUMN.size
    if base > end:
        raise ValueError("short table")
    entries = []
    for idx in range(start+4, base, COLUMN.size):
        key, kind, rel = COLUMN.unpack_from(raw, idx)
        entries.append((base+rel, key, kind))
    entries.sort()
    out = {}
    for i, (pos, key, kind) in enumerate(entries):
        limit = entries[i+1][0] if i+1 < count else end
        label = names.get(key, f"0x{key:08X}")
        if label in out or not pos < limit <= end:
            raise ValueError(f"invalid attribute {label}")
        if kind in (100, 101):
            value = _table(raw, names, pos, limit, depth+1)
        else:
            value = _scalar(raw, kind, pos, limit)
        out[label] = value
    return out


def _scalar(raw, kind, pos, limit):
    if kind in (0, 1) and pos + 4 <= limit:
        number = (F32 if kind == 0 else U32).unpack_from(raw, pos)[0]
        if math.isfinite(number):
            return number
    if kind == 2 and raw[pos] in (0, 1):
        return bool(raw[pos])
    if kind == 3:
        end = raw.find(b"\0", pos, limit)
        if end != -1:
            return raw[pos:end].decode("cp1252", errors="replace")
    if kind == 4:
        for end in range(pos, limit-1, 2):
            if raw[end:end+2] == b"\0\0":
                return raw[pos:end].decode("utf-16le")
    raise ValueError(f"invalid scalar kind {kind} at {pos}")
