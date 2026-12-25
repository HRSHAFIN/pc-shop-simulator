namespace PCShop.Sim;

// Items, cartons and shelves.
public sealed partial class World
{
    public const int HandLimit = 8, HandRoom = 15;
    /// <summary>How much of a pair of hands one box takes: a chair fills them, of monitors or cases two will do.</summary>
    public static int Bulk(ProductDef p) => (p.W * p.H * p.D) switch { > 0.090f => HandRoom, > 0.025f => 6, > 0.014f => 3, _ => 1 };
    public int Load(Hand h) { int n = 0; foreach (int id in h.Units) n += Bulk(Data.P(U(id).Product)); return n; }
    /// <summary>Whether somebody can still take this box. Employees have a trolley.</summary>
    private bool CanCarry(int actor, Hand h, ProductDef p) => h.Units.Count < HandLimit && (h.Units.Count == 0 || actor > MaxPlayers || Load(h) + Bulk(p) <= HandRoom);

    /// <summary>The list that holds the ids of the items in a place.</summary>
    private List<int>? ListAt(Place at, int id) => at switch
    {
        Place.Lane => _lanes.TryGetValue(id, out var l) ? l.Lane.Units : null, Place.Carton => _cartons.GetValueOrDefault(id)?.Units, Place.Hand => HandOf(id).Units, Place.Basket => CustomerById(id)?.Basket,
        Place.Till => TillById(id)?.Units, Place.Parcel => WebById(id)?.Units, Place.Tray => TrayOf(id), _ => null,
    };

    private void Move(Unit u, Place to, int id)
    {
        ListAt(u.At, u.AtId)?.Remove(u.Id);
        u.At = to;
        u.AtId = id;
        ListAt(to, id)?.Add(u.Id);
        StockVersion++;
    }

    /// <summary>The item leaves the shop for good.</summary>
    private void Discard(Unit u)
    {
        ListAt(u.At, u.AtId)?.Remove(u.Id);
        u.At = Place.Gone;
        S.Units.Remove(u);
        _units.Remove(u.Id);
        StockVersion++;
    }

    private Unit NewUnit(string product, long cost, string supplier)
    {
        var u = new Unit { Id = NewId(), Product = product, Cost = cost, Supplier = supplier, At = Place.Lost };
        S.Units.Add(u);
        _units.Add(u.Id, u);
        return u;
    }

    // ---- shelves

    public static float LaneWidth(ProductDef p) => p.W + 0.012f;

    /// <summary>How many boxes fit in one lane: rows deep times boxes high.</summary>
    public (int Deep, int High) LaneFit(ShelfLevel level, ProductDef p) =>
        (Math.Clamp((int)((level.Depth + 0.002f) / (p.D + 0.004f)), 0, 12), Math.Clamp((int)((level.Clear - 0.01f) / p.H), 0, 4));

    public int Capacity(Furniture f, Lane l)
    {
        var (deep, high) = LaneFit(Data.F(f.Def).Levels[l.Level], Data.P(l.Product));
        return deep * high;
    }

    /// <summary>The shelves of this piece of furniture with room for a box of this product, counted from below.</summary>
    public int[] LevelsFor(FurnitureDef d, ProductDef p) => !d.HoldsStock || LaneWidth(p) > d.UsableWidth ? [] : [.. Enumerable.Range(0, d.Levels.Count).Where(i => LaneFit(d.Levels[i], p) is ( > 0, > 0))];

    /// <summary>The cheapest furniture that has room for this product, when nothing in the shop has any. Otherwise null.</summary>
    public FurnitureDef? MissingShelf(ProductDef p) => S.Furniture.Exists(f => LevelsFor(Data.F(f.Def), p).Length > 0) ? null : ShelfFor(p);
    private FurnitureDef? ShelfFor(ProductDef p) => Data.Furniture.Where(d => LevelsFor(d, p).Length > 0).MinBy(d => d.PriceCents);

