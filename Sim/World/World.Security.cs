namespace PCShop.Sim;

// Shoplifters, cameras, and power cuts.
public sealed partial class World
{
    private static Msg NoPower => T("security.there-is-no-power");

    // ---- shoplifters

    private Building.Room? RoomAt(float x, float z)
    {
        foreach (var r in Data.Building.RoomsAt(S.Stage)) if (x >= r.X0 - 0.2f && x <= r.X1 + 0.2f && z >= r.Z0 - 0.2f && z <= r.Z1 + 0.2f) return r;
        return null;
    }

    /// <summary>Whether a camera hangs in the room that this place is in.</summary>
    public bool Watched(float x, float z)
    {
        if (RoomAt(x, z) is not { } room) return false;
        foreach (var f in S.Furniture) if (f.Def == "Camera" && RoomAt(f.X, f.Z) == room) return true;
        return false;
    }

    public int Cameras { get { int n = 0; foreach (var f in S.Furniture) if (f.Def == "Camera") n++; return n; } }

    /// <summary>How likely it is that the next shopper comes to steal.</summary>
    public double TheftRisk()
    {
        if (!S.Theft || S.Day < 4) return 0;
        double risk = 0.016 + 0.002 * S.Level;
        risk *= Cameras switch { 0 => 1, 1 => 0.7, 2 => 0.55, _ => 0.45 };
        if (S.Staff.Exists(s => s.Role == "adviser" && s.Working)) risk *= 0.8;
        return S.PowerOut ? risk * 2.5 : risk;
    }

    /// <summary>Fits in a pocket and is worth the trouble.</summary>
    public static bool Pocketable(ProductDef p) => p.W * p.H * p.D < 0.0042f && p.Price.N is > 800 and < 29_000;

    private bool Tempting(Furniture f)
    {
        // Glass cabinets are locked.
        if (!Data.F(f.Def).HoldsStock || Data.F(f.Def).Kind == "cabinet") return false;
        foreach (var l in f.Lanes) if (Pocketable(Data.P(l.Product)) && l.Units.Exists(id => U(id).Reserved == 0)) return true;
        return false;
    }

    /// <summary>Walks to a shelf with small things, or, with something in the pocket, to any other shelf to look harmless.</summary>
    private void Prowl(Customer c)
    {
        var pool = S.Furniture.Where(f => f.Id != c.Target && (c.Stolen != 0 ? Data.F(f.Def).HoldsStock : Tempting(f))).ToList();
        for (int tries = 0; tries < 6 && pool.Count > 0; tries++)
        {
            var f = _rLife.Pick(pool);
            var spots = SpotsOf(f);
            int i = _rLife.Range(0, spots.Count);
            if (S.Customers.Exists(o => o != c && o.Target == f.Id && o.Spot == i && o.Doing is Doing.Walk or Doing.Browse or Doing.WantHelp or Doing.Haggle) || !Send(c, spots[i].X, spots[i].Z)) continue;
            c.Target = f.Id; c.Spot = i; c.Doing = Doing.Walk; c.Next = Doing.Browse;
            return;
        }
        if (c.Stolen != 0) { GoHome(c, ""); return; }
        // Nothing worth taking: then they shop like everybody else.
        c.Sly = false;
        NextWish(c);
    }

