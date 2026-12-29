// Copyright 2026 Demeisen. SPDX-License-Identifier: LicenseRef-Demeisen-AIA-NoClaude-1.0
namespace Demeisen.Council;

struct Pose
{
    public V T, S;
    public Q R;
    public Pose(J node)
    {
        Need(!node.TryGetProperty("matrix", out _), "Only explicit node TRS");
        T = node.TryGetProperty("translation", out var t) ? t.Vec() : V.Zero;
        S = node.TryGetProperty("scale", out var s) ? s.Vec() : V.One;
        R = node.TryGetProperty("rotation", out var r)
            ? Rotation(new Q(r.Vec(), r[3].GetSingle())) : Q.Identity;
    }
    public M Local()
    {
        Need(float.IsFinite(T.LengthSquared() + S.LengthSquared()) && S.X > 0 && S.Y > 0 && S.Z > 0,
             "Invalid transform");
        return M.CreateScale(S) * M.CreateFromQuaternion(R) * M.CreateTranslation(T);
    }
}

sealed class Clip
{
    sealed record Track(int Bone, string Mode, V[] Vectors, Q[] Rotations);
    readonly List<Track> tracks = new();
    public readonly string Name;
    public readonly float[] Times;
    public float Duration => Times[^1];

    public Clip(Data src, J anim, int nodes)
    {
        Name = anim.Name();
        var seen = new HashSet<(int, string)>();
        int timeIndex = -1;
        foreach (var channel in anim.GetProperty("channels").EnumerateArray())
        {
            var target = channel.GetProperty("target");
            int bone = target.Num("node");
            string mode = target.GetProperty("path").GetString();
            Need(bone >= 0 && bone < nodes && seen.Add((bone, mode)), "Animation channel");
            var sampler = anim.GetProperty("samplers")[channel.Num("sampler")];
            Need(sampler.GetProperty("interpolation").GetString() == "LINEAR", "Interpolation");
            if (timeIndex == -1)
            {
                timeIndex = sampler.Num("input");
                Times = src.ArrayOf<float>(timeIndex, "SCALAR");
                Need(Times.Length > 1 && Times[0] == 0, "Initial sample");
                for (int k = 1; k < Times.Length; k++)
                    Need(float.IsFinite(Times[k]) && Times[k] > Times[k-1], "Non-monotonic keys");
            }
            Need(timeIndex == sampler.Num("input"), "Different sample grids");
            int ix = sampler.Num("output");
            if (mode == "rotation")
            {
                var q = src.ArrayOf<Q>(ix, "VEC4");
                Need(q.Length == Times.Length, "Rotation count");
                for (int k = 0; k < q.Length; k++) q[k] = Rotation(q[k]);
                tracks.Add(new Track(bone, mode, null, q));
            }
            else
            {
                var v = src.ArrayOf<V>(ix, "VEC3");
                Need(mode is "translation" or "scale" && v.Length == Times.Length, "Vector count");
                tracks.Add(new Track(bone, mode, v, null));
            }
        }
        Need(tracks.Count > 0, "Empty animation");
    }
    public void Apply(Pose[] state, float seconds)
    {
        Need(seconds >= 0 && seconds <= Duration, "Outside clip");
        int at = Array.BinarySearch(Times, seconds);
        int i = Math.Clamp(at >= 0 ? at : ~at - 1, 0, Times.Length - 2);
        float mix = (seconds - Times[i]) / (Times[i+1] - Times[i]);
        foreach (var t in tracks)
        {
            ref Pose p = ref state[t.Bone];
            if (t.Mode == "rotation")
                p.R = Q.Normalize(Q.Slerp(t.Rotations[i], t.Rotations[i+1], mix));
            else
            {
                var value = V.Lerp(t.Vectors[i], t.Vectors[i+1], mix);
                if (t.Mode == "translation") p.T = value;
                else p.S = value;
            }
        }
    }
}

readonly record struct Shape(V[] Positions, V[] Normals);

