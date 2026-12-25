using System.Text.Json;
using System.Text.Json.Serialization;

namespace PCShop.Sim;

/// <summary>Technical facts of a product. Which fields matter depends on the category.</summary>
public sealed class Spec
{
    public string Socket { get; set; } = "";
    public string Mem { get; set; } = "";
    public string Form { get; set; } = "";
    public string Kind { get; set; } = "";
    public string Res { get; set; } = "";
    public List<string> Forms { get; set; } = [];
    public bool Igpu { get; set; }
    public bool Modular { get; set; }
    /// <summary>How good it is for its job. 100 is a solid middle-class part of its kind.</summary>
    public int Perf { get; set; }
    /// <summary>Power drawn by processors and graphics cards; power delivered by power supplies.</summary>
    public int Watts { get; set; }
    public int Cores { get; set; }
    public int Vram { get; set; }
    public int LengthMm { get; set; }
    public int Plugs { get; set; }
    public int Slots { get; set; }
    public int MemSlots { get; set; }
    public int M2 { get; set; }
    public int Sata { get; set; }
    public int MaxCpuWatts { get; set; }
    public int SizeGb { get; set; }
    public int Sticks { get; set; }
    public int Speed { get; set; }
    public int Efficiency { get; set; }
    public int GpuMaxMm { get; set; }
    public int CoolerMaxMm { get; set; }
    public int RadMm { get; set; }
    public int Fans { get; set; }
    public int CoolWatts { get; set; }
    public int HeightMm { get; set; }
    public int Inches { get; set; }
    public int Hz { get; set; }
    public int Ssd { get; set; }
    public int Uses { get; set; }
    public int Count { get; set; }
    public int SizeMm { get; set; }
}

/// <summary>What a product is. Shared by every physical unit of it.</summary>
public sealed class ProductDef
{
    public string Id { get; set; } = "";
    public string Category { get; set; } = "";
    public string Brand { get; set; } = "";
    public string Model { get; set; } = "";
    /// <summary>One line about it, in English. For people to read there is <see cref="Tagline"/>.</summary>
    [JsonPropertyName("Tagline")] public string TaglineSource { get; set; } = "";
    /// <summary>Retail box size in centimetres: width, height, depth.</summary>
    public float[] BoxSizeCm { get; set; } = [];
    /// <summary>What it usually costs in shops.</summary>
    public Taka Price { get; set; }
    public int WarrantyDays { get; set; }
    public string AccentHex { get; set; } = "";
    public int UnlockLevel { get; set; } = 1;
    public int PackSize { get; set; } = 1;
    /// <summary>The day around which a new model comes onto the market; 0 for everything that has always been there.</summary>
    public int Launch { get; set; }
    /// <summary>The older model whose place it takes.</summary>
    public string Replaces { get; set; } = "";
    public JsonElement Look { get; set; }
    public Spec Spec { get; set; } = new();

    /// <summary>How it is packed in a delivery carton.</summary>
    [JsonIgnore] public Packing Pack { get; internal set; }
    [JsonIgnore] public string Name => Brand + " " + Model;
    [JsonIgnore] public Msg Tagline => T($"product.{Id}");
    [JsonIgnore] public float W => BoxSizeCm[0] / 100f;
    [JsonIgnore] public float H => BoxSizeCm[1] / 100f;
    [JsonIgnore] public float D => BoxSizeCm[2] / 100f;
}

public sealed class ShelfLevel
{
    /// <summary>Height of the deck, usable depth, free height above it, distance of the front edge from the centre, and which side it faces (1 front, -1 back).</summary>
    public float Y { get; set; }
    public float Depth { get; set; }
    public float Clear { get; set; }
    public float Front { get; set; }
    public int Side { get; set; } = 1;
}

public sealed class FurnitureDef
{
    public string Id { get; set; } = "";
    /// <summary>Name and description in English. For people to read there are <see cref="Name"/>, <see cref="InText"/> and <see cref="Text"/>.</summary>
    [JsonPropertyName("Name")] public string NameSource { get; set; } = "";
    public string Model { get; set; } = "";
    /// <summary>shelf, cabinet, table, rack, counter, service, bench, packing, jobs, desk, seat, demo or decor.</summary>
    public string Kind { get; set; } = "";
    public string Group { get; set; } = "";
    [JsonPropertyName("Text")] public string TextSource { get; set; } = "";
    public float W { get; set; }
    public float D { get; set; }
    public float H { get; set; }
    public Taka Price { get; set; }
    public int UnlockLevel { get; set; } = 1;
    /// <summary>Adds to how pleasant the shop is.</summary>
    public int Appeal { get; set; }
    public int Watts { get; set; }
    /// <summary>Flat things such as rugs and wall pictures do not block the way.</summary>
    public bool Walkable { get; set; }
    /// <summary>Hangs on a wall; must be placed against one.</summary>
    public bool Wall { get; set; }
    /// <summary>Height of the lower edge for things on a wall.</summary>
    public float MountY { get; set; }
    public float UsableWidth { get; set; }
    public List<ShelfLevel> Levels { get; set; } = [];

    [JsonIgnore] public bool HoldsStock => Kind is "shelf" or "cabinet" or "table";
    [JsonIgnore] public Msg Name => T($"furniture.{Id}.name");
    /// <summary>The name inside a sentence.</summary>
    [JsonIgnore] public Msg InText => T($"furniture.{Id}.in-text");
    [JsonIgnore] public Msg Text => T($"furniture.{Id}.text");
}

