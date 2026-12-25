namespace PCShop.Sim;

/// <summary>What a kind of shopper is like.</summary>
public sealed record Archetype(CustomerType Type, double Weight, double Elasticity, double Impatience, int Knowledge, float Speed, double BudgetMin, double BudgetMax, int MinLevel, (string Category, double Weight)[] Likes) { public Msg Name => T($"customer.{Type}"); }

// Shoppers: who comes, what they want, how they decide.
public sealed partial class World
{
    public static readonly Archetype[] Archetypes =
    [
        new(CustomerType.Budget, 1.0, 4.0, 1.0, 1, 1.15f, 0.80, 1.05, 1, [("ssd", 2), ("ram", 2), ("mouse", 2), ("keyboard", 2), ("cable", 2), ("psu", 1), ("headset", 1.5), ("accessory", 1.5), ("gpu", 1), ("cpu", 0.7), ("hdd", 1), ("monitor", 0.6), ("mobile", 0.8)]),
        new(CustomerType.Student, 1.0, 3.4, 0.7, 2, 1.25f, 0.85, 1.10, 1, [("ssd", 2), ("headset", 2), ("mouse", 2), ("cable", 1.5), ("accessory", 2), ("adapter", 1.5), ("laptop", 1.5), ("monitor", 1), ("keyboard", 1), ("networking", 1), ("mousepad", 1), ("mobile", 1), ("chair", 0.5)]),
        new(CustomerType.FirstTimer, 0.8, 2.6, 0.7, 0, 1.05f, 0.95, 1.35, 1, [("monitor", 2), ("keyboard", 2), ("mouse", 2), ("headset", 1.5), ("desktop", 2), ("laptop", 1.5), ("networking", 1), ("webcam", 1), ("speaker", 1), ("gpu", 1)]),
        new(CustomerType.Gamer, 1.2, 2.5, 1.0, 2, 1.25f, 0.95, 1.30, 1, [("gpu", 3), ("monitor", 2), ("keyboard", 1.5), ("mouse", 2), ("headset", 2), ("ram", 1.5), ("mousepad", 1.5), ("controller", 1.5), ("cpu", 1.2), ("fan", 0.8), ("ssd", 1.2), ("chair", 1.1)]),
        new(CustomerType.Enthusiast, 0.6, 1.5, 1.35, 3, 1.3f, 1.05, 1.55, 2, [("cpu", 2), ("gpu", 2), ("motherboard", 2), ("cooler", 2), ("case", 1.5), ("psu", 1.5), ("ram", 1.5), ("ssd", 1.2), ("fan", 1.2), ("paste", 1.2)]),
        new(CustomerType.Creator, 0.6, 1.8, 1.0, 2, 1.2f, 1.0, 1.5, 2, [("ram", 2), ("ssd", 2), ("monitor", 2), ("gpu", 1.2), ("microphone", 2), ("webcam", 1.5), ("hdd", 1.5), ("cpu", 1), ("adapter", 1), ("accessory", 1), ("chair", 0.5)]),
        new(CustomerType.Office, 0.5, 2.4, 1.6, 1, 1.35f, 1.0, 1.35, 3, [("networking", 2), ("laptop", 1.5), ("monitor", 2), ("ups", 1.5), ("keyboard", 1.5), ("mouse", 1.5), ("desktop", 1.5), ("cable", 1.5), ("webcam", 1), ("mobile", 0.7), ("chair", 1.4)]),
        new(CustomerType.Comparer, 0.5, 4.4, 0.8, 3, 1.1f, 0.85, 1.05, 2, [("gpu", 2), ("cpu", 1.5), ("monitor", 2), ("laptop", 1.5), ("ssd", 1), ("motherboard", 1), ("headset", 1)]),
    ];

    /// <summary>Character models: how many women and men there are to choose from.</summary>
    public const int FemaleLooks = 12, MaleLooks = 15, Outfits = 3;
    /// <summary>How many different people there are to look at. A look number is person + outfit x this.</summary>
    public static int Looks(bool female) => female ? FemaleLooks : MaleLooks;

    private (string Name, bool Female, int Look) Person(SeededRandom r)
    {
        bool f = r.Chance(0.47);
        return (r.Pick(f ? Data.Names.Women : Data.Names.Men) + " " + r.Pick(Data.Names.Families), f, Fresh(f, r.Range(0, Looks(f) * Outfits)));
    }

    /// <summary>The wished look, or that of somebody who is not here yet: no twins in the shop.</summary>
    private int Fresh(bool female, int look)
    {
        int n = Looks(female), best = look, fewest = int.MaxValue;
        for (int i = 0; i < n && fewest > 0; i++)
        {
            int face = (look + i) % n, here = 0;
            foreach (var c in S.Customers) if (c.Female == female && c.Look % n == face) here++;
            foreach (var s in S.Staff) if (s.Female == female && s.Look % n == face) here++;
            foreach (var a in S.Applicants) if (a.Female == female && a.Look % n == face) here++;
            if (here < fewest) { fewest = here; best = face + look / n * n; }
        }
        return best;
    }

