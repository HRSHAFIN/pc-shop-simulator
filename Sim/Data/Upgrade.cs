using System.Text.Json.Nodes;

namespace PCShop.Sim;

/// <summary>Brings saved games of older versions up to date. Each step knows only how things were stored at its time and works on the plain file, so later changes to the game cannot break it.
/// Whoever changes the saved state in a way that old files do not fit: raise <see cref="Now"/>, add a step, and put a save of the old kind into Tests/Shop.Tests/Saves.</summary>
public static class Upgrade
{
    /// <summary>The kind of state this version of the game writes.</summary>
    public const int Now = 2;

    public static string Bring(string json, GameData data)
    {
        var root = JsonNode.Parse(json)?.AsObject() ?? throw new InvalidDataException("The save is empty.");
        int version = root["Version"]?.GetValue<int>() ?? 1;
        if (version > Now) throw new NotSupportedException("The save comes from a newer version of the game.");
        if (version == Now) return json;
        if (version < 2) FromDollars(root, data);
        root["Version"] = Now;
        return root.ToJsonString();
    }

    // ---- 1 to 2: amounts were cents, reasons and states were English sentences

    /// <summary>One old cent in Taka.</summary>
    private const double Rate = 1.2;
    public static Taka FromCents(double cents) => Sim.Taka.Of(cents * Rate);
    private static readonly HashSet<string> Amounts = ["Cost", "Value", "Total", "Price", "Rival", "Budget", "Offer", "Paid", "Floor", "Due", "Tendered", "Wage", "Spent", "Cents", "Cash", "CostOfGoods", "StolenValue", "Left", "PerDay", "TaxDue", "Labour", "Deposit", "Parts"];
    private static readonly HashSet<string> AmountTables = ["Money", "SalesByCategory", "Prices"];
    private static readonly HashSet<string> ShopPrices = ["Price", "Rival", "Prices"];
    private static readonly Dictionary<string, string> Codes = new(StringComparer.Ordinal)
    {
        ["Not in stock"] = "stock", ["Sold out"] = "soldout", ["Nothing suitable"] = "unsuitable", ["Nothing in their budget"] = "budget", ["Too expensive"] = "price", ["Just looking"] = "looking", ["No help"] = "nohelp", ["Poor advice"] = "advice", ["Queue too long"] = "queue", ["Caught"] = "caught", ["Insulted"] = "insulted",
        ["It doesn't work at all."] = "dead", ["It keeps crashing."] = "crash", ["It was scratched when I opened it."] = "scratch", ["It isn't what I needed."] = "unfit", ["I changed my mind."] = "mind",
        ["Starter loan"] = "small", ["Business loan"] = "medium", ["Growth loan"] = "large", ["Emergency loan"] = "rescue",
    };
    private static string Code(string? text) => text == null ? "" : Codes.GetValueOrDefault(text, text);
    private static JsonNode Taka(JsonNode n, bool price) { var t = FromCents(n.GetValue<double>()); return JsonValue.Create((price ? t.Shop() : t).N); }

    private static void Convert(JsonNode? node)
    {
        if (node is JsonArray list) { foreach (var x in list) Convert(x); return; }
        if (node is not JsonObject o) return;
        foreach (var (name, value) in o.ToArray())
        {
            if (value is JsonObject table && AmountTables.Contains(name)) { foreach (var (k, v) in table.ToArray()) table[k] = Taka(v!, ShopPrices.Contains(name)); }
            else if (value is JsonValue v && Amounts.Contains(name) && v.GetValueKind() == System.Text.Json.JsonValueKind.Number) o[name] = Taka(v, false);
            else Convert(value);
        }
    }

    private static IEnumerable<JsonObject> All(JsonNode from, string list) => (from[list] as JsonArray)?.OfType<JsonObject>() ?? [];
    private static string Text(JsonObject o, string name) => o[name]?.GetValue<string>() ?? "";
    private static int Number(JsonObject o, string name) => o[name]?.GetValue<int>() ?? 0;

    private static void FromDollars(JsonObject root, GameData data)
    {
        Convert(root);
        foreach (var m in All(root, "Market"))
        {
            foreach (string price in new[] { "Price", "Rival" }) if (m[price] is { } p) m[price] = new Taka(p.GetValue<long>()).Shop().N;
            if (m["History"] is JsonArray days) for (int i = 0; i < days.Count; i++) days[i] = Taka(days[i]!, false);
        }
        foreach (var u in All(root, "Units"))
            u["Condition"] = (int)(u["Used"]?.GetValue<bool>() != true ? Condition.New : Text(u, "Supplier") switch { "secondlife" => Condition.Refurbished, "return" => Condition.Opened, _ => Condition.Used });
        foreach (var e in All(root, "Ledger")) { e["Amount"] = e["Cents"]?.DeepClone(); e.Remove("Cents"); }
        foreach (var l in All(root, "Loans")) { l["Id"] = Code(Text(l, "Name")); l.Remove("Name"); }
        foreach (var s in All(root, "SoldLog"))
        {
            s["Why"] = Code(Text(s, "Why"));
            s["Until"] = Number(s, "Day") + (data.Products.FirstOrDefault(p => p.Id == Text(s, "Product"))?.WarrantyDays ?? 365);
        }
        foreach (var c in All(root, "Customers"))
        {
            c["Reason"] = Code(Text(c, "Reason"));
            foreach (var w in All(c, "Wants"))
                if (Text(c, "Visit") == "return") { w["Why"] = Code(Text(w, "Fits")); w["Fits"] = ""; }
                else if (Text(c, "Visit") == "sell") { w["Story"] = Text(w, "Fits"); w["Fits"] = ""; }
        }
        foreach (var d in All(root, "Days").Append(root["Today"] as JsonObject).OfType<JsonObject>())
        {
            if (d["Lost"] is not JsonObject lost) continue;
            var now = new JsonObject();
            foreach (var (k, n) in lost) { var part = k.Split('|', 2); now[Code(part[0]) + (part.Length > 1 ? "|" + part[1] : "")] = n?.DeepClone(); }
            d["Lost"] = now;
        }
        foreach (var pc in All(root, "Pcs"))
        {
            string busy = Text(pc, "Busy");
            pc["Busy"] = busy == "" ? "" : busy.StartsWith("Install") ? "install" : busy.StartsWith("Scan") ? "scan" : "bench";
        }
        // Rounding every entry by itself leaves a difference of a few Taka: the account follows the books.
        if (All(root, "Days").LastOrDefault() is { } last && root["Today"] is JsonObject today)
            root["Cash"] = last["Cash"]!.GetValue<long>() + ((today["Money"] as JsonObject)?.Sum(m => m.Value!.GetValue<long>()) ?? 0);
        // People are paid by the new table; whoever is at work today has begun a run of days.
        foreach (var s in All(root, "Staff").Concat(All(root, "Applicants")))
        {
            if (Array.Exists(data.Staff.Roles, r => r.Id == Text(s, "Role"))) s["Wage"] = data.Staff.Wage(Text(s, "Role"), Number(s, "Skill"), Number(s, "Rank") > 0).N;
            if (s["Working"]?.GetValue<bool>() == true && Number(s, "Streak") == 0) s["Streak"] = 1;
        }
    }
}
