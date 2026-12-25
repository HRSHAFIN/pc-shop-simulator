namespace PCShop.Sim;

// Furniture, rooms and the starting shop.
public sealed partial class World
{
    public readonly record struct Spot(float X, float Z, float DirX, float DirZ);

    private readonly Dictionary<int, List<Spot>> _queueSpots = [];
    private int _queueVersion = -1;

    /// <summary>Places where a shopper can stand to look at a piece of furniture.</summary>
    public List<Spot> SpotsOf(Furniture f)
    {
        var d = Data.F(f.Def);
        var list = new List<Spot>();
        if (d.Walkable) return list;
        int sides = d.Levels.Exists(l => l.Side < 0) ? 2 : 1, across = d.W >= 1.1f ? 2 : 1;
        for (int s = 0; s < sides; s++)
            for (int i = 0; i < across; i++)
            {
                int side = s == 0 ? 1 : -1;
                var (x, z) = Nav.Local(f, across == 1 ? 0 : (i == 0 ? -0.25f : 0.25f) * d.W, side * (d.D / 2 + 0.42f));
                var (fx, fz) = Nav.Facing(f, side);
                list.Add(new Spot(x, z, -fx, -fz));
            }
        return list;
    }

    /// <summary>Where the person behind a counter, bench or table stands.</summary>
    public Spot WorkSpot(Furniture f)
    {
        var d = Data.F(f.Def);
        int side = d.Kind is "counter" or "service" ? -1 : 1;
        var (x, z) = Nav.Local(f, 0, side * (d.D / 2 + 0.36f));
        var (fx, fz) = Nav.Facing(f, side);
        return new Spot(x, z, -fx, -fz);
    }

    public List<Spot> QueueSpots(int till)
    {
        if (_queueVersion != LayoutVersion) { _queueSpots.Clear(); _queueVersion = LayoutVersion; }
        if (_queueSpots.TryGetValue(till, out var q)) return q;
        q = [];
        if (FurnitureById(till) is { } f)
        {
            var d = Data.F(f.Def);
            var (dx, dz) = Nav.Facing(f);
            var (x, z) = Nav.Local(f, 0, d.D / 2 + 0.42f);
            q.Add(new Spot(x, z, -dx, -dz));
            const float gap = 0.68f;
            while (q.Count < 9)
            {
                bool placed = false;
                foreach (var (tx, tz) in new[] { (dx, dz), (dz, -dx), (-dz, dx) })
                {
                    float nx = x + tx * gap, nz = z + tz * gap;
                    if (!Nav.Free(nx, nz) || !Nav.Free(x + tx * gap / 2, z + tz * gap / 2) || nz > -0.3f || q.Exists(s => (s.X - nx) * (s.X - nx) + (s.Z - nz) * (s.Z - nz) < 0.3f)) continue;
                    q.Add(new Spot(nx, nz, -tx, -tz));
                    (x, z, dx, dz) = (nx, nz, tx, tz);
                    placed = true;
                    break;
                }
                if (!placed) break;
            }
        }
        return _queueSpots[till] = q;
    }

    private static float Snap(float v) => MathF.Round(v * 20) / 20f;

