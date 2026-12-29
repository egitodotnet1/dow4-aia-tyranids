// Copyright 2026 Demeisen. SPDX-License-Identifier: LicenseRef-Demeisen-AIA-NoClaude-1.0
namespace Demeisen.Council;

// The original control cameras were selected on the complete skinned mesh at the recorded pose.
// Recast each control from that camera. Follow the same barycentric locations on every pose.
sealed class Registration
{
    readonly (Hit point, int joint, V local)[] locations;
    public int Count { get; }
    public float Worst { get; private set; }

    static V Vec(J o) => new(o.GetProperty("X").GetSingle(), o.GetProperty("Y").GetSingle(), o.GetProperty("Z").GetSingle());

    static Camera View(J e)
        => new(Vec(e.GetProperty("Right")), Vec(e.GetProperty("Up")), Vec(e.GetProperty("View")), Vec(e.GetProperty("Center")),
               e.GetProperty("Scale").GetSingle(), e.Num("Width"), e.Num("Height"));

    static Hit Anchor(J a) => new(a.Num("PartId"), a.Num("Triangle"), a.Num("A"), a.Num("B"), a.Num("C"),
                                   a.GetProperty("U").GetSingle(), a.GetProperty("W").GetSingle());

    public Registration(Actor actor, J control)
    {
        var sites = control.GetProperty("sites");
        var pose = control.GetProperty("reference");
        var bind = actor.World(actor.Take(pose.GetProperty("action").GetString()), pose.GetProperty("time").GetSingle());
        var idle = actor.Frame(bind);
        var controls = new List<(Hit, int, V)>();
        Count = sites.GetArrayLength();
        Need(Count > 0, "Missing surface sites");
        foreach (var site in sites.EnumerateArray())
        {
            Camera eye = View(site.GetProperty("eye"));
            if (site.TryGetProperty("anchors", out var anchors))
            {
                Need(anchors.GetArrayLength() == 25, "Initial grid");
                foreach (var item in anchors.EnumerateArray())
                {
                    var hit = Anchor(item);
                    V initial = hit.Follow(idle);
                    V px = eye.Project(initial);
                    var recast = Hit.Cast(actor, idle, eye, px.X, px.Y);
                    Need(recast is Hit point && V.Distance(point.Follow(idle), initial) < .001f,
                         "Initial grid missed " + site.Name());
                    controls.Add((hit, -1, initial));
                }
                continue;
            }
            int joint = Array.IndexOf(actor.Names, site.GetProperty("joint").GetString());
            Need(joint >= 0, "Missing audit joint");
            Need(M.Invert(bind[joint], out var inverse), "Rest inverse");
            for (int x = 492; x <= 508; x += 8)
            for (int y = 492; y <= 508; y += 8)
            {
                Hit hit = Hit.Cast(actor, idle, eye, x, y) ?? throw new InvalidDataException("No model under ray");
                Need(hit.Triangle == site.Num("triangle"), "Surface binding " + actor.Name + " " + site.Name());
                var p = hit.Follow(idle);
                var px = eye.Project(p);
                Need(Math.Abs(px.X - x) < .02f && Math.Abs(px.Y - y) < .02f, "Back projection");
                controls.Add((hit, joint, V.Transform(p, inverse)));
            }
        }
        locations = controls.ToArray();
    }

    public void Follow(M[] world, Shape[] frame)
    {
        foreach (var (point, joint, local) in locations)
        {
            var actual = point.Follow(frame);
            Need(float.IsFinite(actual.LengthSquared()), "Lost surface");
            if (joint < 0) continue;
            var expected = V.Transform(local, world[joint]);
            Worst = Math.Max(Worst, V.Distance(actual, expected));
        }
        Need(Worst < .0001f, "Detached surface");
    }
}