    /// <summary>Tells where a box goes that is too big for the shelf somebody aims at.</summary>
    private string Elsewhere(FurnitureDef d, ProductDef p) => LevelsFor(d, p).Length > 0 ? " The lowest one has room." : ShelfFor(p) is { } other ? $" It fits on a {other.Name.ToLowerInvariant()}." : "";

    /// <summary>Where a box would go when aiming at x on a shelf: an existing lane, or a gap for a new one.</summary>
    public (Lane? Lane, float X, string? Refusal) FindSpot(Furniture f, int level, float x, ProductDef p)
    {
        var def = Data.F(f.Def);
        if (!def.HoldsStock || level < 0 || level >= def.Levels.Count) return (null, 0, "Goods cannot go there.");
        var (deep, high) = LaneFit(def.Levels[level], p);
        if (deep * high == 0) return (null, 0, $"{p.Model} is too {(high == 0 ? "tall" : "deep")} for this shelf.{Elsewhere(def, p)}");
        float w = LaneWidth(p);
        if (w > def.UsableWidth) return (null, 0, $"{p.Model} is too wide for this shelf.{Elsewhere(def, p)}");
        Lane? near = null;
        float best = 0.12f;
        foreach (var l in f.Lanes)
        {
            if (l.Level != level) continue;
            float lw = LaneWidth(Data.P(l.Product));
            float away = x < l.X ? l.X - x : x > l.X + lw ? x - l.X - lw : 0;
            if (l.Product == p.Id && away < best && l.Units.Count < Capacity(f, l)) { near = l; best = away; }
            else if (l.Product != p.Id && away == 0 && l.Units.Count == 0) return (null, 0, "This spot is labelled for something else. Clear the label first.");
        }
        if (near != null) return (near, near.X, null);
        // Slide the new lane into the nearest gap.
        float want = Math.Clamp(x - w / 2, 0, def.UsableWidth - w), found = -1, dist = 0.45f;
        foreach (float c in Gaps(f, level, w, def.UsableWidth, want))
            if (Math.Abs(c - want) < dist) { found = c; dist = Math.Abs(c - want); }
        return found < 0 ? (null, 0, "No room here.") : (null, found, null);
    }

    private IEnumerable<float> Gaps(Furniture f, int level, float w, float total, float want)
    {
        var lanes = f.Lanes.Where(l => l.Level == level).OrderBy(l => l.X).ThenBy(l => l.Id).ToList();
        float at = 0;
        for (int i = 0; i <= lanes.Count; i++)
        {
            float end = i < lanes.Count ? lanes[i].X : total;
            if (end - at >= w - 0.0005f) yield return Math.Clamp(want, at, Math.Max(at, end - w));
            if (i < lanes.Count) at = lanes[i].X + LaneWidth(Data.P(lanes[i].Product));
        }
    }

    private Lane LaneFor(Furniture f, int level, float x, ProductDef p, Lane? existing)
    {
        if (existing != null) return existing;
        var lane = new Lane { Id = NewId(), Level = level, X = x, Product = p.Id };
        f.Lanes.Add(lane);
        _lanes.Add(lane.Id, (lane, f));
        _labels++;
        if (!S.Prices.ContainsKey(p.Id)) S.Prices[p.Id] = Det.ShopPrice(_market[p.Id].Price);
        return lane;
    }

    /// <summary>Finds shelf room for a product: first lanes already labelled for it, then nothing. Used by staff and for goods left behind.</summary>
    private Lane? LaneWithRoom(string product)
    {
        foreach (var f in S.Furniture)
            foreach (var l in f.Lanes)
                if (l.Product == product && l.Units.Count < Capacity(f, l)) return l;
        return null;
    }