    private void Pocket(Customer c)
    {
        // First it goes into the jacket, then they look at something else to seem harmless, then they leave.
        if (c.Stolen != 0) { if (c.Rounds++ == 0) Prowl(c); else GoHome(c, ""); return; }
        if (FurnitureById(c.Target) is not { } f || !Tempting(f)) { Prowl(c); return; }
        var close = S.Staff.Find(s => s.Working && s.Role is "adviser" or "stocker" or "cashier" && (s.X - c.X) * (s.X - c.X) + (s.Z - c.Z) * (s.Z - c.Z) < 2.6f);
        if (close != null && _rLife.Chance(0.5)) { c.Sly = false; c.Wants.Clear(); GoHome(c, "looking"); return; }
        var ids = f.Lanes.Where(l => Pocketable(Data.P(l.Product))).SelectMany(l => l.Units).Where(id => U(id).Reserved == 0).ToList();
        var u = U(_rLife.Pick(ids));
        string name = Data.P(u.Product).Name;
        Move(u, Place.Basket, c.Id);
        c.Stolen = u.Id;
        c.Wants.Clear();
        Say("pocket", c.Id, u.Id, c.X, c.Z, u.Product);
        if (!S.PowerOut && Watched(c.X, c.Z) && _rLife.Chance(0.92)) { c.Spotted = true; Note(T("security.camera-someone-has-pocketed-stop", Data.P(u.Product).Model), "bad"); }
        else if (S.Staff.Find(s => s.Working && s.Role is "adviser" or "stocker" && s.Z > -8.5f && (s.X - c.X) * (s.X - c.X) + (s.Z - c.Z) * (s.Z - c.Z) < 20) is { } witness && _rLife.Chance(0.25 + 0.05 * witness.Skill))
        {
            c.Spotted = true;
            Note(T("security.saw-someone-pocket-stop-them", First(witness), Data.P(u.Product).Model), "bad");
        }
        if (c.Spotted) Say("theft", c.Id, u.Id, c.X, c.Z, name);
        c.Rounds = 0;
        c.Timer = 18;
    }

    /// <summary>Out of the door with something in the pocket.</summary>
    private void Escape(Customer c)
    {
        var u = U(c.Stolen);
        S.Today.Stolen++;
        S.Today.StolenValue += u.Cost;
        S.Today.CostOfGoods += u.Cost;
        Count("stolen");
        if (c.Spotted) { Note(T("security.they-got-away-with", Data.P(u.Product).Name), "bad"); Say("escaped", c.Id, 0, c.X, c.Z); }
        Discard(u);
        c.Stolen = 0;
        c.Spotted = false;
    }

    /// <summary>In the evening it shows what is missing.</summary>
    private void CountStock()
    {
        if (S.Today.Stolen == 0) return;
        Note(T("security.stock-check-missing-worth", S.Today.Stolen, S.Today.StolenValue, Cameras == 0 ? T("security.a-security-camera-would-help") : ""), "bad");
        if (!S.Insured) return;
        var pays = S.Today.StolenValue * Economy.Insurance.Pays;
        if (pays > Taka.Zero) { Earn(pays, "claims", T("security.insurance-stolen-goods")); Note(T("security.the-insurance-pays", pays)); }
    }

    /// <summary>Asks somebody to show their pockets.</summary>
    private Msg? Confront(int actor, in Cmd c, bool apply)
    {
        if (CustomerById(c.A) is not { } k) return T("common.they-have-left");
        if (k.Z > 0.5f) return k.Doing == Doing.Arrive ? T("security.they-have-not-even-come") : T("security.they-are-already-outside");
        if (k.Visit != "") return T("security.they-are-here-on-business");
        if (k.Doing is Doing.Queue or Doing.AtTill or Doing.Sit) return T("security.they-are-about-to-pay");
        if (k.Checked) return T("security.you-have-already-asked-them");
        if (!apply) return null;
        k.Checked = true;
        Count("confronted");
        k.Say = default;
        if (k.Stolen != 0)
        {
            var u = U(k.Stolen);
            var h = HandOf(actor);
            if (actor <= MaxPlayers && h.Carton == 0 && CanCarry(actor, h, Data.P(u.Product))) Move(u, Place.Hand, actor); else PutAwaySomewhere(u);
            k.Stolen = 0; k.Sly = k.Spotted = false;
            Speak(k, _rLife.Pick([T("security.fine-here-take-it-back"), T("security.i-forgot-to-pay-sorry"), T("security.okay-okay-you-got-me")]));
            Say("caught", k.Id, u.Id, k.X, k.Z, u.Product);
            Note(T("security.you-got-back", Data.P(u.Product).Name), "good");
            Count("caught");
            AddXp(8);
            k.Speed = 1.75f;
            GoHome(k, "caught");
            return null;
        }
        if (k.Sly)
        {
            // Not yet: but now they know that somebody is watching.
            k.Sly = false;
            k.Wants.Clear();
            Speak(k, T("security.i-was-just-leaving"));
            GoHome(k, "looking");
            return null;
        }
        Speak(k, _rLife.Pick([T("security.excuse-me-i-was-only"), T("security.do-i-look-like-a"), T("security.how-rude-im-leaving")]));
        Note(T("security.had-taken-nothing-that-was", k.Name), "warn");
        Say("insulted", k.Id, 0, k.X, k.Z);
        if (RegularById(k.Regular) is { } r) r.Love -= 45;
        k.Service = 0; k.Quality *= 0.5;
        if (_rLife.Chance(0.7)) AddReview(k.Name, 14, Words(Insulted, k.Id), false);
        DropBasket(k);
        GoHome(k, "insulted");
        return null;
    }

