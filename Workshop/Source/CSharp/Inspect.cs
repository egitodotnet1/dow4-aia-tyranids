// Copyright 2026 Demeisen. SPDX-License-Identifier: LicenseRef-Demeisen-AIA-NoClaude-1.0
// Portable playback proof for the converted Tyranid library.
namespace Demeisen.Council;

static class Inspect
{
    static string FileAt(string root, string name)
    {
        Need(name.StartsWith("Models/", StringComparison.Ordinal) && !name.Contains('\\')
             && !name.Contains(':') && name.Split('/').All(s => s.Length > 0 && s != "." && s != ".."), "Asset path");
        string file = root;
        foreach (var segment in name.Split('/'))
        {
            file = Path.Combine(file, segment);
            Need(!File.GetAttributes(file).HasFlag(FileAttributes.ReparsePoint), "Unexpected link");
        }
        return file;
    }

    static string Str(J row, string name) => row.GetProperty(name).GetString();

    static J Metadata(string root, J row)
    {
        byte[] body = File.ReadAllBytes(FileAt(root, Str(row, "record")));
        Need(Hash(body) == Str(row, "sha256"), "Metadata digest");
        using var doc = JsonDocument.Parse(body);
        return doc.RootElement.Clone();
    }

    static Data Source(string root, J row)
    {
        var meta = Metadata(root, row);
        var art = meta.GetProperty("object");
        Need(Str(row, "object") == Str(art, "file"), "Model binding");
        return new Data(FileAt(root, Str(art, "file")), Str(art, "sha256"));
    }

    static Part[] Variants(string root, J row, Actor actor)
    {
        using var parts = Source(root, row);
        var nodes = parts.Root.GetProperty("nodes").EnumerateArray().ToArray();
        int prefix = Array.FindIndex(nodes, n => n.Num("mesh") >= 0);
        Need(prefix > 0 && prefix <= actor.Names.Length, "Shared skeleton");
        for (int i = 0; i < prefix; i++)
            Need(nodes[i].Name() == actor.Names[i], "Incompatible equipment rig");
        var extra = nodes.Skip(prefix).Select(n => new Part(parts, n)).ToArray();
        Need(extra.Length == 17 && extra.Sum(x => x.P.Length) == row.Num("vertices")
             && extra.Sum(x => x.Faces.Length) == 3 * row.Num("triangles"), "Equipment geometry");
        return extra;
    }

    static int Playback(Actor actor, Part[] effects, Registration sites, int samples)
    {
        int frames = 0;
        foreach (var clip in actor.Clips)
        {
            int count = samples > 0 ? samples : clip.Times.Length;
            for (int i = 0; i < count; i++)
            {
                float time = samples > 0 ? (i / (count - 1f)) * clip.Duration : clip.Times[i];
                var world = actor.World(clip, time);
                sites.Follow(world, actor.Frame(world));
                // Each independent part is checked against the same bones. This does not equip them together.
                foreach (var item in effects)
                    item.Skin(world);
                frames++;
            }
        }
        return frames;
    }

    static int Main(string[] args)
    {
        if (args.Length < 1 || args.Length > 2 || args.Length == 2 && args[1] != "--all-keys")
        {
            Console.Error.WriteLine("Usage  Inspect <directory containing Models> [--all-keys]");
            return 2;
        }
        string root = Path.GetFullPath(args[0]);
        using var doc = JsonDocument.Parse(File.ReadAllBytes(FileAt(root, "Models/Library.json")));
        var units = doc.RootElement.GetProperty("units");
        using var audit = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(root, "Source", "Data", "Surfaces.json")));
        var controls = audit.RootElement.GetProperty("actors");
        int animations = 0, frames = 0, bodies = 0, parts = 0, sites = 0;
        foreach (var unit in units.EnumerateObject())
        {
            if (unit.Name == "HiveTyrantParts") continue;
            var row = unit.Value;
            using var data = Source(root, row);
            var actor = new Actor(data);
            var meta = Metadata(root, row);
            var art = meta.GetProperty("object");
            Need(Hash(data.Texture("baseColorTexture")) == Str(art, "image_sha256"), "Paint");
            Need(actor.Parts.Sum(p => p.P.Length) == row.Num("vertices")
                 && actor.Parts.Sum(p => p.Faces.Length) == 3 * row.Num("triangles"), "Geometry");
            Need(actor.Clips.Select(c => c.Name).SequenceEqual(art.GetProperty("clips")
                 .EnumerateArray().Select(v => v.GetString())), "Animation manifest");
            var extras = unit.Name == "HiveTyrant" ? Variants(root, units.GetProperty("HiveTyrantParts"), actor)
                                                   : Array.Empty<Part>();
            var control = new Registration(actor, controls.GetProperty(unit.Name));
            int count = Playback(actor, extras, control, args.Length == 2 ? 0 : 5);
            sites += control.Count;
            frames += count;
            bodies++;
            parts += extras.Length;
            animations += actor.Clips.Length;
            Console.WriteLine($"{unit.Name}  {actor.Clips.Length} clips, {count} poses, {control.Count} sites, {control.Worst:G4} max rigid error");
        }
        Need(bodies > 0 && parts == 17 && animations > 0 && frames > 0, "Empty or incomplete library");
        Console.WriteLine($"{bodies} animated files, {parts} equipment parts, {animations} clips, {frames} poses, {sites} sites");
        return 0;
    }
}