    private static readonly double[] HourCurve = [0.7, 0.9, 1.05, 1.25, 1.1, 0.95, 1.0, 1.25, 1.3, 1.0, 0.6];

    /// <summary>Expected shoppers in the current hour.</summary>
    public double VisitorsPerHour()
    {
        double rate = 2.3 * HourCurve[Math.Clamp(Minute / 60 - 9, 0, HourCurve.Length - 1)];
        rate *= 0.55 + S.Rating * 0.13 + 0.17 * (S.Level - 1);
        rate *= S.Stage switch { 1 => 1.0, 2 => 1.25, _ => 1.35 };
        rate *= ((S.Day - 1) % 7) switch { 4 => 1.15, 5 => 1.35, 6 => 0.9, _ => 1.0 };
        rate *= S.Weather switch { "rain" => 0.8, "storm" => 0.6, "snow" => 0.8, "sun" => 1.05, _ => 1.0 };
        rate *= 0.8 + 0.4 * Appeal();
        if (S.AdDaysLeft > 0) rate *= Array.Find(Economy.Campaigns, a => a.Id == S.AdCampaign)?.Visitors ?? 1;
        foreach (var n in S.News) if (n.Day <= S.Day && n.EndDay >= S.Day) rate *= n.Visitors;
        rate *= 1 + Math.Min(0.30, 0.012 * S.Regulars.Count);
        if (Active("door")) rate *= 0.70;
        if (Active("blog")) rate *= 1.30;
        if (Active("school")) rate *= 1.08;
        if (Evening) rate *= Minute >= 19 * 60 ? 3.2 : 1.9;
        if (S.PowerOut) rate *= 0.35;
        return rate * S.DemandSetting * (1 + 0.25 * (Players - 1));
    }

    /// <summary>The gaming evening is on: from 17:00 until closing.</summary>
    public bool Evening => S.EventDay == S.Day && Minute >= 17 * 60 && S.Phase == Phase.Open;

    public int Players => Math.Max(1, S.Hands.Count(h => h.Actor <= MaxPlayers));

    private void SpawnCustomers()
    {
        S.NextVisitor -= VisitorsPerHour() / 60;
        if (S.NextVisitor > 0 || S.Customers.Count >= 34) return;
        S.NextVisitor += -Det.Ln(1 - _rCust.NextDouble() * 0.98);
        if (Minute > CloseMinute - 20) return;
        if (_rCust.Chance(0.45) && ServiceVisitor()) return;
        if (S.Regulars.Count > 0 && _rLife.Chance(0.42) && RegularVisitor()) return;
        var c = MakeShopper();
        // One thief at a time is enough.
        c.Sly = _rLife.Chance(TheftRisk()) && !S.Customers.Exists(o => o.Sly);
        Spawn(c);
    }

    private void Spawn(Customer c)
    {
        bool left = _rCust.Chance(0.5);
        c.X = (left ? Nav.WayLeft : Nav.WayRight) + (float)_rCust.Between(-0.4, 0.4); c.Z = Nav.WayZ;
        c.DirX = 0; c.DirZ = 1;
        c.EnterTick = S.Tick;
        c.Doing = Doing.Arrive;
        S.Customers.Add(c);
        if (!Send(c, Nav.DoorX + (float)_rCust.Between(-0.4, 0.4), -1.0f)) { S.Customers.Remove(c); return; }
    }

    private Customer Make(Archetype a)
    {
        var (name, female, look) = Person(_rCust);
        return new Customer
        {
            Id = NewId(), Name = name, Female = female, Look = look, Type = a.Type, Speed = a.Speed * (float)_rCust.Between(0.9, 1.1), PatienceRate = a.Impatience * _rCust.Between(0.8, 1.25), Elasticity = a.Elasticity, Knowledge = a.Knowledge,
            Quality = Math.Max(0, Appeal() - (Active("stuffy") ? 0.12 : 0)),
        };
    }

    private Customer MakeShopper(Archetype? kind = null)
    {
        Span<double> w = stackalloc double[Archetypes.Length];
        bool evening = Evening, school = Active("school");
        for (int i = 0; i < w.Length; i++)
            w[i] = (Archetypes[i].MinLevel <= S.Level ? Archetypes[i].Weight : 0) * Archetypes[i].Type switch { CustomerType.Gamer => evening ? 5 : 1, CustomerType.Student => (evening ? 2 : 1) * (school ? 2.5 : 1), CustomerType.Enthusiast => evening ? 2 : 1, _ => 1 };
        var a = kind ?? Archetypes[_rCust.PickWeighted(w)];
        var c = Make(a);
        int n = _rCust.Chance(0.35) ? 2 : 1;
        if (a.Type is CustomerType.Enthusiast or CustomerType.FirstTimer && _rCust.Chance(0.4)) n++;
        if (NewModelFor(a) is { } hot) c.Wants.Add(hot);
        for (int i = c.Wants.Count; i < n; i++) if (MakeWant(a) is { } want && !c.Wants.Exists(x => x.Category == want.Category)) c.Wants.Add(want);
        return c;
    }