    /// <summary>Why a piece of furniture cannot stand here, or null when it can. Changes nothing.</summary>
    public string? PlaceProblem(string def, float x, float z, int rot, int moving = 0)
    {
        var d = Data.F(def);
        var t = new Furniture { Id = moving == 0 ? -1 : moving, Def = def, X = Snap(x), Z = Snap(z), Rot = rot & 3 };
        var (x0, z0, x1, z1) = Nav.Footprint(t, d);
        bool room = false;
        foreach (var r in Data.Building.RoomsAt(S.Stage))
            if (x0 >= r.X0 - 0.011f && x1 <= r.X1 + 0.011f && z0 >= r.Z0 - 0.011f && z1 <= r.Z1 + 0.011f) room = true;
        if (!room) return "It must stand fully inside one room.";
        if (d.Wall)
        {
            // Hung with its back on a wall, away from openings.
            var (bx, bz) = Nav.Local(t, 0, -d.D / 2 - 0.12f);
            if (Nav.Inside(bx, bz)) return "Hang this on a wall.";
            foreach (var o in Data.Building.OpeningsAt(S.Stage))
            {
                bool along = (t.Rot & 1) == 0 == (o.Axis == "x");
                float at = o.Axis == "x" ? t.Z : t.X, a = o.Axis == "x" ? t.X : t.Z;
                if (along && Math.Abs(at - o.At) < 0.4f && a + d.W / 2 > o.A0 && a - d.W / 2 < o.A1) return "There is an opening here.";
            }
        }
        foreach (var f in S.Furniture)
        {
            if (f.Id == moving) continue;
            var fd = Data.F(f.Def);
            if (d.Wall != fd.Wall || (d.Walkable && !d.Wall) != (fd.Walkable && !fd.Wall)) continue;
            var (a0, b0, a1, b1) = Nav.Footprint(f, fd);
            if (x0 < a1 - 0.011f && x1 > a0 + 0.011f && z0 < b1 - 0.011f && z1 > b0 + 0.011f) return $"The {fd.Name.ToLowerInvariant()} is in the way.";
        }
        if (d.Walkable && !d.Wall) return null;
        foreach (var k in Data.Building.FixturesAt(S.Stage))
        {
            if (k.W <= 0) continue;
            bool side = (k.Rot & 1) == 1;
            float cx = k.X + (k.Rot == 1 ? k.D / 2 : k.Rot == 3 ? -k.D / 2 : 0), cz = k.Z + (k.Rot == 0 ? k.D / 2 : k.Rot == 2 ? -k.D / 2 : 0), hw = (side ? k.D : k.W) / 2, hd = (side ? k.W : k.D) / 2;
            if (x0 < cx + hw && x1 > cx - hw && z0 < cz + hd && z1 > cz - hd) return $"The {k.Name} must stay free.";
        }
        if (d.Walkable) return null;
        if (x1 > 0.45f && x0 < 2.75f && z1 > -1.3f) return "Keep the entrance clear.";
        foreach (var k in S.Cartons)
            if (k.Holder == 0 && k.Rack == 0 && k.X > x0 - 0.15f && k.X < x1 + 0.15f && k.Z > z0 - 0.15f && k.Z < z1 + 0.15f) return "A carton is in the way.";
        Nav.Rebuild(S, Data, t, moving);
        string? bad = null;
        foreach (var f in S.Furniture)
        {
            if (f.Id == moving) continue;
            bad = Blocked(f);
            if (bad != null) break;
        }
        bad ??= Blocked(t);
        Nav.Rebuild(S, Data);
        return bad;
    }

    private string? Blocked(Furniture f)
    {
        var d = Data.F(f.Def);
        if (d.Walkable || d.Kind is "decor" or "demo" or "try") return null;
        if (d.Kind is "counter" or "service")
        {
            var w = WorkSpot(f);
            if (!Nav.CanReach(w.X, w.Z)) return $"Nobody could get behind the {d.Name.ToLowerInvariant()}.";
        }
        foreach (var s in SpotsOf(f))
            if (Nav.CanReach(s.X, s.Z)) return null;
        return $"The {d.Name.ToLowerInvariant()} could not be reached.";
    }

    private string? BuyFurniture(in Cmd c, bool apply)
    {
        string id = c.S;
        if (!Data.Furniture.Any(f => f.Id == id)) return "Unknown furniture.";
        var d = Data.F(id);
        if (d.UnlockLevel > S.Level && !S.Sandbox) return $"Unlocks at level {d.UnlockLevel}.";
        if (d.PriceCents > S.Cash) return $"You need {Det.Money(d.PriceCents)}.";
        if (PlaceProblem(id, c.X, c.Z, c.A) is { } no) return no;
        if (!apply) return null;
        Pay(d.PriceCents, "furniture", d.Name);
        AddFurniture(id, c.X, c.Z, c.A);
        Say("built", S.Furniture[^1].Id, 0, c.X, c.Z);
        Count("furniture");
        RouteAgain();
        return null;
    }

