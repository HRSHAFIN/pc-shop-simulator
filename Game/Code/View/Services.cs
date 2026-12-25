using Godot;
using PCShop.Sim;

namespace PCShop.View;

/// <summary>
/// The fittings every real building has: exit signs, switches, sockets, smoke detectors, air outlets, loudspeakers, the fuse box and the
/// extinguishers. Their places follow from the floor plan; the few that need room in front are listed there as fixtures and keep furniture away.
/// </summary>
public sealed class Services
{
    private readonly Dictionary<string, List<Transform3D>> _at = [];
    private void Put(string model, float x, float y, float z, int rot = 0)
    {
        if (!_at.TryGetValue(model, out var l)) _at[model] = l = [];
        l.Add(new Transform3D(new Basis(Vector3.Up, rot * Mathf.Pi / 2), new Vector3(x, y, z)));
    }

    /// <summary>One wall of a room: which way things on it look, its fixed coordinate and where it runs from and to.</summary>
    private readonly record struct Wall(int Rot, float Line, float From, float To)
    {
        public bool AlongX => (Rot & 1) == 0;
        public (float X, float Z) At(float along, float off = 0) => Rot switch { 0 => (along, Line + off), 1 => (Line + off, along), 2 => (along, Line - off), _ => (Line - off, along) };
    }

    private static Wall[] Walls(Building.Room r) => [new(0, r.Z0, r.X0, r.X1), new(1, r.X0, r.Z0, r.Z1), new(2, r.Z1, r.X0, r.X1), new(3, r.X1, r.Z0, r.Z1)];

    /// <summary>Adds the fittings of all rooms. Those on the ceiling and above the doors are also listed in roof, so that a view from above can hide them.
    /// Returns where the exit signs hang.</summary>
    public static List<Vector3> Fit(Node3D shell, List<Node3D> roof, Building plan, int stage)
    {
        var s = new Services();
        foreach (var r in plan.RoomsAt(stage)) s.Room(plan, stage, r);
        foreach (var f in plan.FixturesAt(stage)) s.Fixture(f);
        foreach (var (model, places) in s._at)
        {
            var mesh = Models.Get("Building/" + model);
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = places.Count };
            for (int i = 0; i < places.Count; i++) mm.SetInstanceTransform(i, places[i]);
            bool deep = model is "FuseBox" or "FirstAid" or "Extinguisher";
            var n = new MultiMeshInstance3D { Multimesh = mm, Name = model.Replace('/', '_'), CastShadow = deep ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off };
            shell.AddChild(n);
            if (places[0].Origin.Y > 2.3f) roof.Add(n);
        }
        return [.. new[] { "ExitSign", "ExitSignHung" }.SelectMany(k => s._at.TryGetValue(k, out var l) ? l : []).Select(t => new Vector3(t.Origin.X, 2.35f, t.Origin.Z) + t.Basis.Z * 0.4f)];
    }

    private void Room(Building plan, int stage, Building.Room r)
    {
        float w = r.X1 - r.X0, d = r.Z1 - r.Z0, top = plan.Height;
        bool sales = r.Zone == "sales";
        var lamps = plan.LampsAt(stage).Where(l => l.X > r.X0 && l.X < r.X1 && l.Z > r.Z0 && l.Z < r.Z1).ToList();
        // The ceiling is made of tiles of 60 cm. Everything on it sits in the middle of a tile that no lamp uses.
        void Hang(string model, float x, float z, float dx, float dz)
        {
            var l = lamps.MinBy(l => (l.X - x) * (l.X - x) + (l.Z - z) * (l.Z - z));
            Put(model, l.X + dx, top, l.Z + dz);
        }
        int across = Math.Max(1, (int)MathF.Round(w / 5)), deepth = Math.Max(1, (int)MathF.Round(d / 5));
        for (int i = 0; i < across; i++)
            for (int j = 0; j < deepth; j++)
            {
                float x = r.X0 + w * (i + 0.5f) / across, z = r.Z0 + d * (j + 0.5f) / deepth;
                if ((i + j) % 2 == 0) Hang("SmokeDetector", x, z, 0, -1.2f);
                if (sales) Hang("CeilingSpeaker", x, z, 0.6f, 1.2f);
                Hang("Vent", x, z, -1.2f, 0);
            }
        foreach (var wall in Walls(r))
        {
            var gaps = plan.OpeningsAt(stage).Where(o => (o.Axis == "x") == wall.AlongX && Math.Abs(o.At - wall.Line) < 0.1f && o.A1 > wall.From && o.A0 < wall.To).OrderBy(o => o.A0).ToList();
            if (gaps.Exists(o => o.Kind == "glazing")) continue;
            float at = wall.From;
            foreach (var (a, b) in gaps.Select(o => (o.A0, o.A1)).Append((wall.To, wall.To)))
            {
                float free = a - at;
                for (int i = 0, n = free < 1.3f ? 0 : Math.Max(1, (int)(free / 2.7f)); i < n; i++) { var (x, z) = wall.At(at + free * (i + 0.5f) / n); Put("Socket", x, 0.32f, z, wall.Rot); }
                at = b;
            }
            foreach (var o in gaps.Where(o => o.Kind == "doorway"))
            {
                var (mx, mz) = wall.At((o.A0 + o.A1) / 2);
                if (sales) { var (sx, sz) = wall.At((o.A0 + o.A1) / 2, 0.026f); Put("SignStaff", sx, 2.5f, sz, wall.Rot); }
                else Put("ExitSign", mx, o.Y1 + 0.17f, mz, wall.Rot);
                var (x, z) = wall.At(o.A1 + 0.15f);
                Put(sales ? "LightSwitch" : "LightSwitchBack", x, 1.12f, z, wall.Rot);
                if (sales) { Put("CallPoint", x, 1.42f, z, wall.Rot); Put("AlarmBell", x, 2.62f, z, wall.Rot); }
            }
        }
    }

    private void Fixture(Building.Fixture f)
    {
        var wall = new Wall(f.Rot, f.Rot is 0 or 2 ? f.Z : f.X, 0, 0);
        float along = wall.AlongX ? f.X : f.Z;
        var (x, z) = wall.At(along);
        switch (f.Kind)
        {
            case "extinguisher":
                var (ox, oz) = wall.At(along, 0.095f);
                Put("Hook", x, 0.96f, z, f.Rot); Put("Extinguisher", ox, 0.52f, oz, f.Rot); Put("SignExtinguisher", x, 1.62f, z, f.Rot);
                break;
            case "fusebox": Put("FuseBox", x, 1.5f, z, f.Rot); break;
            case "firstaid": Put("FirstAid", x, 1.5f, z, f.Rot); break;
            case "keypad": Put("Keypad", x, 1.42f, z, f.Rot); var (cx, cz) = wall.At(along); Put("SignCamera", cx, 1.72f, cz, f.Rot); break;
            case "exit": Put("ExitSignHung", x, 3f, z, f.Rot); break;
            default: Put(f.Kind, x, f.Y, z, f.Rot); break;
        }
    }
}