    /// <summary>On its first days a new model brings people in all by itself. They know what it costs.</summary>
    private Want? NewModelFor(Archetype a)
    {
        foreach (var p in Data.Products)
            if (Fresh(p) && Around(p, S.Level) && Array.Exists(a.Likes, l => l.Category == p.Category) && _rCust.Chance(0.15 * (1 - (double)(S.Day - LaunchDay(p)) / FreshDays)))
                return new Want { Category = p.Category, Product = p.Id, Qty = 1, Budget = _market[p.Id].Price * _rCust.Between(1.0, 1.25) };
        return null;
    }

    private Want? MakeWant(Archetype a)
    {
        // People mostly come for things this shop is known to sell.
        Span<double> w = stackalloc double[a.Likes.Length];
        for (int i = 0; i < w.Length; i++)
        {
            string cat = a.Likes[i].Category;
            double demand = 0;
            foreach (var m in S.Market) if (Data.P(m.Product) is var p && p.Category == cat && Around(p, S.Level)) demand = Math.Max(demand, p.Launch > 0 ? Math.Min(1.25, Wanted(p)) : Wanted(p));
            w[i] = a.Likes[i].Weight * demand * (Sells(cat) ? 1.0 : 0.22) * (cat == "chair" && S.Furniture.Exists(f => Data.F(f.Def).Kind == "try") ? 1.7 : 1);
        }
        int k = _rCust.PickWeighted(w);
        if (k < 0) return null;
        string category = a.Likes[k].Category;
        // Picture one real product they have in mind; budget and needs follow from it.
        var pool = Data.Products.Where(p => p.Category == category && Around(p, S.Level + (a.Knowledge >= 2 ? 1 : 0))).ToList();
        if (pool.Count == 0) return null;
        Span<double> pw = stackalloc double[pool.Count];
        for (int i = 0; i < pool.Count; i++)
        {
            double place = pool.Count == 1 ? 0.5 : (double)i / (pool.Count - 1);
            pw[i] = a.Type switch { CustomerType.Budget or CustomerType.Student => 1.3 - place, CustomerType.Enthusiast or CustomerType.Creator => 0.35 + place, _ => 1 - Math.Abs(place - 0.45) } * Wanted(pool[i]) + 0.05;
        }
        var idea = pool[_rCust.PickWeighted(pw)];
        var want = new Want
        {
            Category = category, Budget = _market[idea.Id].Price * _rCust.Between(a.BudgetMin, a.BudgetMax), MinPerf = (int)(idea.Spec.Perf * _rCust.Between(0.70, 0.95)),
            Qty = a.Type == CustomerType.Office && idea.Price.N < 36_000 ? _rCust.Range(1, 5) : 1,
        };
        if (category is "cpu" or "motherboard" && _rCust.Chance(0.6)) want.Fits = idea.Spec.Socket;
        if (category == "ram" && _rCust.Chance(0.7)) want.Fits = idea.Spec.Mem;
        if (_rCust.Chance(0.12)) want.Brand = idea.Brand;
        if (Fresh(idea) && _rCust.Chance(0.55)) { want.Product = idea.Id; want.Fits = want.Brand = ""; want.Budget = Taka.Max(want.Budget, _market[idea.Id].Price * _rCust.Between(1.0, 1.25)); }
        return want;
    }

    /// <summary>Whether any shelf is labelled for this category.</summary>
    public bool Sells(string category) { foreach (var f in S.Furniture) foreach (var l in f.Lanes) if (Data.P(l.Product).Category == category) return true; return false; }

    // ---- behaviour

    private void StepCustomers()
    {
        for (int i = S.Customers.Count - 1; i >= 0; i--)
        {
            var c = S.Customers[i];
            if (c.SayTimer > 0 && --c.SayTimer == 0) c.Say = default;
            switch (c.Doing)
            {
                case Doing.Arrive: if (Walk(c)) Enter(c); break;
                case Doing.Walk: if (Walk(c)) Reached(c); break;
                case Doing.Browse: Face(c); if (--c.Timer <= 0) Judge(c); break;
                case Doing.WantHelp: Face(c); if (--c.Timer <= 0) { c.Service = Math.Min(c.Service, 0.25); c.Say = default; Decide(c, false); } break;
                case Doing.Haggle: if (--c.Timer <= 0) { c.Service = Math.Min(c.Service, 0.35); AnswerHaggle(c, false); } break;
                case Doing.Queue: StepQueue(c); break;
                case Doing.AtTill or Doing.AtService: LosePatience(c, 0.45); break;
                case Doing.Sit: StepSeat(c); break;
                case Doing.Demo: if (--c.Timer <= 0) NextWish(c); break;
                case Doing.Leave:
                    bool gone = Walk(c);
                    if (c.Stolen != 0 && (c.Z > 0.5f || gone)) Escape(c);
                    if (gone) { S.Customers.RemoveAt(i); Say("gone", c.Id); }
                    break;
            }
        }
    }

