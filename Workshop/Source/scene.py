# Copyright 2026 Demeisen | SPDX-License-Identifier: LicenseRef-Demeisen-AIA-NoClaude-1.0
"""Inspect and round-trip the faction's GLB 2.0 rigs, paint, indexed geometry and embedded animation banks."""
from __future__ import annotations

from hashlib import sha256
from math import isfinite
from pathlib import Path
from struct import iter_unpack, pack, unpack

from library import decode, drop, encode, image, member, read, require

WIDTH = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}
COMPONENT = {5121: ("B", 1), 5123: ("H", 2), 5125: ("I", 4), 5126: ("f", 4)}


class Scene:
    def __init__(self, path: Path):
        self.path = path
        with path.open("rb") as stream:
            magic, version, size, n, tag = unpack("<4sIII4s", stream.read(20))
            require((magic, version, size, tag) == (b"glTF", 2, path.stat().st_size, b"JSON")
                    and n % 4 == 0 and 0 < n < size - 20, "GLB 2 header")
            self.doc = decode(stream.read(n))
            length, kind = unpack("<I4s", stream.read(8))
            self.bin = stream.read()
        buffer, = self.doc["buffers"]
        require(kind == b"BIN\x00" and len(self.bin) == length and length % 4 == 0
                and length - buffer["byteLength"] in range(4) and "uri" not in buffer, "Binary buffer")

    def view(self, index: int) -> memoryview:
        require(0 <= index < len(self.doc["bufferViews"]), "Buffer view index")
        view = self.doc["bufferViews"][index]
        start, n = view.get("byteOffset", 0), view["byteLength"]
        require(view["buffer"] == 0 and 0 <= start and start % 4 == 0 and 0 < n <= len(self.bin) - start
                and "byteStride" not in view, "Packed buffer view")
        return memoryview(self.bin)[start:start + n]

    def array(self, index: int, shape: str):
        require(0 <= index < len(self.doc["accessors"]), "Accessor index")
        entry = self.doc["accessors"][index]
        raw = self.view(entry["bufferView"])
        fmt, n = COMPONENT[entry["componentType"]]
        width = WIDTH[shape]
        require(entry["type"] == shape and entry["count"] * width * n == len(raw)
                and entry.get("byteOffset", 0) == 0 and "sparse" not in entry, "Accessor layout")
        return iter_unpack("<" + str(width) + fmt, raw)

    def albedo(self) -> bytes:
        doc = self.doc
        mat, = doc["materials"]
        texture = mat["pbrMetallicRoughness"]["baseColorTexture"]["index"]
        require(texture == 0 and len(doc["textures"]) == 1 and doc["textures"][0]["source"] == 0, "Albedo slot")
        source, = doc["images"]
        if "uri" in source:
            return member(self.path.parent, source["uri"]).read_bytes()
        require(source["mimeType"] == "image/png", "Embedded image type")
        return bytes(self.view(source["bufferView"]))

    def rigs(self) -> tuple[int, int, int]:
        doc = self.doc
        nodes = doc["nodes"]
        for bones in doc["skins"]:
            joints = bones["joints"]
            require(len(set(joints)) == len(joints) and all(0 <= i < len(nodes) for i in joints), "Joint index")
            bind = list(self.array(bones["inverseBindMatrices"], "MAT4"))
            require(len(bind) == len(joints) and all(isfinite(v) for m in bind for v in m), "Bind matrices")
        require(0 <= doc.get("scene", 0) < len(doc["scenes"]), "Default scene")
        pending = list({i for scene in doc["scenes"] for i in scene["nodes"]})
        seen = set()
        while pending:
            node = pending.pop()
            require(0 <= node < len(nodes) and node not in seen, "Repeated or cyclic node")
            seen.add(node)
            pending.extend(nodes[node].get("children", []))
        require(len(seen) == len(nodes), "Unreachable nodes")
        visible = sorted((n["mesh"], n["skin"]) for n in nodes if "mesh" in n)
        require([i for i, _ in visible] == list(range(len(doc["meshes"]))), "Skin binding")
        vertices = triangles = 0
        for mesh_index, skin_index in visible:
            require(0 <= skin_index < len(doc["skins"]), "Skin index")
            joints = doc["skins"][skin_index]["joints"]
            mesh = doc["meshes"][mesh_index]
            prim, = mesh["primitives"]
            require(prim.get("mode", 4) == 4 and prim["material"] == 0, "Triangle material")
            att = prim["attributes"]
            count = doc["accessors"][att["POSITION"]]["count"]
            for k, shape in (("POSITION", "VEC3"), ("NORMAL", "VEC3"), ("TEXCOORD_0", "VEC2"),
                             ("TEXCOORD_1", "VEC2")):
                require(doc["accessors"][att[k]]["count"] == count and
                        all(isfinite(n) for v in self.array(att[k], shape) for n in v), k)
            skin = self.array(att["JOINTS_0"], "VEC4")
            weights = self.array(att["WEIGHTS_0"], "VEC4")
            for _, js, ws in zip(range(count), skin, weights, strict=True):
                require(min(js) >= 0 and max(js) < len(joints) and min(ws) >= 0
                        and abs(sum(ws) - 1) < 0.00001, "Weights or joint palette")
            indices = [i for i, in self.array(prim["indices"], "SCALAR")]
            require(len(indices) % 3 == 0 and min(indices) >= 0 and max(indices) < count, "Triangle index")
            vertices += count
            triangles += len(indices) // 3
        return len(doc["skins"][0]["joints"]), vertices, triangles

    def bank(self, meta: dict) -> int:
        clips = self.doc.get("animations", [])
        require([a["name"] for a in clips] == meta["object"]["clips"], "Animation order")
        labels = meta.get("motions", {}).get("clips", {})
        expected = {v.get("clip", k): v for k, v in labels.items()}
        require(len(expected) == len(clips) == len(set(meta["object"]["clips"])), "Unique clips")
        groups = 0
        for clip in clips:
            source = expected[clip["name"]]
            samplers = clip["samplers"]
            seen = set()
            channels = clip["channels"]
            require(sorted(c["sampler"] for c in channels) == list(range(len(samplers))), "Channel count")
            clock, = {s["input"] for s in samplers}
            times = [t for t, in self.array(clock, "SCALAR")]
            require(len(times) == source["time_keys"] and times[0] == 0 and
                    abs(times[-1] - source["seconds"]) <= 1e-5 and
                    all(a < b for a, b in zip(times, times[1:])), "Clock " + clip["name"])
            for control in channels:
                target = control["target"]
                node, key = target["node"], target["path"]
                sampler = samplers[control["sampler"]]
                require((node, key) not in seen and 0 <= node < len(self.doc["nodes"])
                        and sampler.get("interpolation", "LINEAR") == "LINEAR", "Animation target")
                seen.add((node, key))
                slot = sampler["output"]
                shape = {"translation": "VEC3", "rotation": "VEC4", "scale": "VEC3"}[key]
                require(self.doc["accessors"][slot]["count"] == len(times), "Sample count")
                values = self.array(slot, shape)
                if key == "rotation":
                    require(all(abs(x*x + y*y + z*z + w*w - 1) < 0.0001 for x, y, z, w in values), "Quaternion")
                else:
                    require(all(isfinite(x) and isfinite(y) and isfinite(z) for x, y, z in values), "Vector")
            groups += len(times)
        return groups

    def validate(self, row: dict, meta: dict) -> int:
        source = meta["object"]
        require(sha256(self.bin).hexdigest() == source["binary_sha256"], "Geometry or animation data")
        png = self.albedo()
        image(png)
        require(sha256(png).hexdigest() == source["image_sha256"], "Base paint")
        joints, v, f = self.rigs()
        require((v, f) == (row["vertices"], row["triangles"]) and
                joints == meta["source"].get("joints", joints), "Rig and geometry counts")
        if "groups" in meta["geometry"]:
            parts = self.doc["nodes"]
            actual = {scene["name"]: [self.doc["meshes"][parts[i]["mesh"]]["name"] for i in scene["nodes"]
                                      if "mesh" in parts[i]] for scene in self.doc["scenes"]}
            require(actual == meta["geometry"]["groups"], "Equipment scene membership")
        names = {n.get("name") for n in self.doc["nodes"]}
        require(all(m["name"] in names for m in meta["source"].get("marker_nodes", [])), "Marker name")
        return self.bank(meta)

    def unpack(self, folder: Path) -> None:
        """Expose the original accessors and a packed buffer as an editable glTF project."""
        doc = decode(encode(self.doc))
        doc["buffers"][0]["uri"] = "payload.bin"
        drop(folder / "payload.bin", self.bin)
        if "uri" in doc["images"][0]:
            png = self.albedo()
            drop(folder / doc["images"][0]["uri"], png)
        drop(folder / "scene.gltf", encode(doc))


def rebuild(folder: Path, target: Path) -> None:
    """Reassemble GLB from the files created by Scene.unpack. Keep external part paint beside the GLB."""
    doc = read(member(folder, "scene.gltf"))
    buffer, = doc["buffers"]
    body = member(folder, buffer.pop("uri")).read_bytes()
    require(len(body) - buffer["byteLength"] in range(4), "Payload length")
    body += b"\x00" * (-len(body) % 4)
    raw = encode(doc)
    raw += b" " * (-len(raw) % 4)
    src, = doc["images"]
    if "uri" in src:
        png = member(folder, src["uri"])
        image(png.read_bytes())
        if target.parent != folder:
            drop(target.parent / src["uri"], png.read_bytes())
    header = pack("<4sIII4s", b"glTF", 2, 28 + len(raw) + len(body), len(raw), b"JSON")
    drop(target, header + raw + pack("<I4s", len(body), b"BIN\x00") + body)
