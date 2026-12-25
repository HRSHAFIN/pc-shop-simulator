using System.Text.Json;

namespace PCShop.Sim;

/// <summary>Everything a player or a member of staff can do. One entry per action.</summary>
public enum Op : byte
{
    None, OpenShop, CloseShop, EndDay,
    PickCarton, DropCarton, RackCarton, StockUnit, BinCarton,
    TakeUnit, PutUnit, PutInCarton, ClearLane, SetPrice, SetSale,
    PlaceOrder, SetAutoOrder,
    Advise, Haggle, Greet,
    Scan, TakePayment, GiveChange,
    AcceptJob, DeclineJob, ReturnChoice, HandOver,
    StartJob, BenchPc, ShelvePc, TrayPut, TrayTake, Install, Uninstall, Screw, Cable, Paste, CleanPaste, Dust, Panel, Power, InstallOs, CleanOs, StressTest, FinishJob,
    OpenWeb, HideWeb, StartPacking, PackUnit, ChooseBox, AddPadding, AddPaper, TapeBox, PrintLabel, CancelWeb,
    Hire, Dismiss, SetPost, Train, Raise, Promote, Link,
    BuyFurniture, MoveFurniture, SellFurniture, Expand, SetFinish,
    TakeLoan, RepayLoan, StartAds, Rename, Join, Part, SkipGoals,
    Confront, ResetPower, TradeIn, AnswerContract, SetAside, AnswerLetter, SetDayOff, SetPolicy, SetRole,
    Claim, BuyTool,
}

/// <summary>One requested action with its details. Small enough to send over the network.</summary>
public readonly record struct Cmd(Op Op, int A = 0, int B = 0, int C = 0, float X = 0, float Z = 0, string S = "", long N = 0);

/// <summary>Something that happened, for the view to show or play.</summary>
public readonly record struct SimEvent(string Kind, int A = 0, int B = 0, float X = 0, float Z = 0, Msg Text = default, Taka Amount = default);

public sealed class NewGame
{
    public string ShopName { get; set; } = "Testbench";
    public string Mode { get; set; } = "career";
    public ulong Seed { get; set; } = 1;
    public string Player { get; set; } = "Owner";
    /// <summary>Starting money. Nothing: what the mode gives.</summary>
    public Taka Cash { get; set; }
    public int TaxPercent { get; set; } = 5;
    public double Visitors { get; set; } = 1;
    public double MarketMoves { get; set; } = 1;
    public bool Theft { get; set; } = true;
    public bool PowerCuts { get; set; } = true;
}

/// <summary>The shop and its rules. Moves forward in ticks of a tenth of a second; changes only through <see cref="Do"/>.</summary>
public sealed partial class World
{
    public const int TicksPerSecond = 10;
    public const int OpenMinute = 9 * 60, CloseMinute = 20 * 60, MorningMinute = 8 * 60 + 30;
    /// <summary>Actor ids 1 to 4 are players; staff use their own id, which is always above 100.</summary>
    public const int MaxPlayers = 4;

    public readonly GameData Data;
    public ShopState S { get; private set; }
    public readonly List<SimEvent> Events = [];

    private SeededRandom _rCust, _rMarket, _rJobs, _rStaff, _rWeb, _rMisc, _rLife;
    private readonly Dictionary<int, Unit> _units = [];
    private readonly Dictionary<int, Furniture> _furniture = [];
    private readonly Dictionary<int, (Lane Lane, Furniture Unit)> _lanes = [];
    private readonly Dictionary<int, Carton> _cartons = [];
    private readonly Dictionary<string, MarketItem> _market = [];
    public Nav Nav { get; private set; } = null!;
    /// <summary>Counts layout changes, so the view knows when to rebuild.</summary>
    public int LayoutVersion { get; private set; }
    public int StockVersion { get; private set; }