    private void Speak(Customer c, Msg text, double seconds = 3.5) { c.Say = text; c.SayTimer = (int)(seconds * TicksPerSecond); Say("say", c.Id, 0, c.X, c.Z, text); }

    private void Face(Customer c)
    {
        if (FurnitureById(c.Target) is { } f) { var spots = SpotsOf(f); if (c.Spot < spots.Count) Turn(c, spots[c.Spot].DirX, spots[c.Spot].DirZ, 0.3f); }
    }

    private void Enter(Customer c)
    {
        S.Today.Visitors++;
        Count("visitors");
        Say("enter", c.Id);
        if (S.Phase != Phase.Open && c.Visit == "") { GoHome(c, ""); return; }
        if (c.Visit != "") { JoinQueue(c); return; }
        if (c.Sly) { Prowl(c); return; }
        if (c.Regular != 0 && _rLife.Chance(0.5)) Speak(c, _rLife.Pick([T("customer.hello-again"), T("customer.hi-me-again"), T("customer.good-to-be-back")]));
        if (c.Type is CustomerType.Gamer or CustomerType.Student && _rCust.Chance(Evening ? 0.8 : 0.4) && Seat(c, "demo", Doing.Demo, 12)) return;
        NextWish(c);
    }

    private bool Seat(Customer c, string kind, Doing doing, double seconds)
    {
        foreach (var f in S.Furniture)
        {
            if (Data.F(f.Def).Kind != kind || S.Customers.Exists(o => o != c && o.Target == f.Id && o.Doing is Doing.Walk or Doing.Demo or Doing.Sit && o.Target == f.Id)) continue;
            var spot = SpotsOf(f)[0];
            if (!Send(c, spot.X, spot.Z)) continue;
            c.Target = f.Id; c.Spot = 0; c.Doing = Doing.Walk; c.Next = doing; c.Timer = (int)(seconds * TicksPerSecond);
            return true;
        }
        return false;
    }

    private void Reached(Customer c)
    {
        c.Doing = c.Next;
        if (c.Doing == Doing.Browse) c.Timer = (int)(_rCust.Between(2.5, 5.5) * TicksPerSecond);
        if (c.Doing == Doing.Demo) { c.Quality = Math.Min(1, c.Quality + 0.15); c.Elasticity *= FurnitureById(c.Target) is { } f && Data.F(f.Def).Kind == "try" ? 0.72 : Evening ? 0.78 : 0.88; }
    }

    /// <summary>Works out what to do next: look at another shelf, pay, or go home.</summary>
    private void NextWish(Customer c)
    {
        foreach (var w in c.Wants)
        {
            if (w.Done) continue;
            // Nobody buys a chair unseen if there is one to sit in.
            if (w.Category == "chair" && !w.Tried && Sells("chair") && Seat(c, "try", Doing.Demo, 8)) { w.Tried = true; return; }
            Furniture? best = null;
            int spot = 0;
            float dist = float.MaxValue;
            bool sells = false, crowded = false;
            foreach (var f in S.Furniture)
            {
                if (!Data.F(f.Def).HoldsStock || !f.Lanes.Exists(l => Data.P(l.Product).Category == w.Category)) continue;
                sells = true;
                if (w.Seen.Contains(f.Id)) continue;
                var spots = SpotsOf(f);
                for (int i = 0; i < spots.Count; i++)
                {
                    if (S.Customers.Exists(o => o != c && o.Target == f.Id && o.Spot == i && o.Doing is Doing.Walk or Doing.Browse or Doing.WantHelp or Doing.Haggle && o.Target == f.Id && o.Spot == i)) { crowded = true; continue; }
                    float d = (spots[i].X - c.X) * (spots[i].X - c.X) + (spots[i].Z - c.Z) * (spots[i].Z - c.Z);
                    if (d < dist) { dist = d; best = f; spot = i; }
                }
            }
            if (best != null && Send(c, SpotsOf(best)[spot].X, SpotsOf(best)[spot].Z))
            {
                c.Target = best.Id; c.Spot = spot; c.Doing = Doing.Walk; c.Next = Doing.Browse;
                return;
            }
            if (crowded && c.Patience > 40) { c.Patience -= 6; c.Doing = Doing.Browse; c.Timer = 15; c.Target = 0; return; }
            w.Done = true;
            if (w.Seen.Count == 0 || !sells) { Lost(c, "stock", w.Category); if (!c.Bought && c.Basket.Count == 0) Speak(c, _rCust.Chance(0.5) ? T("customer.no-here", GameData.InText(w.Category)) : T("customer.i-was-looking-for", GameData.One(w.Category))); }
        }
        if (c.Basket.Count > 0) { Impulse(c); JoinQueue(c); return; }
        GoHome(c, c.Reason);
    }