    private Furniture AddFurniture(string def, float x, float z, int rot)
    {
        var f = new Furniture { Id = NewId(), Def = def, X = Snap(x), Z = Snap(z), Rot = rot & 3 };
        S.Furniture.Add(f);
        _furniture.Add(f.Id, f);
        if (Data.F(def).Kind is "counter" or "service") S.Tills.Add(new Till { Id = f.Id });
        LayoutChanged();
        return f;
    }

    private bool InUse(Furniture f, out string why)
    {
        why = "";
        if (TillById(f.Id) is { } t && (t.Customer != 0 || t.Queue.Count > 0)) why = "Customers are waiting here.";
        else if (S.WebOrders.Exists(o => o.Table == f.Id && o.Status == "packing")) why = "Finish packing first.";
        return why != "";
    }

    private string? MoveFurniture(in Cmd c, bool apply)
    {
        if (FurnitureById(c.A) is not { } f) return "That is gone.";
        if (InUse(f, out string why)) return why;
        if (PlaceProblem(f.Def, c.X, c.Z, c.B, f.Id) is { } no) return no;
        if (!apply) return null;
        f.X = Snap(c.X); f.Z = Snap(c.Z); f.Rot = c.B & 3;
        LayoutChanged();
        Say("moved", f.Id, 0, f.X, f.Z);
        RouteAgain();
        return null;
    }

    private string? SellFurniture(in Cmd c, bool apply)
    {
        if (FurnitureById(c.A) is not { } f) return "That is gone.";
        var d = Data.F(f.Def);
        if (InUse(f, out string why)) return why;
        if (f.Lanes.Exists(l => l.Units.Count > 0) || S.Cartons.Exists(k => k.Rack == f.Id) || S.Pcs.Exists(p => p.Bench == f.Id || p.Shelf == f.Id) || TrayOf(f.Id).Count > 0) return "Empty it first.";
        if (d.Kind == "counter" && S.Furniture.Count(x => Data.F(x.Def).Kind == "counter") == 1) return "The shop needs a till.";
        if (!apply) return null;
        foreach (var l in f.Lanes) _lanes.Remove(l.Id);
        S.Furniture.Remove(f);
        _furniture.Remove(f.Id);
        if (TillById(f.Id) is { } t) S.Tills.Remove(t);
        foreach (var s in S.Staff) if (s.Post == f.Id) s.Post = 0;
        Earn(d.PriceCents / 2, "furniture", "Sold " + d.Name);
        LayoutChanged();
        Say("sold-furniture", f.Id, 0, f.X, f.Z);
        RouteAgain();
        return null;
    }

    /// <summary>After the layout changed, everyone who is walking finds a new way to the same place.</summary>
    private void RouteAgain()
    {
        void Again(Mover m)
        {
            if (m.Path.Count < 2) return;
            float tx = m.Path[^2], tz = m.Path[^1];
            if (m.X is > -13.5f and < 5.9f && tx is > -13.5f and < 5.9f) m.Path = Nav.Path(m.X, m.Z, tx, tz) ?? [];
        }
        foreach (var c in S.Customers) Again(c);
        foreach (var s in S.Staff) Again(s);
    }

    public static readonly (int Stage, long Price, int Level, string Name, string Text)[] Expansions =
    [
        (2, 550_000, 4, "Unit next door", "Break through to the empty unit: 67 square metres more sales floor and a second shop window."),
        (3, 480_000, 6, "Back rooms", "A second workshop and store room behind the new unit."),
    ];