    // ---- power

    /// <summary>Everything that is plugged in, in watts.</summary>
    public int Load() { int watts = (S.LightFinish == "led" ? 250 : 400) * S.Stage; foreach (var f in S.Furniture) watts += Data.F(f.Def).Watts; return watts; }

    private void PowerMinute()
    {
        if (S.PowerOut) { if (++S.PowerMinutes >= 80) PowerBack(T("security.the-caretaker-has-switched-the")); return; }
        if (!S.PowerCuts || S.Day < 4 || S.PowerDay == S.Day || S.Phase != Phase.Open || Minute < OpenMinute + 45 || Minute > CloseMinute - 75) return;
        double perDay = S.Weather == "storm" ? 0.30 : 0.065;
        foreach (var n in S.News) if (n.Kind == "storm" && n.Day <= S.Day && n.EndDay >= S.Day) perDay += 0.06;
        perDay += Math.Clamp((Load() - 3000) / 1000.0 * 0.01, 0, 0.05);
        if (_rLife.Chance(perDay / 540)) PowerCut();
    }

    /// <summary>The main switch trips: no light, no tills, no computers.</summary>
    private void PowerCut()
    {
        S.PowerOut = true;
        S.PowerDay = S.Day;
        S.PowerMinutes = 0;
        foreach (var pc in S.Pcs)
        {
            if (!pc.On) continue;
            if (pc.Busy == "install") pc.Os = "none";
            pc.On = false; pc.Busy = ""; pc.BusyTicks = 0; pc.Screen = default; pc.Code = "";
        }
        Count("powercuts");
        Say("powercut");
        Note(T("security.the-power-is-out-reset"), "bad");
    }

    private void PowerBack(Msg text)
    {
        S.PowerOut = false;
        S.PowerMinutes = 0;
        Say("powerback");
        Note(text, "good");
    }

    private Msg? ResetPower(bool apply)
    {
        if (!S.PowerOut) return T("security.the-power-is-on");
        if (!apply) return null;
        AddXp(6);
        Count("fuses");
        PowerBack(T("security.the-power-is-back"));
        return null;
    }

    /// <summary>Where to stand to reach the fuse box.</summary>
    public Spot FuseSpot()
    {
        foreach (var k in Data.Building.FixturesAt(1)) if (k.Kind == "fusebox") return new Spot(k.X, k.Z - 0.62f, 0, 1);
        return new Spot(4.6f, -9.3f, 0, 1);
    }

    /// <summary>One of the staff who know their way around goes to the fuse box. True while they are busy with it.</summary>
    private bool GoToFuse(Staff s)
    {
        if (s.Role is not ("technician" or "manager") || S.PowerMinutes < 4 || S.Staff.Find(o => o.Working && o.Role is "technician" or "manager") != s) return false;
        if (HandOf(s.Id).Carton != 0) return false;
        s.Task = "fuse";
        s.Status = T("security.looking-after-the-fuse-box");
        if (!Be(s, FuseSpot())) return true;
        if (Do(s.Id, new Cmd(Op.ResetPower)) == null) { s.Task = ""; s.Timer = 10; }
        return true;
    }

    // For automated checks and demonstrations.
    public void Strike() { if (!S.PowerOut) PowerCut(); }
    public int SendShopper(string category)
    {
        var c = MakeShopper();
        c.Sly = false; c.Wants.Clear();
        c.Wants.Add(new Want { Category = category, Budget = Data.Products.Where(p => p.Category == category).Max(p => p.Price) * 2 });
        Spawn(c);
        return c.Id;
    }
    public int SendThief() { var c = MakeShopper(); c.Sly = true; Spawn(c); return c.Id; }
    /// <summary>The next person with business at the counter comes now.</summary>
    public bool SendVisitor() => ServiceVisitor();
}