    /// <summary>A cheap extra picked up on the way to the till.</summary>
    private void Impulse(Customer c)
    {
        if (!_rCust.Chance(0.16)) return;
        foreach (var f in S.Furniture)
            foreach (var l in f.Lanes)
            {
                var p = Data.P(l.Product);
                if (p.Price.N > 4_200 || PriceOf(p.Id) > _market[p.Id].Price * 1.15 || !_rCust.Chance(0.25)) continue;
                foreach (int id in l.Units) if (U(id).Reserved == 0) { Move(U(id), Place.Basket, c.Id); return; }
            }
    }

    private void Lost(Customer c, string reason, string category)
    {
        if (reason == "") return;
        c.Reason = reason;
        string key = reason + "|" + category;
        S.Today.Lost[key] = S.Today.Lost.GetValueOrDefault(key) + 1;
        if (reason == "stock") c.Fit = Math.Min(c.Fit, 0.45);
        if (reason == "price") c.PriceFeel = Math.Min(c.PriceFeel, 0.25);
        if (reason == "budget") c.Fit = Math.Min(c.Fit, 0.55);
    }

    private readonly record struct Choice(ProductDef P, int Unit, Taka Price, double Ratio, double Value);

    private List<Choice> Candidates(Furniture f, Want w)
    {
        var list = new List<Choice>();
        foreach (var l in f.Lanes)
        {
            var p = Data.P(l.Product);
            if (p.Category != w.Category || !Suits(p, w)) continue;
            foreach (int id in l.Units)
            {
                if (U(id).Reserved != 0 || list.Exists(x => x.P == p && U(x.Unit).Condition == U(id).Condition)) continue;
                var price = PriceFor(U(id));
                double ratio = price / _market[p.Id].Price;
                list.Add(new Choice(p, id, price, ratio, p.Spec.Perf > 0 ? p.Spec.Perf / Det.Pow(price.N / 120.0, 0.8) : 1 / ratio));
            }
        }
        return list;
    }

    private static bool Suits(ProductDef p, Want w) => (w.Product == "" || w.Product == p.Id) && Fulfils(p, w);
    /// <summary>Would do the job, even if the customer has set their heart on another model.</summary>
    private static bool Fulfils(ProductDef p, Want w) =>
        (w.Fits == "" || p.Spec.Socket == w.Fits || p.Spec.Mem == w.Fits) && (w.Brand == "" || p.Brand == w.Brand) && (p.Spec.Perf == 0 || w.MinPerf == 0 || p.Spec.Perf >= w.MinPerf * 0.9);

    private void Judge(Customer c)
    {
        if (c.Sly) { Pocket(c); return; }
        var w = c.Wants.Find(x => !x.Done);
        if (w == null || FurnitureById(c.Target) is not { } f) { NextWish(c); return; }
        var all = Candidates(f, w);
        // Unsure people look around for help first.
        if (all.Count > 0 && c.Knowledge <= 1 && w.Category is not ("cable" or "mousepad" or "accessory" or "paste") && c.Service is > 0.55 and < 0.65 && _rCust.Chance(c.Knowledge == 0 ? 0.7 : 0.35))
        {
            c.Doing = Doing.WantHelp;
            c.Timer = (int)(26 / c.PatienceRate * TicksPerSecond);
            c.Say = Msg.Plain("?");
            Say("help", c.Id, 0, c.X, c.Z);
            return;
        }
        Decide(c, true);
    }