    /// <summary>Where goods can go: a labelled lane with room, or (when allowed) a fresh spot, preferably beside similar products.</summary>
    public (Furniture F, int Level, float X)? ShelfSpace(ProductDef p, bool newLane)
    {
        bool labelled = false;
        foreach (var f in S.Furniture)
            foreach (var l in f.Lanes)
                if (l.Product == p.Id) { labelled = true; if (l.Units.Count < Capacity(f, l)) return (f, l.Level, l.X + 0.02f); }
        if (!newLane || labelled || NoSpaceFor(p.Id)) return null;
        float need = LaneWidth(p);
        foreach (var f in S.Furniture.OrderByDescending(f => f.Lanes.Count(l => Data.P(l.Product).Category == p.Category)).ThenBy(f => f.Lanes.Count).ThenBy(f => f.Id))
        {
            var d = Data.F(f.Def);
            if (!d.HoldsStock || need > d.UsableWidth) continue;
            for (int level = 0; level < d.Levels.Count; level++)
            {
                var (deep, high) = LaneFit(d.Levels[level], p);
                if (deep * high == 0) continue;
                foreach (float x in Gaps(f, level, need, d.UsableWidth, 0)) return (f, level, x + need / 2);
            }
        }
        _noSpace.Add(p.Id);
        return null;
    }

    private readonly HashSet<string> _noSpace = [];
    private (int, int) _noSpaceFor;
    /// <summary>Counts label changes, so that remembered answers are never out of date.</summary>
    private int _labels;

    /// <summary>Remembers products that did not fit until shelves or labels change.</summary>
    private bool NoSpaceFor(string product)
    {
        var now = (LayoutVersion, _labels);
        if (now != _noSpaceFor) { _noSpaceFor = now; _noSpace.Clear(); }
        return _noSpace.Contains(product);
    }

    public void PutAwaySomewhere(Unit u)
    {
        if (LaneWithRoom(u.Product) is { } lane) { Move(u, Place.Lane, lane.Id); return; }
        foreach (var c in S.Cartons)
            if (c.Product == u.Product && c.Holder == 0 && c.Units.Count < Data.P(u.Product).PackSize) { Move(u, Place.Carton, c.Id); return; }
        var (x, z) = FreeDropSpot(Data.P(u.Product));
        var k = new Carton { Id = NewId(), Product = u.Product, Supplier = u.Supplier };
        S.Cartons.Add(k);
        _cartons.Add(k.Id, k);
        Stand(k, x, z);
        Move(u, Place.Carton, k.Id);
    }

    /// <summary>Items the shop owns and could still sell, wherever they are inside.</summary>
    public int Owned(string product) { int n = 0; foreach (var u in S.Units) if (u.Product == product && u.At is Place.Lane or Place.Carton or Place.Hand or Place.Tray && u.Product == product && u.Reserved == 0) n++; return n; }
    public int OnShelf(string product) { int n = 0; foreach (var f in S.Furniture) foreach (var l in f.Lanes) if (l.Product == product) foreach (int id in l.Units) if (U(id).Reserved == 0) n++; return n; }
    public int Ordered(string product) { int n = 0; foreach (var o in S.Orders) if (!o.Arrived) foreach (var l in o.Lines) if (l.Product == product) n += l.Qty; return n; }

    // ---- cartons

    /// <summary>Half sizes of a carton on the floor, along x and z.</summary>
    private (float X, float Z) HalfSize(Carton k) { var p = Data.P(k.Product).Pack; return (k.Rot & 1) == 0 ? (p.W / 2, p.D / 2) : (p.D / 2, p.W / 2); }

    /// <summary>Top of whatever carton is under this spot, or 0 for the floor. Only cartons lower than the limit count.</summary>
    public float StackTop(ProductDef p, float x, float z, int rot, int ignore = 0, float below = float.MaxValue)
    {
        var (hx, hz) = (rot & 1) == 0 ? (p.Pack.W / 2, p.Pack.D / 2) : (p.Pack.D / 2, p.Pack.W / 2);
        float top = 0;
        foreach (var k in S.Cartons)
        {
            if (k.Id == ignore || k.Holder != 0 || k.Rack != 0 || k.Y >= below) continue;
            var (ax, az) = HalfSize(k);
            if (Math.Abs(k.X - x) < hx + ax - 0.004f && Math.Abs(k.Z - z) < hz + az - 0.004f) top = Math.Max(top, k.Y + Data.P(k.Product).Pack.H);
        }
        return top;
    }

