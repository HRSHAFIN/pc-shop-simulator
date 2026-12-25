using System.Text.RegularExpressions;
using Godot;
using PCShop.Play;
using PCShop.UI;

namespace PCShop.Dev;

/// <summary>
/// Reads everything that is written on the screen while a play script runs.
/// --words=FILE lists words that do not come from the language table. It needs the made-up language of Tools/dev/pseudo.py, in which every text stands between ‹ and ›:
/// whatever is outside and is not a name was written into the code. --fits=FILE lists texts that are cut off or stand outside of their window.
/// </summary>
public sealed class Reader
{
    private readonly SceneTree _tree;
    private readonly bool _words = Args.Has("words"), _fits = Args.Has("fits");
    private readonly SortedDictionary<string, string> _left = new(StringComparer.Ordinal), _tight = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (Rect2 Where, int Since)> _seen = [];
    private readonly HashSet<string> _names = new(StringComparer.OrdinalIgnoreCase) { "PC", "SHOP", "SIMULATOR", "GB", "TB", "MHz", "MT", "Hz", "cm", "mm", "kg", "FXAA", "SMAA", "TAA", "MSAA", "Testbench", "Owner", "USB", "SATA", "ATX", "LMB", "RMB", "MMB", "Tab", "Shift", "Ctrl", "Space", "Escape", "Mouse", "WASD" };
    private int _frame;

    /// <summary>No pictures are wanted: the script need not wait for any.</summary>
    public bool Quick => _words;
    /// <summary>Instead of taking a picture, the window takes one shape after the other, and the texts are looked at in each.</summary>
    public bool Shaping => _fits && _shape < Shapes.Length;
    private static readonly (Vector2I Size, float Letters)[] Shapes = [(new(1600, 900), 1), (new(1280, 960), 1), (new(2560, 1080), 1), (new(1600, 900), 1.25f)];
    private int _shape = Shapes.Length, _since;
    private readonly Window _window;
    public void Shape() { if (_fits) { _shape = 0; _since = 0; Take(); } }
    private void Take() { var (size, letters) = Shapes[_shape % Shapes.Length]; _window.Size = size; _window.ContentScaleFactor = letters; }