    private void Decide(Customer c, bool sure)
    {
        c.Doing = Doing.Browse;
        c.Timer = 8;
        var w = c.Wants.Find(x => !x.Done);
        if (w == null || FurnitureById(c.Target) is not { } f) { NextWish(c); return; }
        w.Seen.Add(f.Id);
        var all = Candidates(f, w);
        if (all.Count == 0)
        {
            bool last = !S.Furniture.Exists(o => !w.Seen.Contains(o.Id) && o.Lanes.Exists(l => Data.P(l.Product).Category == w.Category));
            if (last && w.Product != "") { Lost(c, "stock", w.Category); Speak(c, _rCust.Chance(0.5) ? T("customer.you-dont-have-the-yet", Data.P(w.Product).Model) : T("customer.i-came-for-the-pity", Data.P(w.Product).Model)); w.Done = true; }
            else if (f.Lanes.Exists(l => Data.P(l.Product).Category == w.Category && l.Units.Count == 0) && !S.Furniture.Exists(o => !w.Seen.Contains(o.Id) && o.Lanes.Exists(l => Data.P(l.Product).Category == w.Category))) { Lost(c, "soldout", w.Category); w.Done = true; }
            else if (!S.Furniture.Exists(o => !w.Seen.Contains(o.Id) && o.Lanes.Exists(l => Data.P(l.Product).Category == w.Category))) { Lost(c, "unsuitable", w.Category); w.Done = true; }
            NextWish(c);
            return;
        }
        var affordable = all.Where(x => x.Price <= w.Budget * 1.04).ToList();
        Choice pick;
        if (affordable.Count == 0)
        {
            pick = all.MinBy(x => x.Price);
            if (pick.Price <= w.Budget * 1.12 && (c.Type is CustomerType.Comparer || _rCust.Chance(0.25)) && StartHaggle(c, w, pick)) return;
            bool fair = pick.Ratio <= 1.04;
            Lost(c, fair ? "budget" : "price", w.Category);
            Speak(c, _rCust.Pick<Msg>(fair ? [T("customer.thats-over-my-budget"), T("customer.i-cant-spend-that-much", pick.Price), T("customer.nothing-cheaper")] : [T("customer.thats-over-my-budget"), T("customer.too-much-for-me", pick.Price), T("customer.not-at-that-price")]));
            w.Done = true;
            NextWish(c);
            return;
        }
        pick = c.Type switch
        {
            CustomerType.Budget or CustomerType.Comparer => affordable.MinBy(x => x.Price), CustomerType.Enthusiast or CustomerType.Creator => affordable.MaxBy(x => x.P.Spec.Perf * 1000 - x.Ratio), _ => affordable.MaxBy(x => x.Value),
        };
        double chance = Math.Min(0.97, 0.86 * Det.Pow(pick.Ratio, -c.Elasticity)) * (sure ? 1 : 0.62) * (0.85 + 0.2 * c.Quality) * Confidence(c.Type, U(pick.Unit));
        if (c.Type == CustomerType.Comparer && pick.Ratio > 0.93 && _rCust.Chance(0.7) && StartHaggle(c, w, pick)) return;
        if (_rCust.Chance(chance)) { TakeFromShelf(c, w, pick.P, 0, U(pick.Unit).Condition); return; }
        w.Done = true;
        bool dear = pick.Ratio > 1.03 && _rCust.Chance(0.4 + (pick.Ratio - 1) * 3);
        Lost(c, dear ? "price" : sure ? "looking" : "nohelp", w.Category);
        if (dear) Speak(c, _rCust.Pick([T("customer.ive-seen-this-cheaper-online"), T("customer.bit-pricey-here"), T("customer.ill-check-elsewhere-first")]));
        NextWish(c);
    }

    /// <summary>How sure somebody is about buying exactly this item: goods that are not new worry most people, a long warranty calms them.</summary>
    public double Confidence(CustomerType who, Unit u)
    {
        double years = WarrantyOf(u) / 365.0, sure = 1 + 0.05 * Math.Clamp((years - 2) / 3, -1, 1);
        if (u.Condition == Condition.New || !Economy.Conditions.TryGetValue(u.Condition, out var rule)) return sure;
        double open = who switch { CustomerType.Budget or CustomerType.Comparer or CustomerType.Student => 1.1, CustomerType.Office => 0.6, CustomerType.FirstTimer => 0.75, CustomerType.Creator => 0.85, _ => 0.95 };
        return Math.Min(1, rule.Trust * open) * sure;
    }

    private void TakeFromShelf(Customer c, Want w, ProductDef p, double discount, Condition? like = null)
    {
        int got = 0;
        var pays = PriceOf(p.Id);
        foreach (var f in S.Furniture)
        {
            foreach (var l in f.Lanes)
            {
                if (l.Product != p.Id) continue;
                foreach (int id in l.Units.Where(id => U(id).Reserved == 0 && (like == null || U(id).Condition == like)).Reverse().ToList())
                    if (got < w.Qty) { pays = PriceFor(U(id)); Move(U(id), Place.Basket, c.Id); got++; }
            }
            if (got >= w.Qty) break;
        }
        if (got > 0)
        {
            c.Discount = Math.Max(c.Discount, discount);
            double ratio = pays / _market[p.Id].Price * (1 - discount);
            c.PriceFeel = Det.Clamp01(1.0 - (ratio - 0.88) * 2.3);
            double over = w.MinPerf > 0 && p.Spec.Perf > 0 ? (double)p.Spec.Perf / w.MinPerf : 1.1;
            c.Fit = Det.Clamp01(over < 1 ? 0.6 : 0.88 + Math.Min(0.12, (over - 1) * 0.3));
            Say("grab", c.Id, 0, c.X, c.Z, p.Id);
        }
        w.Done = true;
        NextWish(c);
    }

    // ---- talking to shoppers