sealed class Part
{
    public readonly string Name;
    public readonly V[] P, N;
    public readonly Vector2[] UV;
    public readonly int[] Faces, Joints;
    public readonly M[] Bind;
    public readonly uint[] Indices;
    public readonly Vector4[] Weights;
    public float MaxWeightError { get; }
    public int Joint(int vertex, int slot) => (byte)(Indices[vertex] >> (slot * 8));
    public Part(Data src, J node)
    {
        var mesh = src.Root.GetProperty("meshes")[node.Num("mesh")];
        Name = mesh.Name();
        var primitives = mesh.GetProperty("primitives");
        var p = primitives[0];
        Need(primitives.GetArrayLength() == 1 && p.Num("mode", 4) == 4 && p.Num("material") == 0
             && !p.TryGetProperty("targets", out _), "Expected one triangle stream");
        var a = p.GetProperty("attributes");
        P = src.ArrayOf<V>(a.Num("POSITION"), "VEC3");
        N = src.ArrayOf<V>(a.Num("NORMAL"), "VEC3");
        UV = src.ArrayOf<Vector2>(a.Num("TEXCOORD_0"), "VEC2");
        Indices = src.ArrayOf<uint>(a.Num("JOINTS_0"), "VEC4", 5121);
        Weights = src.ArrayOf<Vector4>(a.Num("WEIGHTS_0"), "VEC4");
        Faces = src.ArrayOf<int>(p.Num("indices"), "SCALAR", 5125);
        Need(Faces.Length % 3 == 0 && Faces.All(i => (uint)i < P.Length), "Triangle index range");
        var skin = src.Root.GetProperty("skins")[node.Num("skin")];
        Joints = skin.GetProperty("joints").EnumerateArray().Select(x => x.GetInt32()).ToArray();
        Bind = src.ArrayOf<M>(skin.Num("inverseBindMatrices"), "MAT4");
        Need(Joints.Length == Bind.Length && Joints.Distinct().Count() == Joints.Length, "Joint palette");
        Need(N.Length == P.Length && UV.Length == P.Length && Indices.Length == P.Length &&
             Weights.Length == P.Length, "Vertex streams have different lengths");
        for (int i = 0; i < P.Length; i++)
        {
            Need(float.IsFinite(P[i].LengthSquared() + N[i].LengthSquared() + UV[i].LengthSquared())
                 && N[i].LengthSquared() > .01f, "Invalid source vertex");
            Vector4 w = Weights[i];
            var total = w.X + w.Y + w.Z + w.W;
            Need(w.X >= 0 && w.Y >= 0 && w.Z >= 0 && w.W >= 0 && Math.Abs(total - 1) < .001f,
                 "Invalid weights");
            MaxWeightError = Math.Max(MaxWeightError, Math.Abs(total - 1));
            for (int k = 0; k < 4; k++) Need(Joint(i, k) < Joints.Length, "Skin index");
        }
    }
    public Shape Skin(M[] world)
    {
        var transforms = new M[Joints.Length];
        var normals = new M[Joints.Length];
        for (int j = 0; j < Joints.Length; j++)
        {
            // The source column-major MAT4 bytes are row-vector matrices in System.Numerics.
            transforms[j] = Bind[j] * world[Joints[j]];
            Need(M.Invert(transforms[j], out M inv), "Non-invertible skin transform");
            normals[j] = M.Transpose(inv);
        }
        var xyz = new V[P.Length];
        var nrm = new V[P.Length];
        for (int i = 0; i < xyz.Length; i++)
        {
            var w = Weights[i];
            for (int k = 0; k < 4; k++)
            {
                float amount = k switch { 0 => w.X, 1 => w.Y, 2 => w.Z, _ => w.W };
                if (amount == 0) continue;
                int bone = Joint(i, k);
                xyz[i] += V.Transform(P[i], transforms[bone]) * amount;
                nrm[i] += V.TransformNormal(N[i], normals[bone]) * amount;
            }
            Need(float.IsFinite(xyz[i].LengthSquared()), "Non-finite pose");
            nrm[i] = Unit(nrm[i]);
        }
        return new(xyz, nrm);
    }
}

sealed class Actor
{
    readonly Pose[] rest;
    public readonly int[] Parent;
    public readonly string[] Names;
    public readonly Part[] Parts;
    public readonly Clip[] Clips;
    public readonly string Name;
    public Actor(Data src)
    {
        J[] nodes = src.Root.GetProperty("nodes").EnumerateArray().ToArray();
        Names = nodes.Select(n => n.Name()).ToArray();
        Name = Names[0];
        rest = nodes.Select(n => new Pose(n)).ToArray();
        Parent = Enumerable.Repeat(-1, nodes.Length).ToArray();
        for (int i = 0; i < nodes.Length; i++)
        {
            if (!nodes[i].TryGetProperty("children", out var children)) continue;
            foreach (var v in children.EnumerateArray())
            {
                int c = v.GetInt32();
                Need(i < c && c < nodes.Length && Parent[c] == -1, "Unexpected hierarchy");
                Parent[c] = i;
            }
        }
        Need(Parent.Skip(1).All(x => x >= 0), "Detached hierarchy");
        Parts = nodes.Where(n => n.Num("mesh") >= 0).Select(n => new Part(src, n)).ToArray();
        Clips = src.Root.GetProperty("animations").EnumerateArray().Select(a => new Clip(src, a, nodes.Length)).ToArray();
        Need(Parts.Length > 0 && Clips.Length > 0, "No skinned content");
    }
    public Pose[] Locals(Clip clip, float t)
    {
        var state = (Pose[])rest.Clone();
        clip?.Apply(state, t);
        return state;
    }
    public M[] World(Clip clip = null, float t = 0)
    {
        var state = Locals(clip,t);
        var result = new M[state.Length];
        for (int i = 0; i < result.Length; i++)
            result[i] = Parent[i] < 0 ? state[i].Local() : state[i].Local() * result[Parent[i]];
        return result;
    }
    public Shape[] Frame(M[] world) => Parts.Select(part => part.Skin(world)).ToArray();
    public string Action(Clip c)
    {
        if(c.Name.StartsWith(Name,StringComparison.Ordinal))return c.Name.Substring(Name.Length);
        // Principal WHE actions in the respective supplied unit model indices.
        return c.Name switch {
            "idle_1"=>"Idle0", "idle_2"=>"Idle1", "idle_3"=>"Idle2",
            "move_1" when Name=="Spinegaunt"=>"Move",
            "run_1" when Name=="RipperSwarm"=>"Move",
            "idle_fire_1" when Name=="Spinegaunt"=>"Attack",
            "move_fire_1" when Name=="Spinegaunt"=>"MoveFire",
            "melee_1"=>"Melee", "build_1"=>"Build",
            "die_1"=>"Die0", "die_2"=>"Die1",
            _=>c.Name
        };
    }
    public Clip Take(string action) => Clips.Single(c=>Action(c)==action);
}