    public Reader(SceneTree tree)
    {
        _tree = tree; _window = tree.Root;
        void Name(string s) { foreach (Match m in Regex.Matches(s, @"[\p{L}\p{M}\d]+")) _names.Add(m.Value); }
        foreach (var p in App.I.Data.Products) { Name(p.Name); Name(p.Spec.Socket); Name(p.Spec.Mem); Name(p.Spec.Form); Name(p.Spec.Res); foreach (string form in p.Spec.Forms) Name(form); }
        Name(System.Text.Json.JsonSerializer.Serialize(App.I.Data.Names, new System.Text.Json.JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
        foreach (var x in App.I.Data.Trade.Suppliers) Name(x.Name.ToString());
    }

    public void Look(Game? g)
    {
        // A few frames after the window has changed, everything stands in its place again.
        if (Shaping && ++_since >= 5)
        {
            Fits(_window, _window.GetVisibleRect(), null);
            if (_since < 9) return;
            _seen.Clear(); _since = 0; _shape++;
            Take();
        }
        if (_words && _frame % 2 == 0) { Words(_tree.Root); if (g?.Bubbles != null) foreach (var c in g.W.S.Customers) Word(c.Say.ToString(), g); }
        _frame++;
    }

    public void Write()
    {
        if (_words) System.IO.File.WriteAllLines(Args.Get("words"), _left.Select(l => l.Key + "\t" + l.Value));
        if (_fits) System.IO.File.WriteAllLines(Args.Get("fits"), _tight.Select(l => l.Key + "\t" + l.Value));
    }

    // ---- words

    private void Word(string text, Node n)
    {
        var outside = new System.Text.StringBuilder(); int deep = 0;
        foreach (char c in text) if (c == '‹') { deep++; outside.Append(' '); } else if (c == '›') deep--; else if (deep == 0) outside.Append(c);
        string rest = outside.ToString();
        if (rest.Trim() is { Length: 2 } two && two == two.ToUpperInvariant()) return; // initials, or the code of a board
        foreach (Match m in Regex.Matches(rest, @"\p{L}[\p{L}\p{M}\d']+")) if (!_names.Contains(m.Value)) { _left.TryAdd(Flat(text), n.GetPath().ToString()); return; }
    }

    private void Words(Node n)
    {
        if (n is CanvasItem { Visible: false } or Node3D { Visible: false }) return;
        switch (n)
        {
            case Label l: Word(l.Text, n); break; case Button b: Word(b.Text, n); break; case LineEdit e: Word(e.PlaceholderText, n); break; case RichTextLabel r: Word(r.Text, n); break; case Label3D l: Word(l.Text, n); break;
            case Slip s: foreach (string t in s.Words) Word(t, n); break; case Chart c: foreach (string t in c.Written) Word(t, n); break;
        }
        if (n is Control { TooltipText: not "" } tip) Word(tip.TooltipText, n);
        foreach (var k in n.GetChildren()) Words(k);
    }

    private static string Flat(string s) => s.Replace("\n", " / ").Replace("\t", " ");

    // ---- room

    /// <summary>Texts that do not fit where they stand. What moves is left out: only what stays for a moment counts.</summary>
    private void Fits(Node n, Rect2 window, Control? scroll)
    {
        if (n is CanvasItem { Visible: false } or Node3D { Visible: false } or CanvasLayer { Visible: false }) return;
        if (n is SubViewport v) { window = v.GetVisibleRect(); scroll = null; }
        if (n is Control c && n is Label or Button or LineEdit or MoneyButton or PadCap)
        {
            string text = n switch { Label l => l.Text, Button b => b.Text, LineEdit e => e.Text + e.PlaceholderText, _ => n.GetType().Name };
            var at = c.GetGlobalRect();
            string? what = null;
            if (text.Trim() != "" && c.GetModulate().A * c.SelfModulate.A > 0.5f)
            {
                if (n is Label { AutowrapMode: TextServer.AutowrapMode.Off } line && (line.ClipText || line.TextOverrunBehavior != TextServer.OverrunBehavior.NoTrimming))
                {
                    float need = line.GetThemeFont("font").GetMultilineStringSize(line.Text, HorizontalAlignment.Left, -1, line.GetThemeFontSize("font_size")).X;
                    if (need > at.Size.X + 1) what = $"cut: needs {need:0}, has {at.Size.X:0}";
                }
                if (what == null && scroll != null)
                {
                    var room = scroll.GetGlobalRect();
                    if (at.Position.X < room.Position.X - 1 || at.End.X > room.End.X + 1) what = $"sticks out of the list by {Math.Max(room.Position.X - at.Position.X, at.End.X - room.End.X):0}";
                }
                else if (what == null && !window.Grow(1).Encloses(at)) what = $"outside of the window by {Math.Max(Math.Max(-at.Position.X, at.End.X - window.Size.X), Math.Max(-at.Position.Y, at.End.Y - window.Size.Y)):0}";
                if (what == null && Frame(c) is { } box && !box.GetGlobalRect().Grow(1).Encloses(at)) what = "sticks out of its card";
            }
            string id = c.GetPath().ToString();
            if (what == null) _seen.Remove(id);
            else if (!_seen.TryGetValue(id, out var old) || old.Where != at) _seen[id] = (at, _since);
            else if (_since - old.Since >= 3) _tight.TryAdd(Flat(text), $"{what}\t{Above(c)}\t{_window.Size.X}x{_window.Size.Y}{(_window.ContentScaleFactor > 1 ? " large" : "")}");
        }
        if (n is ScrollContainer s) scroll = s;
        foreach (var k in n.GetChildren()) Fits(k, window, scroll);
    }

    /// <summary>The card a text stands on, as far as nothing scrolls between them.</summary>
    private static Control? Frame(Control c)
    {
        for (Node? p = c.GetParent(); p is Control up; p = p.GetParent()) { if (p is ScrollContainer) return null; if (p is PanelContainer) return up; }
        return null;
    }

    /// <summary>The window it belongs to, for finding it.</summary>
    private static string Above(Node n)
    {
        for (var p = n; p != null; p = p.GetParent()) if (p.GetType().Namespace?.StartsWith("PCShop") == true && p is not (Chart or ClickRow)) return p.GetType().Name;
        return "";
    }
}