    /// <summary>What a shopper tells the person helping them.</summary>
    public Msg Explain(Customer c)
    {
        var w = c.Wants.Find(x => !x.Done);
        if (w == null) return T("customer.im-just-looking-around-thanks");
        if (c.Visit == "sell") return T("customer.i-have-to-sell", GameData.One(w.Category), w.Story);
        Msg use = c.Type switch
        {
            CustomerType.Gamer => T("customer.for-gaming"), CustomerType.Creator => T("customer.for-video-work"), CustomerType.Office => T("customer.for-the-office"), CustomerType.Student => T("customer.for-my-studies"), CustomerType.Enthusiast => T("customer.for-a-serious-build"), CustomerType.FirstTimer => T("customer.and-i-dont-know-much"), _ => T("customer.and-i-want-good-value"),
        };
        if (w.Product != "") return T("customer.do-you-have-the-new", Data.P(w.Product).Name, About(w.Budget));
        Msg fits = w.Fits != "" ? T("customer.it-must-fit", w.Fits) : default;
        Msg perf = w.MinPerf switch { 0 => default, < 45 => T("customer.nothing-fancy"), < 90 => T("customer.it-should-be-decent"), < 130 => w.Category is "cpu" or "gpu" or "ram" or "ssd" or "laptop" or "desktop" or "networking" ? T("customer.it-should-be-fast") : T("customer.it-should-be-a-really"), _ => T("customer.only-the-best-will-do") };
        return T("customer.i-need-my-budget-is", GameData.One(w.Category), use, About(w.Budget), fits, perf);
    }

    /// <summary>An amount as people say it.</summary>
    private static Taka About(Taka t) => t.Down(t.N < 2_000 ? 50 : t.N < 20_000 ? 100 : 500);

    private Msg? Greet(int actor, in Cmd c, bool apply)
    {
        if (CustomerById(c.A) is not { } k) return T("common.they-have-left");
        if (k.Doing is not (Doing.WantHelp or Doing.Browse or Doing.Haggle)) return T("customer.they-are-busy");
        if (!apply) return null;
        // Being spoken to is the last thing a thief wants.
        k.Sly &= k.Stolen != 0;
        if (k.Doing == Doing.WantHelp) k.Timer = Math.Max(k.Timer, 40 * TicksPerSecond);
        if (k.Doing == Doing.Browse && k.Target != 0 && k.Wants.Exists(w => !w.Done)) { k.Doing = Doing.WantHelp; k.Timer = 40 * TicksPerSecond; }
        k.Helper = actor;
        return null;
    }

    /// <summary>Recommends a product to a shopper who asked for help. A customer, S product (empty: nothing suitable).</summary>
    private Msg? Advise(int actor, in Cmd c, bool apply)
    {
        if (CustomerById(c.A) is not { } k) return T("common.they-have-left");
        if (k.Doing != Doing.WantHelp) return T("customer.they-no-longer-need-help");
        var w = k.Wants.Find(x => !x.Done);
        if (w == null) return T("customer.they-no-longer-need-help");
        if (c.S != "" && (!Data.HasProduct(c.S) || OnShelf(c.S) == 0)) return T("customer.that-is-not-on-the");
        if (!apply) return null;
        k.Helper = 0;
        k.Say = default;
        Count("advice");
        if (c.S == "")
        {
            k.Service = 0.8;
            Speak(k, T("customer.thanks-for-being-honest"));
            Lost(k, "unsuitable", w.Category);
            w.Done = true;
            NextWish(k);
            return null;
        }
        var p = Data.P(c.S);
        var price = PriceOf(p.Id);
        double ratio = price / _market[p.Id].Price;
        bool category = p.Category == w.Category, suits = category && Fulfils(p, w), other = suits && !Suits(p, w), fits = suits && price <= w.Budget * 1.12;
        // Far above their need or budget feels like being sold to.
        bool pushy = suits && price > w.Budget * 1.12;
        double chance = fits ? Math.Min(0.96, 1.04 * Det.Pow(Math.Max(0.8, ratio), -k.Elasticity * 0.6)) : pushy && price < w.Budget * 1.35 ? 0.35 : 0.04;
        if (other) chance *= 0.45; // they came for the new model
        k.Service = fits ? 1.0 : pushy ? 0.45 : 0.3;
        AddXp(fits ? 3 : 1);
        if (_rCust.Chance(chance))
        {
            Speak(k, fits ? _rCust.Pick([T("customer.perfect-ill-take-it"), T("common.great-thank-you"), T("customer.that-sounds-right")]) : T("customer.well-if-you-say-so"));
            if (!fits) k.Fit = 0.35;
            TakeFromShelf(k, w, p, 0);
            if (!fits) k.Fit = 0.35;
            return null;
        }
        Speak(k, other && !pushy ? T("customer.ill-wait-for-the", Data.P(w.Product).Model) : !category ? T("customer.thats-not-what-i-asked") : pushy ? T("customer.thats-far-too-expensive") : !suits ? T("customer.that-wont-work-for-me") : T("customer.hmm-ill-think-about-it"));
        Lost(k, pushy ? "price" : other ? "stock" : fits ? "looking" : "advice", w.Category);
        w.Done = true;
        NextWish(k);
        return null;
    }