public sealed class GameData
{
    public required IReadOnlyList<ProductDef> Products { get; init; }
    public required IReadOnlyList<FurnitureDef> Furniture { get; init; }
    public required Building Building { get; init; }
    public required Economy Economy { get; init; }
    public required StaffTable Staff { get; init; }
    public required SupplierTable Trade { get; init; }
    public required MarketTable Stories { get; init; }
    public required Names Names { get; init; }
    /// <summary>One number for everything that stands in the tables. Two computers can only run the same shop when theirs are equal.</summary>
    public uint Fingerprint { get; private set; }
    private readonly Dictionary<string, ProductDef> _p = [];
    private readonly Dictionary<string, FurnitureDef> _f = [];

    public static readonly string[] Categories =
    [
        "cpu", "gpu", "motherboard", "ram", "ssd", "hdd", "psu", "case", "cooler", "fan", "paste", "monitor", "keyboard", "mouse", "mousepad", "headset", "speaker", "microphone", "webcam",
        "controller", "networking", "ups", "cable", "adapter", "accessory", "chair", "laptop", "mobile", "desktop",
    ];

    public static Msg CategoryName(string c) => T($"category.{c}.name");
    /// <summary>The name of a category inside a sentence: "power supplies", but "SSD storage" and "desktop PCs".</summary>
    public static Msg InText(string c) => T($"category.{c}.in-text");
    /// <summary>The thing itself in a sentence: "a graphics card".</summary>
    public static Msg One(string c) => T($"category.{c}.one");

    public ProductDef P(string id) => _p.TryGetValue(id, out var p) ? p : throw new KeyNotFoundException("Unknown product " + id);
    public bool HasProduct(string id) => _p.ContainsKey(id);
    public FurnitureDef F(string id) => _f.TryGetValue(id, out var f) ? f : throw new KeyNotFoundException("Unknown furniture " + id);

    /// <summary>Reads all tables. The function gives the text of a file by its name, for example "products".</summary>
    public static GameData Load(Func<string, string> read)
    {
        var o = new JsonSerializerOptions { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };
        uint print = 2166136261;
        string Text(string name)
        {
            string s = read(name);
            foreach (char c in s) if (c != '\r') print = (print ^ c) * 16777619;
            return s;
        }
        X Table<X>(string name) => JsonSerializer.Deserialize<X>(Text(name), o) ?? throw new InvalidDataException($"The table {name} is empty");
        var d = new GameData
        {
            Products = Table<List<ProductDef>>("products"), Furniture = Table<List<FurnitureDef>>("furniture"), Building = Building.Parse(Text("building")), Economy = Table<Economy>("economy"), Staff = Table<StaffTable>("staff"),
            Trade = Table<SupplierTable>("suppliers"), Stories = Table<MarketTable>("market"), Names = Table<Names>("names"),
        };
        foreach (var p in d.Products) { d._p.Add(p.Id, p); p.Pack = Packing.Of(p); }
        foreach (var f in d.Furniture) d._f.Add(f.Id, f);
        d.Fingerprint = print;
        return d;
    }

    /// <summary>Adds the texts that stand in the tables of goods and furniture to the English language table, so that every text has an id and can be translated.</summary>
    public void AddTexts(Lang english)
    {
        foreach (var p in Products) english.Add($"product.{p.Id}", p.TaglineSource);
        foreach (var f in Furniture)
        {
            english.Add($"furniture.{f.Id}.name", f.NameSource);
            english.Add($"furniture.{f.Id}.in-text", string.Join(' ', f.NameSource.Split(' ').Select(w => w.Count(char.IsUpper) > 1 ? w : w.ToLowerInvariant())));
            english.Add($"furniture.{f.Id}.text", f.TextSource);
        }
    }

    /// <summary>Plain-language list of mistakes in the product table. Empty when it is fine.</summary>
    public static List<string> Validate(IReadOnlyList<ProductDef> products)
    {
        var bad = new List<string>();
        var seen = new HashSet<string>();
        for (int i = 0; i < products.Count; i++)
        {
            var p = products[i];
            string name = string.IsNullOrWhiteSpace(p.Id) ? $"product #{i}" : p.Id;
            if (string.IsNullOrWhiteSpace(p.Id)) bad.Add($"{name}: missing id");
            else if (!seen.Add(p.Id)) bad.Add($"{name}: duplicate id");
            if (!Categories.Contains(p.Category)) bad.Add($"{name}: unknown category '{p.Category}'");
            if (string.IsNullOrWhiteSpace(p.Brand)) bad.Add($"{name}: missing brand");
            if (string.IsNullOrWhiteSpace(p.Model)) bad.Add($"{name}: missing model");
            if (p.Price <= Taka.Zero) bad.Add($"{name}: price must be positive");
            if (p.WarrantyDays < 0) bad.Add($"{name}: warranty cannot be negative");
            if (p.Launch < 0 || p.Launch is > 0 and < 5) bad.Add($"{name}: comes too early to be shown first");
            if (p.Replaces != "" && (p.Launch == 0 || products.FirstOrDefault(q => q.Id == p.Replaces) is not { } old || old.Category != p.Category)) bad.Add($"{name}: takes the place of something that does not fit");
            if (p.PackSize < 1) bad.Add($"{name}: a carton must hold at least one");
            if (p.AccentHex.Length != 6 || !p.AccentHex.All(Uri.IsHexDigit)) bad.Add($"{name}: accent '{p.AccentHex}' is not a six-digit hex colour");
            if (p.BoxSizeCm.Length != 3) bad.Add($"{name}: box size needs width, height and depth");
            else foreach (float side in p.BoxSizeCm)
                if (!(side > 0 && side <= 120)) { bad.Add($"{name}: box side {side} cm is out of range"); break; }
        }
        return bad;
    }
}