    private World(GameData data, ShopState state)
    {
        Data = data;
        S = state;
        ulong seed = state.Seed;
        SeededRandom Stream(int i) => state.Rng.Count > i ? SeededRandom.Restore(state.Rng[i], (ulong)i + 11) : new SeededRandom(seed, (ulong)i + 11);
        _rCust = Stream(0); _rMarket = Stream(1); _rJobs = Stream(2); _rStaff = Stream(3); _rWeb = Stream(4); _rMisc = Stream(5); _rLife = Stream(6);
        Index();
    }

    public static World Create(GameData data, NewGame g)
    {
        var w = new World(data, new ShopState { ShopName = Clean(g.ShopName, "Testbench"), Mode = g.Mode, Seed = g.Seed });
        w.SetUp(g);
        return w;
    }

    public static World Load(GameData data, string json)
    {
        var w = new World(data, JsonSerializer.Deserialize<ShopState>(Upgrade.Bring(json, data)) ?? throw new InvalidDataException("The save file is empty"));
        w.CatchUp();
        return w;
    }

    /// <summary>For saves from an older version: products that did not exist then come onto the market at their usual price.</summary>
    private void CatchUp()
    {
        foreach (var p in Data.Products)
        {
            if (_market.ContainsKey(p.Id)) continue;
            var m = new MarketItem { Product = p.Id, Price = p.Price, Rival = p.Price, History = [.. Enumerable.Repeat((int)p.Price.N, 30)] };
            S.Market.Add(m);
            _market.Add(p.Id, m);
        }
        // Older saves: whatever runs must be connected.
        foreach (var pc in S.Pcs) pc.Linked |= pc.On && !Laptop(pc);
    }

    public string Save()
    {
        S.Rng = [_rCust.State, _rMarket.State, _rJobs.State, _rStaff.State, _rWeb.State, _rMisc.State, _rLife.State];
        return JsonSerializer.Serialize(S);
    }

    /// <summary>A short number that differs when two computers no longer agree.</summary>
    public uint Checksum()
    {
        uint h = 2166136261;
        void Mix(long v) { unchecked { for (int i = 0; i < 8; i++) { h ^= (byte)(v >> (i * 8)); h *= 16777619; } } }
        Mix(S.Tick); Mix(S.Cash.N); Mix(S.Clock); Mix(S.NextId); Mix(S.Units.Count); Mix(S.Xp); Mix(S.Complaints.Count); Mix(S.Tools.Count); Mix((long)_rCust.State); Mix((long)_rJobs.State); Mix((long)_rStaff.State); Mix((long)_rWeb.State); Mix((long)_rLife.State); Mix(S.PowerOut ? 1 : 0);
        foreach (var c in S.Customers) { Mix(c.Id); Mix(BitConverter.SingleToInt32Bits(c.X)); Mix(BitConverter.SingleToInt32Bits(c.Z)); Mix((int)c.Doing); }
        foreach (var s in S.Staff) { Mix(BitConverter.SingleToInt32Bits(s.X)); Mix(BitConverter.SingleToInt32Bits(s.Z)); }
        return h;
    }

    private void Index()
    {
        _units.Clear(); _furniture.Clear(); _lanes.Clear(); _cartons.Clear(); _market.Clear();
        foreach (var u in S.Units) _units.Add(u.Id, u);
        foreach (var c in S.Cartons) _cartons.Add(c.Id, c);
        foreach (var m in S.Market) _market.Add(m.Product, m);
        foreach (var f in S.Furniture)
        {
            _furniture.Add(f.Id, f);
            foreach (var l in f.Lanes) _lanes.Add(l.Id, (l, f));
        }
        Nav = new Nav(Data.Building);
        LayoutChanged();
        Nav.MarkCartons(S, Data);
    }

    private void LayoutChanged() { LayoutVersion++; StockVersion++; Nav.Rebuild(S, Data); }

