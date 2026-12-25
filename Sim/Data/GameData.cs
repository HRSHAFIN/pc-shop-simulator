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
    public string Tagline { get; set; } = "";
    /// <summary>Retail box size in centimetres: width, height, depth.</summary>
    public float[] BoxSizeCm { get; set; } = [];
    public long BasePriceCents { get; set; }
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
    public string Name { get; set; } = "";
    public string Model { get; set; } = "";
    /// <summary>shelf, cabinet, table, rack, counter, service, bench, packing, jobs, desk, seat, demo or decor.</summary>
    public string Kind { get; set; } = "";
    public string Group { get; set; } = "";
    public string Text { get; set; } = "";
    public float W { get; set; }
    public float D { get; set; }
    public float H { get; set; }
    public long PriceCents { get; set; }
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
}

public sealed class GameData
{
    public required IReadOnlyList<ProductDef> Products { get; init; }
    public required IReadOnlyList<FurnitureDef> Furniture { get; init; }
    public required Building Building { get; init; }
    private readonly Dictionary<string, ProductDef> _p = [];
    private readonly Dictionary<string, FurnitureDef> _f = [];

    public static readonly string[] Categories =
    [
        "cpu", "gpu", "motherboard", "ram", "ssd", "hdd", "psu", "case", "cooler", "fan", "paste", "monitor", "keyboard", "mouse", "mousepad", "headset", "speaker", "microphone", "webcam",
        "controller", "networking", "ups", "cable", "adapter", "accessory", "chair", "laptop", "mobile", "desktop",
    ];

    public static string CategoryName(string c) => c switch
    {
        "cpu" => "Processors", "gpu" => "Graphics cards", "motherboard" => "Motherboards", "ram" => "Memory", "ssd" => "SSD storage", "hdd" => "Hard drives", "psu" => "Power supplies", "case" => "Cases",
        "cooler" => "CPU cooling", "fan" => "Fans", "paste" => "Thermal paste", "monitor" => "Monitors", "keyboard" => "Keyboards", "mouse" => "Mice", "mousepad" => "Mouse pads", "headset" => "Headsets",
        "speaker" => "Speakers", "microphone" => "Microphones", "webcam" => "Webcams", "controller" => "Controllers", "networking" => "Networking", "ups" => "Battery backup", "cable" => "Cables",
        "adapter" => "Adapters", "accessory" => "Accessories", "chair" => "Chairs", "laptop" => "Laptops", "mobile" => "Laptop parts", "desktop" => "Desktop PCs", "custompc" => "Custom PCs", "service" => "Services", _ => c,
    };

    /// <summary>The name of a category inside a sentence: "power supplies", but "SSD storage" and "desktop PCs".</summary>
    public static string InText(string c) => string.Join(' ', CategoryName(c).Split(' ').Select(w => w.Count(char.IsUpper) > 1 ? w : w.ToLowerInvariant()));

    /// <summary>The thing itself in a sentence: "a graphics card".</summary>
    public static string One(string c) => c switch
    {
        "cpu" => "a processor", "gpu" => "a graphics card", "motherboard" => "a motherboard", "ram" => "some memory", "ssd" => "an SSD", "hdd" => "a hard drive", "psu" => "a power supply", "case" => "a PC case",
        "cooler" => "a CPU cooler", "fan" => "some fans", "paste" => "thermal paste", "monitor" => "a monitor", "keyboard" => "a keyboard", "mouse" => "a mouse", "mousepad" => "a mouse pad", "headset" => "a headset",
        "speaker" => "speakers", "microphone" => "a microphone", "webcam" => "a webcam", "controller" => "a controller", "networking" => "network gear", "ups" => "a battery backup", "cable" => "a cable",
        "adapter" => "an adapter", "accessory" => "an accessory", "chair" => "a chair", "laptop" => "a laptop", "mobile" => "a part for a laptop", "desktop" => "a ready-made PC", "custompc" => "a custom PC", _ => c,
    };

    public ProductDef P(string id) => _p.TryGetValue(id, out var p) ? p : throw new KeyNotFoundException("Unknown product " + id);
    public bool HasProduct(string id) => _p.ContainsKey(id);
    public FurnitureDef F(string id) => _f.TryGetValue(id, out var f) ? f : throw new KeyNotFoundException("Unknown furniture " + id);

    public static GameData Load(string products, string furniture, string building)
    {
        var o = new JsonSerializerOptions { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };
        var d = new GameData
        {
            Products = JsonSerializer.Deserialize<List<ProductDef>>(products, o)!, Furniture = JsonSerializer.Deserialize<List<FurnitureDef>>(furniture, o)!, Building = Building.Parse(building),
        };
        foreach (var p in d.Products) { d._p.Add(p.Id, p); p.Pack = Packing.Of(p); }
        foreach (var f in d.Furniture) d._f.Add(f.Id, f);
        return d;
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
            if (p.BasePriceCents <= 0) bad.Add($"{name}: price must be positive");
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
