using Godot;
using PCShop.Sim;

namespace PCShop.UI;

/// <summary>How the money of the game looks: an invented series of notes, one colour each. The till window and the notes in people's hands use the same print.</summary>
public static class Cash
{
    public static readonly int[] Notes = [1000, 500, 200, 100, 50, 20, 10];
    public static readonly int[] Coins = [5, 2, 1];

    private static Color Tint(int value) => value switch { 1000 => new("7d5fa6"), 500 => new("3f8a68"), 200 => new("c07f2e"), 100 => new("3f7fae"), 50 => new("a5623a"), 20 => new("6c9440"), _ => new("b0587c") };

    /// <summary>Prints a note into a rectangle. Everything is measured in parts of its height, so it looks the same large and small.</summary>
    public static void Note(CanvasItem on, Rect2 r, int value, bool bright = false)
    {
        float h = r.Size.Y, w = r.Size.X, line = Math.Max(1, h / 130);
        Color c = Tint(value), paper = c.Lerp(new Color("fbf8ee"), bright ? 0.88f : 0.74f), ink = c.Darkened(0.55f);
        on.DrawStyleBox(Ui.Box(paper, h * 0.05f, c.Darkened(0.2f), (int)Math.Ceiling(line)), r);
        // A warmer middle, then the fine waves.
        on.DrawRect(new Rect2(r.Position.X + w * 0.30f, r.Position.Y + h * 0.07f, w * 0.40f, h * 0.86f), new Color(c, 0.10f));
        const int points = 48;
        for (int k = 0; k < 9; k++)
        {
            var wave = new Vector2[points + 1];
            for (int i = 0; i <= points; i++)
            {
                float x = i / (float)points;
                wave[i] = r.Position + new Vector2(w * (0.03f + 0.94f * x), h * (0.5f + 0.36f * MathF.Sin(x * 7.5f + k * 0.7f) * MathF.Cos(k * 0.35f + x * 2)));
            }
            on.DrawPolyline(wave, new Color(c, 0.30f), line, true);
        }
        // The rosette with a chip in its middle.
        var mid = r.Position + new Vector2(w - h * 0.52f, h * 0.5f);
        for (int k = 0; k < 4; k++)
        {
            var ring = new Vector2[97];
            for (int i = 0; i < ring.Length; i++) { float a = i / 96f * Mathf.Tau; ring[i] = mid + Vector2.FromAngle(a) * h * (0.285f + 0.065f * MathF.Sin(a * 12 + k * Mathf.Pi / 2)); }
            on.DrawPolyline(ring, new Color(ink, 0.45f), line, true);
        }
        on.DrawCircle(mid, h * 0.225f, new Color(paper.Lightened(0.4f), 0.9f), true, -1, true);
        float s = h * 0.105f;
        for (int i = -1; i <= 1; i++)
            foreach (var (dx, dy) in ((float, float)[])[(1, i * 0.62f), (-1, i * 0.62f), (i * 0.62f, 1), (i * 0.62f, -1)])
                on.DrawRect(new Rect2(mid + new Vector2(dx, dy) * s * 1.22f - Vector2.One * s * 0.13f, Vector2.One * s * 0.26f), ink);
        on.DrawStyleBox(Ui.Box(ink, h * 0.02f, ink, 0), new Rect2(mid - Vector2.One * s, Vector2.One * s * 2));
        on.DrawRect(new Rect2(mid - Vector2.One * s * 0.42f, Vector2.One * s * 0.84f), paper);
        // The value, large and once more small.
        string text = Money.Text(new Taka(value));
        float room = w - h * 1.10f;
        int z = Ui.Shrink(text, (int)(h * 0.44f), room, true);
        on.DrawString(Fonts.Bold, r.Position + new Vector2(h * 0.13f, h * 0.5f + z * 0.38f), text, HorizontalAlignment.Left, -1, z, ink);
        if (h > 90) on.DrawString(Fonts.Bold, r.Position + new Vector2(h * 0.13f, h * 0.20f), text, HorizontalAlignment.Left, -1, (int)(h * 0.12f), new Color(ink, 0.8f));
    }
}

/// <summary>A banknote or coin that can be clicked.</summary>
public partial class MoneyButton(int value, Action click, float scale = 1) : Control
{
    private bool _over;
    private bool Coin => value < 10;
    public override void _Ready()
    {
        CustomMinimumSize = (Coin ? new Vector2(62, 62) * (value switch { 5 => 1f, 2 => 0.9f, _ => 0.8f }) : new Vector2(118, 56)) * scale;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        MouseEntered += () => { _over = true; QueueRedraw(); }; MouseExited += () => { _over = false; QueueRedraw(); };
    }
    public override void _GuiInput(InputEvent e) { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { AcceptEvent(); click(); } }

    public override void _Draw()
    {
        if (Size.X < 4) return; // not laid out yet
        if (!Coin) { Cash.Note(this, new Rect2(Vector2.Zero, Size), value, _over); return; }
        string text = Money.Text(new Taka(value));
        float r = Size.X / 2; var mid = Size / 2;
        var c = value == 1 ? new Color("c9a35a") : new Color("b9c2c8");
        DrawCircle(mid, r, c.Darkened(0.35f), true, -1, true); DrawCircle(mid, r - 2 * scale, _over ? c.Lightened(0.25f) : c, true, -1, true); DrawArc(mid, r - 6 * scale, 0, Mathf.Tau, 40, c.Darkened(0.2f), 1.5f, true);
        int s = (int)(19 * Size.X / 62 + 0.5f);
        DrawString(Fonts.Bold, new Vector2(0, mid.Y + s * 0.36f), text, HorizontalAlignment.Center, Size.X, s, new Color("20262a"));
    }
}