    private int NewId() => ++S.NextId;
    private void Say(string kind, int a = 0, int b = 0, float x = 0, float z = 0, Msg text = default, Taka amount = default) => Events.Add(new SimEvent(kind, a, b, x, z, text, amount));
    /// <summary>With a name or an id instead of a sentence, for example a product or a slot.</summary>
    private void Say(string kind, int a, int b, float x, float z, string about, Taka amount = default) => Say(kind, a, b, x, z, Msg.Plain(about), amount);
    /// <summary>A message for the players' notification list. Tone: info, good, bad or warn.</summary>
    private void Note(Msg text, string tone = "info") => Events.Add(new SimEvent("note:" + tone, Text: text));
    private void Count(string key, int by = 1) => S.Counters[key] = S.Counters.GetValueOrDefault(key) + by;
    public int Counted(string key) => S.Counters.GetValueOrDefault(key);
    private static string Clean(string s, string fallback) { s = new string((s ?? "").Where(c => !char.IsControl(c)).ToArray()).Trim(); return s.Length == 0 ? fallback : s.Length > 24 ? s[..24].Trim() : s; }

    public int Minute => S.Clock / 10;
    public string ClockText => Time(Minute);
    /// <summary>A time in the shop, from minutes after midnight.</summary>
    public static string Time(int minute) => $"{minute / 60:00}:{minute % 60:00}";
    /// <summary>The name of a weekday, counted from 0 for Monday.</summary>
    public static Msg Weekday(int n) => T($"weekday.{n % 7}");
    public static Msg WeekdayOf(int day) => Weekday(day - 1);
    /// <summary>The name of a weekday in two or three letters, 0 is Monday.</summary>
    public static Msg DayShort(int n) => T($"weekday-short.{n % 7}");

    public Unit U(int id) => _units[id];
    public bool HasUnit(int id) => _units.ContainsKey(id);
    public Furniture? FurnitureById(int id) => _furniture.GetValueOrDefault(id);
    public Carton? CartonById(int id) => _cartons.GetValueOrDefault(id);
    public (Lane Lane, Furniture Unit)? LaneById(int id) => _lanes.TryGetValue(id, out var l) ? l : null;
    public MarketItem Market(string product) => _market[product];
    public Customer? CustomerById(int id) { foreach (var c in S.Customers) if (c.Id == id) return c; return null; }
    public Staff? StaffById(int id) { foreach (var c in S.Staff) if (c.Id == id) return c; return null; }
    public Till? TillById(int id) { foreach (var c in S.Tills) if (c.Id == id) return c; return null; }
    public Contract? ContractById(int id) { foreach (var c in S.Contracts) if (c.Id == id) return c; return null; }
    public Regular? RegularById(int id) { foreach (var c in S.Regulars) if (c.Id == id) return c; return null; }
    public PcJob? JobById(int id) { foreach (var c in S.Jobs) if (c.Id == id) return c; return null; }
    public Pc? PcById(int id) { foreach (var c in S.Pcs) if (c.Id == id) return c; return null; }
    public WebOrder? WebById(int id) { foreach (var c in S.WebOrders) if (c.Id == id) return c; return null; }
    /// <summary>What someone carries. For someone who never carried anything this is an empty stand-in that is not part of the save.</summary>
    public Hand HandOf(int actor)
    {
        foreach (var h in S.Hands) if (h.Actor == actor) return h;
        return new Hand { Actor = actor };
    }

    private void GiveHands(int actor)
    {
        foreach (var h in S.Hands) if (h.Actor == actor) return;
        S.Hands.Add(new Hand { Actor = actor });
    }

    /// <summary>Tries an action. Returns null when it was done, or the reason it was refused.</summary>
    public Msg? Do(int actor, in Cmd c)
    {
        if (Run(actor, c, false) is { } no) return no;
        GiveHands(actor);
        var late = Run(actor, c, true);
        if (late == null && actor > MaxPlayers) Credit(actor, c);
        return late;
    }

    /// <summary>The reason an action would be refused, or null. Changes nothing.</summary>
    public Msg? Check(int actor, in Cmd c) => Run(actor, c, false);

