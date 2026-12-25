using Godot;
using PCShop.Play;
using PCShop.Sim;
using PCShop.View;

namespace PCShop.UI;

/// <summary>Signs over people's heads: what they say, who needs help, how long they still wait. Also the stock-level view.</summary>
public partial class Bubbles(Game g) : Control
{
    private World W => g.W;
    private readonly StyleBoxFlat _bubble = Ui.Box(new Color(0.97f, 0.975f, 0.97f, 0.96f), 10, null, 0), _dark = Ui.Box(new Color(0.05f, 0.06f, 0.07f, 0.84f), 7, null, 0);
    private double _t;

    public override void _Ready() { Ui.Full(this); MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Process(double delta) { _t += delta; QueueRedraw(); }

    private Vector2? Screen(Vector3 at, float far)
    {
        var c = g.Camera;
        if (c.IsPositionBehind(at) || c.GlobalPosition.DistanceSquaredTo(at) > far * far) return null;
        var p = c.UnprojectPosition(at);
        // Far outside the picture numbers get so large that shapes fall apart.
        return p.X < -400 || p.Y < -400 || p.X > Size.X + 400 || p.Y > Size.Y + 400 ? null : p;
    }

    private bool Clear(Vector3 at)
    {
        var from = g.Camera.GlobalPosition;
        var d = at - from; float far = d.Length();
        return Aim.Wall(W, from, d / far, far) >= far - 0.15f;
    }

    public override void _Draw()
    {
        foreach (var c in W.S.Customers)
        {
            if (!g.View.Crowd.Bodies.TryGetValue(c.Id, out var b)) continue;
            var head = b.P.GlobalPosition + new Vector3(0, Mathf.Lerp(2.02f, 1.62f, b.Sit), 0);
            bool sign = c.Doing is Doing.WantHelp or Doing.Haggle or Doing.AtService;
            if (!sign && c.Say.Empty && c.Doing is not (Doing.AtTill or Doing.Queue or Doing.Sit)) continue;
            if (Screen(head, sign ? 14 : 8) is not { } at || !Clear(head - new Vector3(0, 0.3f, 0))) continue;
            float near = g.Camera.GlobalPosition.DistanceTo(head), k = Math.Clamp(3.2f / near, 0.62f, 1f);
            if (!c.Say.Empty && near < 8) { Speech(at, c.Say.ToString(), k); continue; }
            if (sign) Sign(at, c.Doing == Doing.Haggle ? "percent" : c.Doing == Doing.AtService ? c.Visit switch { "repair" => "wrench", "build" => "cpu", "return" => "rotate", "sell" => "cash", "order" => "box", _ => "bag" } : "help", c.Doing == Doing.AtService ? Ui.Coral : Ui.Gold, k);
            else if (W.TillById(c.Till) is { Staff: 0 } && c.Patience < 75) Patience(at, (float)c.Patience / 100, k);
        }
        if (g.Sheets.Count == 0)
        {
            foreach (var c in W.S.Customers)
                if (c.Spotted && g.View.Crowd.Bodies.TryGetValue(c.Id, out var t)) Beacon(t.P.GlobalPosition + new Vector3(0, 2.05f, 0), "alert", Ui.Bad, T("hud.thief"));
            if (W.S.PowerOut && g.Mode == null) Beacon(g.FuseBox + new Vector3(0, 0.48f, 0), "bolt", Ui.Gold, T("common.fuse-box"));
        }
        for (int i = _hearts.Count - 1; i >= 0; i--)
        {
            var (id, born) = _hearts[i];
            float t = (float)(_t - born) / 2.6f;
            if (t >= 1 || !g.View.Crowd.Bodies.TryGetValue(id, out var b)) { _hearts.RemoveAt(i); continue; }
            if (Screen(b.P.GlobalPosition + new Vector3(0, 1.95f + 0.45f * t, 0), 14) is not { } at) continue;
            float s = 34 * Math.Min(1, t * 8) * Math.Clamp(3.2f / g.Camera.GlobalPosition.DistanceTo(b.P.GlobalPosition), 0.6f, 1f);
            DrawTextureRect(Icons.Get("heart", true), new Rect2(at - new Vector2(s, s) / 2, new Vector2(s, s)), false, new Color(Ui.Coral, Math.Min(1, (1 - t) * 3)));
        }
        foreach (var f in g.Friends.Names()) if (Screen(f.At, 16) is { } at && Clear(f.At)) NameTag(at, f.Name);
        if (g.Walking && Names.Held("map")) Levels();
    }

    private readonly List<(int Id, double Born)> _hearts = [];
    /// <summary>A heart rises over somebody who has decided to come again.</summary>
    public void Heart(int customer) => _hearts.Add((customer, _t));

    private void Speech(Vector2 at, string text, float k)
    {
        int size = (int)(17 * k + 0.5f);
        var font = Fonts.Medium;
        var lines = Wrap(font, text, size, 260 * k);
        float w = lines.Max(l => font.GetStringSize(l, HorizontalAlignment.Left, -1, size).X) + 24 * k, step = size * 1.22f, h = lines.Count * step + 14 * k;
        var r = new Rect2(at.X - w / 2, at.Y - h - 12 * k, w, h);
        DrawStyleBox(_bubble, r);
        DrawColoredPolygon([new Vector2(at.X - 7 * k, r.End.Y - 0.5f), new Vector2(at.X + 7 * k, r.End.Y - 0.5f), new Vector2(at.X, r.End.Y + 9 * k)], _bubble.BgColor);
        for (int i = 0; i < lines.Count; i++) DrawString(font, new Vector2(r.Position.X + 12 * k, r.Position.Y + 7 * k + step * i + size * 0.92f), lines[i], HorizontalAlignment.Left, -1, size, new Color("14191c"));
    }

    private static List<string> Wrap(Font f, string text, int size, float width)
    {
        var list = new List<string>();
        string line = "";
        foreach (string word in text.Split(' '))
        {
            string more = line == "" ? word : line + " " + word;
            if (line != "" && f.GetStringSize(more, HorizontalAlignment.Left, -1, size).X > width) { list.Add(line); line = word; } else line = more;
        }
        list.Add(line);
        return list;
    }

    private void Sign(Vector2 at, string icon, Color c, float k)
    {
        float r = 19 * k, y = at.Y - r - 6 + MathF.Sin((float)_t * 3) * 3 * k;
        var mid = new Vector2(at.X, y);
        DrawCircle(mid + new Vector2(0, 2), r + 1, new Color(0, 0, 0, 0.3f), true, -1, true);
        DrawCircle(mid, r, c, true, -1, true);
        float s = r * 1.25f;
        DrawTextureRect(Icons.Get(icon), new Rect2(mid - new Vector2(s, s) / 2, new Vector2(s, s)), false, new Color("15191b"));
    }

    /// <summary>Something urgent that can be seen through walls. When it is out of view, a mark at the edge of the screen shows which way to turn.</summary>
    private void Beacon(Vector3 at, string icon, Color c, string text)
    {
        var cam = g.Camera;
        var from = cam.GlobalTransform.AffineInverse() * at;
        var area = new Rect2(96, 110, Size.X - 192 - (g.Mode?.Side ?? 0), Size.Y - 250);
        var mid = area.GetCenter();
        bool behind = from.Z > -0.05f;
        var p = behind ? Vector2.Zero : cam.UnprojectPosition(at);
        bool off = behind || !area.HasPoint(p);
        var way = Vector2.Zero;
        if (off)
        {
            way = (behind ? new Vector2(from.X >= 0 ? 1 : -1, 0.12f) : p - mid).Normalized();
            p = mid + way * Math.Min(area.Size.X / 2 / Math.Max(Math.Abs(way.X), 1e-4f), area.Size.Y / 2 / Math.Max(Math.Abs(way.Y), 1e-4f));
        }
        // The cards in the upper left corner stay readable.
        if (p.X < 400 && p.Y < 330) p.Y = 330;
        const float r = 21;
        float beat = (float)(_t * 1.4 % 1);
        DrawArc(p, r + 3 + 17 * beat, 0, Mathf.Tau, 48, new Color(c, 0.75f * (1 - beat)), 3, true);
        if (off)
        {
            var side = new Vector2(-way.Y, way.X);
            DrawColoredPolygon([p + way * (r + 15), p + way * (r + 3) + side * 9, p + way * (r + 3) - side * 9], c);
        }
        DrawCircle(p + new Vector2(0, 2), r + 1, new Color(0, 0, 0, 0.35f), true, -1, true);
        DrawCircle(p, r, c, true, -1, true);
        DrawTextureRect(Icons.Get(icon), new Rect2(p - new Vector2(13, 13), new Vector2(26, 26)), false, new Color("15191b"));
        float far = cam.GlobalPosition.DistanceTo(at);
        string line = far > 2.5f ? $"{text} · {far:0} m" : text;
        float w = Fonts.Bold.GetStringSize(line, HorizontalAlignment.Left, -1, 16).X;
        DrawStyleBox(_dark, new Rect2(p.X - w / 2 - 9, p.Y + r + 7, w + 18, 25));
        DrawString(Fonts.Bold, new Vector2(p.X - w / 2, p.Y + r + 25), line, HorizontalAlignment.Left, -1, 16, c.Lightened(0.3f));
    }

    private void Patience(Vector2 at, float left, float k)
    {
        var mid = new Vector2(at.X, at.Y - 14 * k);
        DrawCircle(mid, 11 * k, new Color(0, 0, 0, 0.55f), true, -1, true);
        DrawArc(mid, 8 * k, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * left, 32, left > 0.5f ? Ui.Good : left > 0.25f ? Ui.Gold : Ui.Bad, 4 * k, true);
    }

    private void NameTag(Vector2 at, string name)
    {
        float w = Fonts.Bold.GetStringSize(name, HorizontalAlignment.Left, -1, 16).X;
        DrawStyleBox(_dark, new Rect2(at.X - w / 2 - 9, at.Y - 28, w + 18, 25));
        DrawString(Fonts.Bold, new Vector2(at.X - w / 2, at.Y - 10), name, HorizontalAlignment.Left, -1, 16, Ui.Teal);
    }

    /// <summary>How full every labelled place on the shelves is. Labels in front win where two would cover each other.</summary>
    private void Levels()
    {
        var tags = new List<(float Far, Vector2 At, string Text, Color Colour)>();
        foreach (var f in W.S.Furniture)
        {
            var d = W.Data.F(f.Def);
            if (!d.HoldsStock) continue;
            var frame = FurnitureView.At(f, d);
            foreach (var l in f.Lanes)
            {
                var tag = frame * FurnitureView.TagAt(d, l, W.Data.P(l.Product));
                var to = g.Camera.GlobalPosition - tag.Origin;
                if (to.Dot(tag.Basis.Z) < 0.25f * to.Length() || Screen(tag.Origin, 9) is not { } at || !Clear(tag.Origin + tag.Basis.Z * 0.1f)) continue;
                int have = l.Units.Count, cap = W.Capacity(f, l);
                tags.Add((to.Length(), at, $"{have}/{cap}", have == 0 ? Ui.Bad : have * 3 <= cap ? Ui.Gold : Ui.Good));
            }
        }
        var taken = new List<Rect2>();
        foreach (var (_, at, text, colour) in tags.OrderBy(t => t.Far))
        {
            float w = Fonts.Bold.GetStringSize(text, HorizontalAlignment.Left, -1, 14).X;
            var box = new Rect2(at.X - w / 2 - 6, at.Y - 9, w + 12, 20);
            if (taken.Exists(r => r.Intersects(box))) continue;
            taken.Add(box);
            DrawStyleBox(_dark, box);
            DrawString(Fonts.Bold, new Vector2(at.X - w / 2, at.Y + 6), text, HorizontalAlignment.Left, -1, 14, colour);
        }
    }
}
