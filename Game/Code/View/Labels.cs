using Godot;
using PCShop.Sim;

namespace PCShop.View;

/// <summary>Draws the price tags, the carton labels of every product, the stickers of goods that are not new and the banknotes, once, and the tags again when a price changes.</summary>
public partial class Labels : Node
{
    public const int Across = 8, CellW = 256, TagH = 144, LabelH = 160;
    public static readonly Vector2 TagSize = new(0.074f, 0.0416f);
    private Sim.World _w = null!;
    private SubViewport _tags = null!, _labels = null!, _stickers = null!, _notes = null!;
    private readonly ImageTexture _tagTexture = new(), _labelTexture = new(), _stickerTexture = new();
    private int _rows, _wait = -1;

    public void Setup(Sim.World w)
    {
        _w = w;
        _rows = (w.Data.Products.Count + Across - 1) / Across;
        _tags = Sheet(new(Across * CellW, _rows * TagH), new TagDrawing { W = w });
        _labels = Sheet(new(Across * CellW, _rows * LabelH), new LabelDrawing { W = w });
        _stickers = Sheet(new(3 * StickerDrawing.N, StickerDrawing.N), new StickerDrawing { W = w }, true);
        _notes = Sheet(new(Banknote.W, Banknote.H * Banknote.Rows), new Banknote.Drawing());
        _tagTexture.SetImage(Image.CreateEmpty(8, 8, true, Image.Format.Rgba8));
        _labelTexture.SetImage(Image.CreateEmpty(8, 8, true, Image.Format.Rgba8));
        _stickerTexture.SetImage(Image.CreateEmpty(8, 8, true, Image.Format.Rgba8));
        Goods.TagMaterial.SetShaderParameter("sheet", _tagTexture);
        Goods.Material.SetShaderParameter("stickers", _stickerTexture);
        Goods.CartonMaterial.SetShaderParameter("labels", _labelTexture);
        Goods.CartonMaterial.SetShaderParameter("grid", new Vector2(Across, _rows));
        PricesChanged();
    }

    private SubViewport Sheet(Vector2I size, Control drawing, bool clear = false)
    {
        var v = new SubViewport { Size = size, RenderTargetUpdateMode = SubViewport.UpdateMode.Once, Disable3D = true, TransparentBg = clear };
        AddChild(v);
        v.AddChild(drawing);
        return v;
    }

    /// <summary>Redraws the price tags. The new picture is ready two frames later.</summary>
    public void PricesChanged()
    {
        _tags.GetChild<Control>(0).QueueRedraw();
        _tags.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        _wait = 2;
    }

    public override void _Process(double delta) { Meter.Begin("labels"); Every_(delta); Meter.End(); }

    private void Every_(double delta)
    {
        if (_wait < 0 || _wait-- > 0) return;
        Take(_tags, _tagTexture);
        if (_labels != null) { Take(_labels, _labelTexture); _labels.QueueFree(); _labels = null!; Take(_stickers, _stickerTexture); _stickers.QueueFree(); _stickers = null!; Take(_notes, Banknote.Print); _notes.QueueFree(); _notes = null!; }
    }

    private static void Take(SubViewport v, ImageTexture to)
    {
        var i = v.GetTexture().GetImage();
        i.GenerateMipmaps();
        to.SetImage(i);
    }

    public Rect2 TagCell(string product) { int i = Goods.Layer(product); return new Rect2(i % Across / (float)Across, i / Across / (float)_rows, 1f / Across, 1f / _rows); }