    // Each handler first checks, returning a reason in plain words, and changes things only when apply is true.
    private Msg? Run(int actor, in Cmd c, bool apply) => c.Op switch
    {
        Op.OpenShop => OpenShop(apply), Op.CloseShop => CloseShop(apply), Op.EndDay => EndDay(apply),
        Op.PickCarton => PickCarton(actor, c, apply), Op.DropCarton => DropCarton(actor, c, apply), Op.RackCarton => RackCarton(actor, c, apply), Op.StockUnit => StockUnit(actor, c, apply), Op.BinCarton => BinCarton(actor, c, apply),
        Op.TakeUnit => TakeUnit(actor, c, apply), Op.PutUnit => PutUnit(actor, c, apply), Op.PutInCarton => PutInCarton(actor, c, apply), Op.ClearLane => ClearLane(c, apply), Op.SetPrice => SetPrice(c, apply), Op.SetSale => SetSale(c, apply),
        Op.PlaceOrder => PlaceOrder(c, apply), Op.SetAutoOrder => SetAutoOrder(c, apply), Op.Claim => Claim(c, apply), Op.BuyTool => BuyTool(c, apply),
        Op.Advise => Advise(actor, c, apply), Op.Haggle => Haggle(actor, c, apply), Op.Greet => Greet(actor, c, apply),
        Op.Scan => Scan(c, apply), Op.TakePayment => TakePayment(c, apply), Op.GiveChange => GiveChange(c, apply),
        Op.AcceptJob => AcceptJob(c, apply), Op.DeclineJob => DeclineJob(c, apply), Op.ReturnChoice => ReturnChoice(c, apply), Op.HandOver => HandOver(c, apply),
        Op.StartJob => StartJob(c, apply), Op.BenchPc => BenchPc(actor, c, apply), Op.ShelvePc => ShelvePc(c, apply), Op.TrayPut => TrayPut(actor, c, apply), Op.TrayTake => TrayTake(actor, c, apply),
        Op.Install => Install(c, apply), Op.Uninstall => Uninstall(c, apply), Op.Screw => ScrewPart(c, apply), Op.Cable => CableOp(c, apply), Op.Paste => PasteOp(c, apply), Op.CleanPaste => CleanPaste(c, apply), Op.Dust => DustOp(c, apply),
        Op.Panel => PanelOp(c, apply), Op.Link => LinkOp(c, apply), Op.Power => PowerOp(c, apply), Op.InstallOs => InstallOs(c, apply), Op.CleanOs => CleanOs(c, apply), Op.StressTest => StressTest(c, apply), Op.FinishJob => FinishJob(c, apply),
        Op.OpenWeb => OpenWeb(c, apply), Op.HideWeb => HideWeb(c, apply), Op.StartPacking => StartPacking(c, apply), Op.PackUnit => PackUnit(actor, c, apply), Op.ChooseBox => ChooseBox(c, apply), Op.AddPadding => AddPadding(c, apply), Op.AddPaper => AddPaper(c, apply),
        Op.TapeBox => TapeBox(actor, c, apply), Op.PrintLabel => PrintLabel(c, apply), Op.CancelWeb => CancelWeb(c, apply),
        Op.Hire => Hire(c, apply), Op.Dismiss => Dismiss(c, apply), Op.SetPost => SetPost(c, apply), Op.Train => Train(c, apply), Op.Raise => Raise(c, apply), Op.Promote => Promote(c, apply),
        Op.BuyFurniture => BuyFurniture(c, apply), Op.MoveFurniture => MoveFurniture(c, apply), Op.SellFurniture => SellFurniture(c, apply), Op.Expand => Expand(apply), Op.SetFinish => SetFinish(c, apply),
        Op.TakeLoan => TakeLoan(c, apply), Op.RepayLoan => RepayLoan(c, apply), Op.StartAds => StartAds(c, apply), Op.Rename => Rename(c, apply), Op.Join => Join(actor, c, apply), Op.Part => PartWays(actor, apply), Op.SkipGoals => SkipGoals(apply),
        Op.Confront => Confront(actor, c, apply), Op.ResetPower => ResetPower(apply), Op.TradeIn => TradeIn(actor, c, apply), Op.AnswerContract => AnswerContract(c, apply), Op.SetAside => SetAside(c, apply),
        Op.AnswerLetter => AnswerLetter(c, apply), Op.SetDayOff => SetDayOff(c, apply), Op.SetPolicy => SetPolicy(c, apply), Op.SetRole => SetRole(c, apply),
        _ => T("shop.unknown-action"),
    };

