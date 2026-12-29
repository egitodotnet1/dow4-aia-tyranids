// Copyright 2026 Demeisen. SPDX-License-Identifier: LicenseRef-Demeisen-AIA-NoClaude-1.0
// Deliberately narrow, read-only decoder for the four supplied Gladius exports.
global using System;
global using System.IO;
global using System.Linq;
global using System.Numerics;
global using System.Collections.Generic;
global using System.Text.Json;
global using V = System.Numerics.Vector3;
global using M = System.Numerics.Matrix4x4;
global using Q = System.Numerics.Quaternion;
global using J = System.Text.Json.JsonElement;
global using static Demeisen.Council.Checks;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace Demeisen.Council;

static class Checks
{
    public static void Need(bool test, string message)
    {
        if (!test) throw new InvalidDataException(message);
    }
    public static int Num(this J e, string name, int fallback = -1)
        => e.TryGetProperty(name, out var n) ? n.GetInt32() : fallback;
    public static string Name(this J e) => e.GetProperty("name").GetString();
    public static V Vec(this J e) => new(e[0].GetSingle(), e[1].GetSingle(), e[2].GetSingle());
    public static string Hash(byte[] input) => Convert.ToHexString(SHA256.HashData(input)).ToLowerInvariant();
    public static V Unit(V v)
    {
        float n = v.LengthSquared();
        Need(float.IsFinite(n) && n > 1e-16f, "Invalid normal");
        return v / MathF.Sqrt(n);
    }
    public static Q Rotation(Q q)
    {
        Need(MathF.Abs(q.LengthSquared() - 1) < .002f, "Rotation length");
        return Q.Normalize(q);
    }
}

sealed class Data : IDisposable
{
    readonly byte[] file;
    readonly JsonDocument doc;
    readonly int data, size;
    public J Root => doc.RootElement;
    public string Sha { get; }

    public Data(string path, string expected)
    {
        Need(new FileInfo(path).Length is > 256 and < 40_000_000, "Unexpected donor size");
        file = File.ReadAllBytes(path);
        Sha = Hash(file);
        Need(Sha == expected, "Unreviewed model revision");
        int At(int offset) => BitConverter.ToInt32(file, offset);
        Need(At(0) == 0x46546c67 && At(4) == 2 && At(8) == file.Length, "GLB header");
        int json = At(12);
        Need(json > 0 && json <= file.Length - 28 && At(16) == 0x4e4f534a, "JSON chunk");
        data = json + 28;
        size = At(json + 20);
        Need(At(json + 24) == 0x004e4942 && size == file.Length - data, "BIN chunk");
        doc = JsonDocument.Parse(file.AsMemory(20, json));
        J buffers = Root.GetProperty("buffers");
        Need(buffers.GetArrayLength() == 1 && !buffers[0].TryGetProperty("uri", out _)
             && size - buffers[0].Num("byteLength") is >= 0 and <= 3, "External buffer");
    }
    ReadOnlySpan<byte> View(int i)
    {
        var v = Root.GetProperty("bufferViews")[i];
        int offset = v.Num("byteOffset", 0), len = v.Num("byteLength");
        Need(v.Num("buffer") == 0 && v.Num("byteStride") == -1
             && offset >= 0 && len > 0 && offset <= size - len, "Packed buffer range");
        return file.AsSpan(data + offset, len);
    }
    public T[] ArrayOf<T>(int i, string type, int component = 5126) where T : unmanaged
    {
        var a = Root.GetProperty("accessors")[i];
        int n = a.Num("count"), offset = a.Num("byteOffset", 0);
        Need(a.GetProperty("type").GetString() == type && a.Num("componentType") == component
             && n is > 0 and <= 500000 && offset >= 0 && !a.TryGetProperty("sparse", out _)
             && (!a.TryGetProperty("normalized", out var norm) || !norm.GetBoolean()), "Accessor");
        int length = checked(Marshal.SizeOf<T>() * n);
        var view = View(a.Num("bufferView"));
        Need(offset <= view.Length - length, "Accessor exceeds buffer");
        return MemoryMarshal.Cast<byte, T>(view.Slice(offset, length)).ToArray();
    }
    public byte[] Texture(string slot)
    {
        var materials = Root.GetProperty("materials");
        Need(materials.GetArrayLength() == 1, "Material count");
        var mat = materials[0];
        if (slot == "baseColorTexture") mat = mat.GetProperty("pbrMetallicRoughness");
        int texture = mat.GetProperty(slot).Num("index");
        int index = Root.GetProperty("textures")[texture].Num("source");
        var item = Root.GetProperty("images")[index];
        Need(item.GetProperty("mimeType").GetString() == "image/png", "Embedded PNG expected");
        return View(item.Num("bufferView")).ToArray();
    }
    public void Dispose() => doc.Dispose();
}