    private bool StartHaggle(Customer c, Want w, Choice pick)
    {
        double off = _rCust.Pick([0.02, 0.03, 0.04, 0.06]);
        if (pick.Price > w.Budget) off = Math.Max(off, Math.Ceiling((1 - w.Budget / pick.Price) * 100) / 100);
        if (off > 0.12) return false;
        c.Discount = 0;
        c.Offer = (pick.Price * (1 - off)).Shop();
        if (c.Offer >= pick.Price) return false;
        c.UnitId = pick.Unit;
        c.Doing = Doing.Haggle;
        c.Timer = (int)(24 / c.PatienceRate * TicksPerSecond);
        Speak(c, T("customer.would-you-take-for-the", c.Offer, pick.P.Model), 24);
        Say("help", c.Id, 1, c.X, c.Z);
        return true;
    }

    private Msg? Haggle(int actor, in Cmd c, bool apply)
    {
        if (CustomerById(c.A) is not { } k || k.Doing != Doing.Haggle) return T("customer.the-moment-has-passed");
        if (!apply) return null;
        k.Service = 0.85;
        AnswerHaggle(k, c.B == 1);
        return null;
    }

    private void AnswerHaggle(Customer c, bool yes)
    {
        var w = c.Wants.Find(x => !x.Done);
        c.Say = default;
        c.Doing = Doing.Browse;
        c.Timer = 8;
        if (w == null || !HasUnit(c.UnitId)) { NextWish(c); return; }
        var p = Data.P(U(c.UnitId).Product);
        var price = PriceFor(U(c.UnitId));
        var like = U(c.UnitId).Condition;
        double off = 1 - c.Offer / price;
        c.UnitId = 0;
        if (yes || (price <= w.Budget && _rCust.Chance(0.4)))
        {
            Speak(c, yes ? T("customer.deal") : T("customer.fine-full-price-then"));
            TakeFromShelf(c, w, p, yes ? off : 0, like);
            return;
        }
        Speak(c, T("customer.then-ill-look-elsewhere"));
        Lost(c, "price", w.Category);
        w.Done = true;
        NextWish(c);
    }

    // ---- leaving

    private void GoHome(Customer c, string reason)
    {
        if (c.Doing == Doing.Leave) return;
        foreach (var t in S.Tills) t.Queue.Remove(c.Id);
        c.Till = 0; c.Target = 0;
        c.Doing = Doing.Leave;
        c.Reason = reason;
        if (c.Visit is "repair" or "build" && c.JobId != 0) DropOffer(c);
        if (c.Visit == "collect" && !c.Bought && JobById(c.JobId) is { } waiting) waiting.Coming = false;
        if (c.Visit == "order" && !c.Bought && ContractById(c.OrderId) is { } order) order.Coming = false;
        if (c.Visit == "return" && !c.Bought && c.Service > 0.2) AddReview(c.Name, 20, T("customer.nobody-had-time-for-my"), false);
        if ((c.Visit == "" && !c.Sly && c.Reason is not ("caught" or "insulted")) || c.Bought) Rate(c);
        bool left = _rCust.Chance(0.5);
        float way = (left ? Nav.WayLeft : Nav.WayRight) + (c.Id % 5 - 2) * 0.16f;
        if (!Send(c, way, Nav.WayZ)) { c.Path.Clear(); c.Path.AddRange([Nav.DoorX, 1.5f, way, Nav.StreetZ, way, Nav.WayZ]); }
    }

    /// <summary>Forms the shopper's opinion, 0 to 100, and sometimes a public review.</summary>
    private void Rate(Customer c)
    {
        double score = c.Fit * 25 + c.PriceFeel * 20 + c.Wait * 20 + c.Service * 15 + c.Quality * 20;
        S.Today.Satisfaction += score;
        S.Today.Rated++;
        Remember(c, score);
        double extreme = Math.Abs(score - 65) / 35;
        if (c.Bought) AddXp(score > 75 ? 3 : 1);
        if (!c.Bought && c.Reason is "" or "looking") return;
        if (_rCust.Chance(c.Bought ? 0.12 + 0.18 * extreme : 0.05 + 0.10 * extreme)) AddReview(c.Name, score, WhyText(c, score), false);
        else S.Rating += (StarsOf(score) - S.Rating) * 0.008;
    }

    private static double StarsOf(double score) => Math.Clamp(1 + 4 * (score - 25) / 60, 1, 5);

    private void AddReview(string name, double score, Msg text, bool web)
    {
        int stars = (int)Math.Round(StarsOf(score));
        S.Reviews.Insert(0, new Review { Day = S.Day, Name = name, Stars = stars, Text = text, Web = web });
        if (S.Reviews.Count > 60) S.Reviews.RemoveAt(60);
        S.Rating = Math.Clamp(S.Rating + (stars - S.Rating) * 0.05, 1, 5);
        if (stars == 5) { AddXp(5); Count("five"); }
        Say("review", stars, 0, 0, 0, $"{name}: {text}");
    }
}