    /// <summary>One tenth of a second.</summary>
    public void Step()
    {
        S.Tick++;
        if (S.Phase is Phase.Open or Phase.Closing)
        {
            S.Clock++;
            if (S.Clock % 10 == 0) MinutePassed();
        }
        StepCustomers();
        StepTills();
        StepStaff();
        if (S.Phase == Phase.Closing && S.Customers.Count == 0) EnterNight();
        if (S.Tick % 10 == 0) CheckGoals();
    }

    private void MinutePassed()
    {
        ArriveDeliveries();
        if (S.Phase == Phase.Open)
        {
            SpawnCustomers();
            WebMinute();
            if (Minute >= CloseMinute) BeginClosing();
        }
        PowerMinute();
        LetterMinute();
        CourierMinute();
        ClaimMinute();
    }

    private Msg? OpenShop(bool apply)
    {
        if (S.Phase == Phase.Open) return T("shop.the-shop-is-already-open");
        if (S.Phase != Phase.Morning) return T("shop.the-day-is-over-end");
        if (!apply) return null;
        S.Phase = Phase.Open;
        S.Clock = OpenMinute * 10;
        S.NextVisitor = 0.3;
        Say("open");
        Note(T("shop.the-shop-is-open"), "good");
        return null;
    }

    private Msg? CloseShop(bool apply)
    {
        if (S.Phase != Phase.Open) return T("shop.the-shop-is-not-open");
        if (!apply) return null;
        BeginClosing();
        return null;
    }

    private void BeginClosing()
    {
        S.Phase = Phase.Closing;
        foreach (var c in S.Customers)
            if (c.Doing is Doing.Arrive or Doing.Browse or Doing.Walk or Doing.Demo or Doing.Sit && c.Basket.Count == 0 && (c.Visit == "" || c.Doing == Doing.Arrive)) GoHome(c, "");
        Say("close");
        Note(T("shop.closed-the-last-customers-are"));
    }

    private void EnterNight()
    {
        S.Phase = Phase.Night;
        Say("night");
        Note(T("shop.everyone-has-left-end-the"));
        CountStock();
    }

    private Msg? Join(int actor, in Cmd c, bool apply)
    {
        if (actor < 1 || actor > MaxPlayers) return T("shop.the-shop-is-full");
        if (!apply) return null;
        string name = Clean(c.S, "Player " + actor);
        if (S.Hands.Exists(h => h.Actor != actor && h.Actor <= MaxPlayers && h.Name == name)) name += " " + actor;
        HandOf(actor).Name = name;
        return null;
    }

    /// <summary>A player leaves: whatever they carried stays in the shop.</summary>
    private Msg? PartWays(int actor, bool apply)
    {
        if (!apply) return null;
        var h = HandOf(actor);
        if (h.Carton != 0 && _cartons.TryGetValue(h.Carton, out var k)) { var (x, z) = FreeDropSpot(Data.P(k.Product)); Stand(k, x, z); }
        foreach (int u in h.Units.ToArray()) PutAwaySomewhere(U(u));
        S.Hands.Remove(h);
        StockVersion++;
        return null;
    }

    private Msg? Rename(in Cmd c, bool apply)
    {
        if (string.IsNullOrWhiteSpace(c.S)) return T("shop.a-shop-needs-a-name");
        if (apply) { S.ShopName = Clean(c.S, S.ShopName); Say("renamed"); }
        return null;
    }
}
