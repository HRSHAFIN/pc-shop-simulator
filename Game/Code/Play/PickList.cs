using PCShop.Sim;

namespace PCShop.Play;

/// <summary>Things to fetch from the shelves and the stock room, shown on screen while walking. Belongs to a workbench job or an online order.</summary>
public sealed class PickList(string title, List<string> products, int bench, int order)
{
    public readonly string Title = title;
    public readonly int Bench = bench, Order = order;
    public readonly List<(string Product, int Qty)> Lines = [.. products.GroupBy(p => p).Select(g => (g.Key, g.Count()))];

    /// <summary>How many of this are already in the player's hands or where they are needed.</summary>
    public int Got(World w, int me, string product)
    {
        int n = w.HandOf(me).Units.Count(u => w.HasUnit(u) && w.U(u).Product == product);
        if (Order != 0) n += w.WebById(Order)?.Units.Count(u => w.HasUnit(u) && w.U(u).Product == product) ?? 0;
        if (Bench != 0)
        {
            n += w.TrayOf(Bench).Count(u => w.U(u).Product == product);
            n += w.PcOn(Bench)?.Parts.Count(p => w.HasUnit(p.Unit) && w.U(p.Unit).Product == product) ?? 0;
        }
        return n;
    }

    /// <summary>True when the work it was for has moved on.</summary>
    public bool Over(World w, int me) => Order != 0 ? w.WebById(Order) is not { Status: "packing" } o || o.Units.Count >= o.Lines.Sum(l => l.Qty) : w.PcOn(Bench) == null || Lines.All(l => w.HandOf(me).Units.All(u => !w.HasUnit(u) || w.U(u).Product != l.Product) && Got(w, me, l.Product) >= l.Qty);

    /// <summary>Where an item can be found, in words.</summary>
    public static string Where(World w, string product)
    {
        foreach (var f in w.S.Furniture) if (f.Lanes.Exists(l => l.Product == product && l.Units.Count > 0)) return T("hands.on-a", w.Data.F(f.Def).InText);
        foreach (var k in w.S.Cartons) if (k.Product == product && k.Units.Count > 0) return k.Rack != 0 ? T("hands.in-a-carton-on-the-2") : T("hands.in-a-carton-on-the");
        return T("hands.not-in-stock");
    }
}