    /// <summary>Stands a carton on the floor or on top of the cartons already there.</summary>
    private void Stand(Carton k, float x, float z, int rot = 0)
    {
        k.Holder = 0; k.Rack = 0; k.X = x; k.Z = z; k.Rot = rot & 3;
        k.Y = StackTop(Data.P(k.Product), x, z, k.Rot, k.Id);
        Nav.MarkCartons(S, Data);
        StockVersion++;
    }

    /// <summary>A place in the back rooms where a carton is not in anybody's way.</summary>
    private (float X, float Z) StoreRoomSpot(ProductDef p)
    {
        (float X, float Z) best = (float.NaN, 0);
        float low = 1.2f;
        for (float z = -9.3f; z > -13; z -= 0.6f)
            for (float x = -0.5f; x < 4.5f; x += 0.7f)
                if (DropProblem(p, x, z, 0) == null && Nav.Free(x, z) && StackTop(p, x, z, 0) is var top && top < low) { low = top; best = (x, z); }
        return best;
    }

    /// <summary>Lets cartons drop when one below them was taken away.</summary>
    private void Settle()
    {
        Nav.MarkCartons(S, Data);
        List<Carton>? up = null;
        foreach (var k in S.Cartons) if (k.Y > 0 && k.Holder == 0 && k.Rack == 0) (up ??= []).Add(k);
        if (up == null) return;
        up.Sort((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.Id.CompareTo(b.Id));
        foreach (var k in up) k.Y = StackTop(Data.P(k.Product), k.X, k.Z, k.Rot, k.Id, k.Y);
    }

    /// <summary>Why a carton cannot be put down here, or null.</summary>
    public string? DropProblem(ProductDef p, float x, float z, int rot)
    {
        var (hx, hz) = (rot & 1) == 0 ? (p.Pack.W / 2, p.Pack.D / 2) : (p.Pack.D / 2, p.Pack.W / 2);
        foreach (var f in S.Furniture)
        {
            var d = Data.F(f.Def);
            if (d.Walkable) continue;
            var (x0, z0, x1, z1) = Nav.Footprint(f, d);
            if (x + hx > x0 + 0.01f && x - hx < x1 - 0.01f && z + hz > z0 + 0.01f && z - hz < z1 - 0.01f) return $"The {d.Name.ToLowerInvariant()} is in the way.";
        }
        bool room = z - hz > 0.28f && z + hz < 3.3f && x - hx > -13f && x + hx < 5.4f; // the pavement
        foreach (var r in Data.Building.RoomsAt(S.Stage)) room |= x - hx > r.X0 + 0.01f && x + hx < r.X1 - 0.01f && z - hz > r.Z0 + 0.01f && z + hz < r.Z1 - 0.01f;
        if (!room) return "Too close to the wall.";
        return StackTop(p, x, z, rot) + p.Pack.H > 1.95f ? "That stack is high enough." : null;
    }

    private string? PickCarton(int actor, in Cmd c, bool apply)
    {
        if (!_cartons.TryGetValue(c.A, out var k)) return "That carton is gone.";
        if (k.Holder != 0) return k.Holder == actor ? "You already have it." : "Someone else is carrying it.";
        var h = HandOf(actor);
        if (h.Carton != 0) return "Your hands are full.";
        if (h.Units.Count > 0) return "Put down what you are holding first.";
        if (!apply) return null;
        k.Holder = actor;
        k.Rack = 0;
        k.Y = 0;
        h.Carton = k.Id;
        Settle();
        StockVersion++;
        Say("pick", k.Id, actor);
        Notice(k, actor);
        return null;
    }

    private string? DropCarton(int actor, in Cmd c, bool apply)
    {
        var h = HandOf(actor);
        if (h.Carton == 0) return "You are not carrying a carton.";
        var k = _cartons[h.Carton];
        var p = Data.P(k.Product);
        // Staff may squeeze a carton in anywhere inside; players see where it goes and get a clear answer.
        if (actor > MaxPlayers ? !Nav.Inside(c.X, c.Z) : DropProblem(p, c.X, c.Z, c.A) is not null) return DropProblem(p, c.X, c.Z, c.A) ?? "Not there.";
        if (!apply) return null;
        Stand(k, c.X, c.Z, c.A);
        h.Carton = 0;
        Say("drop", k.Id, actor, c.X, c.Z);
        return null;
    }

    public const int SlotsPerLevel = 3;
    /// <summary>Cartons stand with their short side to the front of the rack.</summary>
    public const float RackSlotWidth = 0.46f;
    public bool SlotFree(int rack, int slot) { foreach (var k in S.Cartons) if (k.Rack == rack && k.Slot == slot) return false; return true; }

    private string? RackCarton(int actor, in Cmd c, bool apply)
    {
        var h = HandOf(actor);
        if (h.Carton == 0) return "You are not carrying a carton.";
        if (FurnitureById(c.A) is not { } f || Data.F(f.Def).Kind != "rack") return "Cartons go on a stock rack.";
        if (c.B < 0 || c.B >= Data.F(f.Def).Levels.Count * SlotsPerLevel) return "Not there.";
        if (!SlotFree(c.A, c.B)) return "That space is taken.";
        var size = Data.P(_cartons[h.Carton].Product).Pack;
        if (size.H > Data.F(f.Def).Levels[c.B / SlotsPerLevel].Clear) return "This carton is too tall for the rack.";
        if (size.D > RackSlotWidth || size.W > 0.72f) return "This carton is too big for the rack.";
        if (!apply) return null;
        var k = _cartons[h.Carton];
        k.Holder = 0; k.Rack = c.A; k.Slot = c.B;
        h.Carton = 0;
        StockVersion++;
        Say("drop", k.Id, actor);
        return null;
    }

    /// <summary>Puts one box from the carried carton on a shelf. A furniture, B level, X position.</summary>
    private string? StockUnit(int actor, in Cmd c, bool apply)
    {
        var h = HandOf(actor);
        if (h.Carton == 0) return "Pick up a carton first.";
        var k = _cartons[h.Carton];
        if (k.Units.Count == 0) return "The carton is empty.";
        if (FurnitureById(c.A) is not { } f) return "Goods cannot go there.";
        var p = Data.P(k.Product);
        var (lane, x, no) = FindSpot(f, c.B, c.X, p);
        if (no != null || !apply) return no;
        lane = LaneFor(f, c.B, x, p, lane);
        Move(U(k.Units[^1]), Place.Lane, lane.Id);
        Count("stocked");
        Say("stock", lane.Id, actor);
        return null;
    }

    private string? BinCarton(int actor, in Cmd c, bool apply)
    {
        var h = HandOf(actor);
        int id = c.A != 0 ? c.A : h.Carton;
        if (!_cartons.TryGetValue(id, out var k)) return "Nothing to throw away.";
        if (k.Units.Count > 0) return "There is still stock in this carton.";
        if (!apply) return null;
        RemoveCarton(k);
        Say("bin", id, actor);
        return null;
    }

    private void RemoveCarton(Carton k)
    {
        foreach (var h in S.Hands) if (h.Carton == k.Id) h.Carton = 0;
        S.Cartons.Remove(k);
        _cartons.Remove(k.Id);
        Settle();
        StockVersion++;
    }

    // ---- single items in the hand

    private string? TakeUnit(int actor, in Cmd c, bool apply)
    {
        var h = HandOf(actor);
        if (h.Carton != 0) return "Put the carton down first.";
        List<int> from;
        if (_lanes.TryGetValue(c.A, out var l)) from = l.Lane.Units;
        else if (_cartons.TryGetValue(c.A, out var k)) { if (k.Holder != 0) return "Someone is carrying that carton."; from = k.Units; }
        else return "Nothing to take here.";
        if (from.Count == 0) return "Empty.";
        int pick = c.B != 0 ? from.IndexOf(c.B) : from.Count - 1;
        if (pick < 0) return "That item is gone.";
        var u = U(from[pick]);
        if (!CanCarry(actor, h, Data.P(u.Product))) return "You cannot carry more.";
        if (!apply) return null;
        Move(u, Place.Hand, actor);
        Say("take", u.Id, actor);
        return null;
    }

    /// <summary>Puts the last picked item (or item C) on a shelf. A furniture, B level, X position.</summary>
    private string? PutUnit(int actor, in Cmd c, bool apply)
    {
        var h = HandOf(actor);
        if (h.Units.Count == 0) return "Your hands are empty.";
        int id = c.C != 0 && h.Units.Contains(c.C) ? c.C : h.Units[^1];
        if (FurnitureById(c.A) is not { } f) return "Goods cannot go there.";
        var u = U(id);
        var p = Data.P(u.Product);
        var (lane, x, no) = FindSpot(f, c.B, c.X, p);
        if (no != null || !apply) return no;
        lane = LaneFor(f, c.B, x, p, lane);
        Move(u, Place.Lane, lane.Id);
        Say("stock", lane.Id, actor);
        return null;
    }

    private string? PutInCarton(int actor, in Cmd c, bool apply)
    {
        var h = HandOf(actor);
        if (h.Units.Count == 0) return "Your hands are empty.";
        if (!_cartons.TryGetValue(c.A, out var k)) return "That carton is gone.";
        int id = 0;
        foreach (int u in h.Units) if (U(u).Product == k.Product) id = u;
        if (id == 0) return "This carton is for " + Data.P(k.Product).Name + ".";
        if (k.Units.Count >= Data.P(k.Product).PackSize) return "The carton is full.";
        if (!apply) return null;
        Move(U(id), Place.Carton, k.Id);
        return null;
    }

    private string? ClearLane(in Cmd c, bool apply)
    {
        if (!_lanes.TryGetValue(c.A, out var l)) return "No label here.";
        if (l.Lane.Units.Count > 0) return "Take the goods off first.";
        if (!apply) return null;
        l.Unit.Lanes.Remove(l.Lane);
        _lanes.Remove(c.A);
        _labels++;
        StockVersion++;
        return null;
    }

    // ---- prices

    /// <summary>What a shopper pays now, after any sale.</summary>
    public long PriceOf(string product)
    {
        long p = S.Prices.TryGetValue(product, out long v) ? v : Det.ShopPrice(_market[product].Price);
        int off = S.Sale.GetValueOrDefault(product);
        return off == 0 ? p : Math.Max(1, (long)Math.Round(p * (100 - off) / 100.0));
    }

    /// <summary>Whether a carton holds used parts. Suppliers never mix them with new ones.</summary>
    public bool HasUsed(Carton k) => k.Units.Count > 0 && U(k.Units[0]).Used;

    /// <summary>Used goods cost less than new ones, in percent.</summary>
    public const int UsedOff = 20;

    /// <summary>What this very item costs: the price of the product, less for a used one.</summary>
    public long PriceFor(Unit u) { long p = PriceOf(u.Product); return u.Used ? Math.Max(1, (long)Math.Round(p * (100 - UsedOff) / 100.0)) : p; }

    private string? SetPrice(in Cmd c, bool apply)
    {
        if (!Data.HasProduct(c.S)) return "Unknown product.";
        if (c.N < 1) return "A price must be above zero.";
        if (c.N > 2_000_000) return "That price is too high.";
        if (apply) { S.Prices[c.S] = c.N; Count("priced"); StockVersion++; Say("price", 0, 0, 0, 0, c.S, c.N); }
        return null;
    }

    private string? SetSale(in Cmd c, bool apply)
    {
        if (!Data.HasProduct(c.S)) return "Unknown product.";
        if (c.A is < 0 or > 70) return "Choose a discount from 0 to 70 percent.";
        if (!apply) return null;
        if (c.A == 0) S.Sale.Remove(c.S); else S.Sale[c.S] = c.A;
        StockVersion++;
        Say("price", 0, 0, 0, 0, c.S);
        return null;
    }
}