    private string? Expand(bool apply)
    {
        if (S.Stage > Expansions.Length) return "There is nothing left to rent here.";
        var e = Expansions[S.Stage - 1];
        if (S.Level < e.Level && !S.Sandbox) return $"Unlocks at level {e.Level}.";
        if (S.Cash < e.Price) return $"You need {Det.Money(e.Price)}.";
        if (S.Phase is not (Phase.Morning or Phase.Night)) return "Builders can only work while the shop is closed.";
        if (!apply) return null;
        Pay(e.Price, "building", e.Name);
        S.Stage = e.Stage;
        LayoutChanged();
        Say("expanded", e.Stage);
        Note(e.Stage == 2 ? "The unit next door is now part of your shop." : "The back rooms are now part of your shop.", "good");
        return null;
    }

    public static readonly (string Kind, string Id, string Name, long Price, int Appeal)[] Finishes =
    [
        ("floor", "oak", "Light oak", 0, 4), ("floor", "walnut", "Dark walnut", 90_000, 6), ("floor", "concrete", "Polished concrete", 60_000, 4), ("floor", "terrazzo", "Terrazzo", 140_000, 8), ("floor", "slate", "Slate tiles", 110_000, 6), ("floor", "carpet", "Graphite carpet", 70_000, 5),
        ("wall", "white", "Warm white", 0, 3), ("wall", "grey", "Soft grey", 20_000, 3), ("wall", "sand", "Sand", 20_000, 3), ("wall", "graphite", "Graphite", 30_000, 4), ("wall", "brick", "Red brick", 95_000, 7),
        ("accent", "teal", "Teal", 0, 3), ("accent", "navy", "Navy", 20_000, 3), ("accent", "terracotta", "Terracotta", 20_000, 3), ("accent", "forest", "Forest green", 20_000, 3), ("accent", "slats", "Oak slats", 85_000, 8), ("accent", "darkbrick", "Dark brick", 95_000, 7),
        ("light", "neutral", "Neutral white", 0, 0), ("light", "warm", "Warm white", 18_000, 1), ("light", "cool", "Cool white", 18_000, 1), ("light", "led", "Bright LED panels", 75_000, 5),
    ];

    /// <summary>The floor, wall, accent or light the shop has now.</summary>
    public string FinishOf(string kind) => kind switch { "floor" => S.FloorFinish, "wall" => S.WallFinish, "light" => S.LightFinish, _ => S.AccentFinish };

    private string? SetFinish(in Cmd c, bool apply)
    {
        string[] want = c.S.Split(':');
        if (want.Length != 2) return "Unknown finish.";
        var f = Array.Find(Finishes, x => x.Kind == want[0] && x.Id == want[1]);
        if (f.Id == null) return "Unknown finish.";
        if (FinishOf(f.Kind) == f.Id) return "You already have this.";
        long price = f.Price * S.Stage;
        if (S.Cash < price) return $"You need {Det.Money(price)}.";
        if (!apply) return null;
        if (price > 0) Pay(price, "building", f.Name);
        if (f.Kind == "floor") S.FloorFinish = f.Id; else if (f.Kind == "wall") S.WallFinish = f.Id; else if (f.Kind == "light") S.LightFinish = f.Id; else S.AccentFinish = f.Id;
        Say("finish");
        return null;
    }

    /// <summary>How pleasant the shop is, 0 to 1. Bigger shops need more.</summary>
    public double Appeal()
    {
        int sum = 0;
        foreach (var f in S.Furniture) sum += Data.F(f.Def).Appeal;
        foreach (var f in Finishes) if (FinishOf(f.Kind) == f.Id) sum += f.Appeal;
        return Det.Clamp01(0.32 + sum / (55.0 + 45 * S.Stage));
    }

    // ---- the first morning