    private partial class TagDrawing : Control
    {
        public Sim.World W = null!;
        public override void _Draw()
        {
            for (int i = 0; i < W.Data.Products.Count; i++)
            {
                var p = W.Data.Products[i];
                float x = i % Across * CellW, y = i / Across * TagH;
                int off = W.S.Sale.GetValueOrDefault(p.Id);
                var paper = off > 0 ? new Color("ffd94a") : new Color("f7f6f2");
                DrawRect(new Rect2(x, y, CellW, TagH), paper);
                DrawRect(new Rect2(x, y, CellW, 9), off > 0 ? new Color("e5484d") : new Color("12a594"));
                DrawString(Fonts.Medium, new Vector2(x + 14, y + 40), p.Brand, HorizontalAlignment.Left, 228, 23, new Color("5b6165"));
                DrawString(Fonts.Bold, new Vector2(x + 14, y + 69), Fonts.Fit(Fonts.Bold, p.Model, 27, 230), HorizontalAlignment.Left, -1, 27, new Color("14181b"));
                string price = Money.Text(W.PriceOf(p.Id));
                int size = 54;
                float w = Fonts.Bold.GetStringSize(price, HorizontalAlignment.Left, -1, size).X, room = CellW - (off > 0 ? 26 : 86);
                if (w > room) { size = (int)(size * room / w); w = Fonts.Bold.GetStringSize(price, HorizontalAlignment.Left, -1, size).X; }
                DrawString(Fonts.Bold, new Vector2(x + CellW - 12 - w, y + 130), price, HorizontalAlignment.Left, -1, size, off > 0 ? new Color("b4232a") : new Color("14181b"));
                if (off > 0)
                {
                    string old = Money.Text(W.S.Prices.GetValueOrDefault(p.Id));
                    float ow = Fonts.Medium.GetStringSize(old, HorizontalAlignment.Left, -1, 20).X, ox = x + CellW - 12 - ow;
                    DrawString(Fonts.Medium, new Vector2(ox, y + 90), old, HorizontalAlignment.Left, -1, 20, new Color("5b6165"));
                    DrawLine(new Vector2(ox - 2, y + 84), new Vector2(ox + ow + 2, y + 82), new Color("b4232a"), 2.5f);
                }
                else
                {
                    // A little barcode, different for every product.
                    uint h = (uint)i * 2654435761u;
                    for (int b = 0; b < 16; b++) if (b == 0 || b == 15 || ((h >> b) & 1) == 1) DrawRect(new Rect2(x + 14 + b * 3, y + 104, 2, 26), new Color("14181b"));
                }
            }
        }
    }

    /// <summary>Round stickers with the condition and what is taken off the price for it.</summary>
    private partial class StickerDrawing : Control
    {
        public const int N = 256;
        public Sim.World W = null!;
        public override void _Draw()
        {
            (Condition, Color)[] kinds = [(Condition.Opened, new("18998e")), (Condition.Refurbished, new("3a74c4")), (Condition.Used, new("f07618"))];
            var white = new Color("fcfaf4");
            for (int i = 0; i < kinds.Length; i++)
            {
                var (state, color) = kinds[i];
                var mid = new Vector2(N * (i + 0.5f), N / 2f);
                void Disc(float r, Color c) => DrawCircle(mid, r, c, true, -1, true);
                void Text(string t, float y, int size, float wide, Color c) { t = t.ToUpperInvariant(); size = UI.Ui.Shrink(t, size, wide, true); DrawString(Fonts.Bold, new Vector2(mid.X - wide / 2, mid.Y + y + size * 0.35f), t, HorizontalAlignment.Center, wide, size, c); }
                Disc(126, white); Disc(117, color); Disc(112, white); Disc(108, color);
                DrawStyleBox(UI.Ui.Box(white, 10, white, 0), new Rect2(mid.X - 120, mid.Y - 40, 240, 80));
                Text(UI.SpecText.State(state), 0, 88, 226, new Color("261c14"));
                Text(T("sticker.checked"), -66, 29, 150, white);
                if (W.OffFor(state) is > 0 and var off) Text(T("sticker.off", off), 67, 33, 150, white);
            }
        }
    }

    private partial class LabelDrawing : Control
    {
        public Sim.World W = null!;
        public override void _Draw()
        {
            for (int i = 0; i < W.Data.Products.Count; i++)
            {
                var p = W.Data.Products[i];
                float x = i % Across * CellW, y = i / Across * LabelH;
                DrawRect(new Rect2(x, y, CellW, LabelH), new Color("f4f3ee"));
                DrawRect(new Rect2(x + 4, y + 4, CellW - 8, LabelH - 8), new Color("20262a"), false, 2);
                DrawTextureRect(GD.Load<Texture2D>($"res://Assets/Textures/Photos/{p.Id}.webp"), new Rect2(x + 12, y + 36, 104, 104), false);
                DrawString(Fonts.Bold, new Vector2(x + 14, y + 32), Fonts.Fit(Fonts.Bold, p.Name, 22, 226), HorizontalAlignment.Left, -1, 22, new Color("14181b"));
                DrawString(Fonts.Bold, new Vector2(x + 128, y + 88), T("hands.pieces", p.PackSize), HorizontalAlignment.Left, -1, 38, new Color("14181b"));
                uint h = (uint)i * 2654435761u ^ 0x5bd1e995u;
                for (int b = 0; b < 28; b++) if (b < 2 || b > 25 || ((h >> (b % 32)) & 1) == 1) DrawRect(new Rect2(x + 128 + b * 4, y + 104, 3, 36), new Color("14181b"));
            }
        }
    }
}