    private void SetUp(NewGame g)
    {
        S.Clock = MorningMinute * 10;
        S.Today = new DayStats { Day = 1 };
        S.Cash = g.Cash > 0 ? g.Cash : S.Sandbox ? 5_000_000 : 450_000;
        S.TaxPercent = Math.Clamp(g.TaxPercent, 0, 25);
        S.DemandSetting = Math.Clamp(g.Visitors, 0.5, 2);
        S.VolatilitySetting = Math.Clamp(g.MarketMoves, 0, 2);
        S.Theft = g.Theft;
        S.PowerCuts = g.PowerCuts;
        if (S.Sandbox) S.Level = 10;
        foreach (var p in Data.Products)
        {
            var m = new MarketItem { Product = p.Id, Price = p.BasePriceCents, Rival = p.BasePriceCents, Life = _rMarket.Between(0.96, 1.04) };
            S.Market.Add(m);
            _market.Add(p.Id, m);
        }
        for (int i = 0; i < 30; i++) MoveMarket(i - 30);
        foreach (var (def, x, z, rot) in new (string, float, float, int)[]
        {
            ("Counter", 3.55f, -5.0f, 3), ("WallShelf", -4.75f, -7.4f, 1), ("WallShelf", -4.75f, -6.2f, 1), ("WallShelf", -4.75f, -5.0f, 1), ("Gondola", -1.6f, -4.6f, 1),
            ("StockRack", 1.05f, -13.2f, 0), ("Workbench", -2.6f, -13.1f, 0), ("JobShelf", -4.72f, -10.6f, 1), ("OfficeDesk", 4.6f, -11.6f, 3), ("Plant", -4.7f, -0.4f, 0), ("Clock", 4.97f, -2.0f, 3),
        }) AddFurniture(def, x, z, rot);
        // Opening stock waits on the rack.
        int rack = S.Furniture.Find(f => f.Def == "StockRack")!.Id, slot = 0;
        foreach (string id in new[] { "mouse-quillon-m1", "keyboard-quillon-k1", "ssd-brackwell-1t", "ram-nyvane-16", "cable-oakline-hdmi", "headset-sondry-h1", "gpu-orrin-s5" }) AddCarton(id, "cityparts", 0.78, rack, slot++);
        GiveHands(1);
        HandOf(1).Name = Clean(g.Player, "Owner");
        S.Counters["day1"] = 1;
        NewApplicants();
        Say("newgame");
    }

    private Carton AddCarton(string product, string supplier, double costFactor, int rack, int slot)
    {
        var p = Data.P(product);
        var k = new Carton { Id = NewId(), Product = product, Supplier = supplier, Rack = rack, Slot = slot };
        S.Cartons.Add(k);
        _cartons.Add(k.Id, k);
        for (int i = 0; i < p.PackSize; i++) Move(NewUnit(product, (long)(p.BasePriceCents * costFactor * Wholesale(p.Category)), supplier), Place.Carton, k.Id);
        return k;
    }

    /// <summary>Free places on the pavement by the window, where the vans unload.</summary>
    private (float X, float Z) FreeDropSpot(ProductDef p)
    {
        foreach (float z in new[] { 0.62f, 1.22f, 1.80f })
            for (int i = 0; i <= 50; i++)
            {
                float x = 0.05f - p.Pack.W / 2 - i * 0.09f;
                bool free = true;
                foreach (var k in S.Cartons)
                {
                    if (k.Holder != 0 || k.Rack != 0) continue;
                    var (hx, hz) = HalfSize(k);
                    if (Math.Abs(k.X - x) < hx + p.Pack.W / 2 + 0.05f && Math.Abs(k.Z - z) < hz + p.Pack.D / 2 + 0.03f) { free = false; break; }
                }
                if (free) return (x, z);
            }
        // The pavement is full: put it on the lowest stack.
        (float X, float Z) best = (-0.4f, 0.62f);
        float low = float.MaxValue;
        foreach (var k in S.Cartons)
            if (k.Holder == 0 && k.Rack == 0 && k.Z > 0 && StackTop(p, k.X, k.Z, 0) is var top && top < low) { low = top; best = (k.X, k.Z); }
        return best;
    }
}
