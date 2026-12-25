using System.Text.Json.Serialization;

namespace PCShop.Sim;

// Everything that is saved. Plain data only; the behaviour is in World.*.cs.

public enum Phase { Morning, Open, Closing, Night }

/// <summary>Hidden or visible condition of one item.</summary>
public enum Defect { None, Dead, Unstable, Cosmetic }

/// <summary>What an item has been through. Everybody can see it: it is written on the price tag.</summary>
public enum Condition { New, Opened, Refurbished, Used }

public enum Place { Gone, Lane, Carton, Hand, Basket, Till, Parcel, Pc, Tray, Lost }

/// <summary>One physical item. It is always in exactly one place.</summary>
public sealed class Unit
{
    public int Id { get; set; }
    public string Product { get; set; } = "";
    /// <summary>What it cost to buy, delivery included.</summary>
    public Taka Cost { get; set; }
    public Defect Defect { get; set; }
    public Condition Condition { get; set; }
    /// <summary>Not new any more: opened, refurbished or used.</summary>
    [JsonIgnore] public bool Used => Condition != Condition.New;
    public string Supplier { get; set; } = "";
    public Place At { get; set; }
    /// <summary>Lane, carton, actor, customer, till, order or PC id, depending on the place.</summary>
    public int AtId { get; set; }
    /// <summary>Online order this item is reserved for, or 0.</summary>
    public int Reserved { get; set; }
}

/// <summary>A strip of shelf that holds one product: the label stays when it is empty.</summary>
public sealed class Lane
{
    public int Id { get; set; }
    public int Level { get; set; }
    /// <summary>Left edge from the left end of the usable shelf, in metres.</summary>
    public float X { get; set; }
    public string Product { get; set; } = "";
    public List<int> Units { get; set; } = [];
}

public sealed class Furniture
{
    public int Id { get; set; }
    public string Def { get; set; } = "";
    public float X { get; set; }
    public float Z { get; set; }
    /// <summary>Quarter turns; 0 faces the street.</summary>
    public int Rot { get; set; }
    public List<Lane> Lanes { get; set; } = [];
}

public sealed class Carton
{
    public int Id { get; set; }
    public string Product { get; set; } = "";
    public List<int> Units { get; set; } = [];
    public string Supplier { get; set; } = "";
    /// <summary>Rack it stands on (with slot), or 0 when on the floor.</summary>
    public int Rack { get; set; }
    public int Slot { get; set; }
    /// <summary>Actor carrying it, or 0.</summary>
    public int Holder { get; set; }
    public float X { get; set; }
    public float Z { get; set; }
    /// <summary>Height of its underside: 0 on the floor, higher on top of other cartons.</summary>
    public float Y { get; set; }
    public int Rot { get; set; }
    /// <summary>It was dropped on the way: a dented corner, and maybe damage inside.</summary>
    public bool Crushed { get; set; }
}

/// <summary>Something wrong with a delivery that the supplier should pay for.</summary>
public sealed class Complaint
{
    public int Id { get; set; }
    public string Supplier { get; set; } = "";
    public string Product { get; set; } = "";
    public int Carton { get; set; }
    /// <summary>The carton is crushed; otherwise pieces are missing.</summary>
    public bool Crushed { get; set; }
    /// <summary>Pieces in the crushed carton, or how many are missing.</summary>
    public int Pieces { get; set; }
    /// <summary>What these pieces cost.</summary>
    public Taka Value { get; set; }
    public int Day { get; set; }
    /// <summary>Somebody has noticed it.</summary>
    public bool Found { get; set; }
}

public sealed class OrderLine { public string Product { get; set; } = ""; public int Qty { get; set; } public Taka Cost { get; set; } }

public sealed class PurchaseOrder
{
    public int Id { get; set; }
    public string Supplier { get; set; } = "";
    public List<OrderLine> Lines { get; set; } = [];
    public Taka Total { get; set; }
    public int Day { get; set; }
    public int DueDay { get; set; }
    /// <summary>Minute of the day the van arrives.</summary>
    public int DueMinute { get; set; }
    public bool Arrived { get; set; }
}

public sealed class MarketItem
{
    public string Product { get; set; } = "";
    public double Demand { get; set; } = 1;
    public double Supply { get; set; } = 1;
    public double Noise { get; set; }
    /// <summary>Slowly falls as a product ages.</summary>
    public double Life { get; set; } = 1;
    public Taka Price { get; set; }
    public Taka Rival { get; set; }
    public List<int> History { get; set; } = [];
}

public sealed class NewsItem
{
    public int Id { get; set; }
    public int Day { get; set; }
    public int EndDay { get; set; }
    public string Kind { get; set; } = "";
    public string Category { get; set; } = "";
    public string Brand { get; set; } = "";
    public double Demand { get; set; } = 1;
    public double Supply { get; set; } = 1;
    public double Visitors { get; set; } = 1;
    /// <summary>The story from market.json, or "" for news about new models.</summary>
    public string Story { get; set; } = "";
    public Msg Title { get; set; }
    public Msg Text { get; set; }
    /// <summary>News about single products touches only these: ids with commas between them.</summary>
    public string Products { get; set; } = "";
    /// <summary>The product in the picture.</summary>
    public string Shows { get; set; } = "";
}

public enum CustomerType { Budget, Student, FirstTimer, Gamer, Enthusiast, Creator, Office, Comparer, Visitor }

public enum Doing { Arrive, Walk, Browse, WantHelp, Haggle, Queue, AtTill, AtService, Sit, Demo, Leave, Gone }

public sealed class Want
{
    public string Category { get; set; } = "";
    public string Brand { get; set; } = "";
    public int MinPerf { get; set; }
    public Taka Budget { get; set; }
    public int Qty { get; set; } = 1;
    public bool Done { get; set; }
    /// <summary>Furniture already looked at.</summary>
    public List<int> Seen { get; set; } = [];
    /// <summary>A match for the customer's own PC, for example "DDR5" or "CV5".</summary>
    public string Fits { get; set; } = "";
    /// <summary>What somebody says who sells a used part.</summary>
    public Msg Story { get; set; }
    /// <summary>Why something is brought back: dead, crash, scratch, unfit or mind.</summary>
    public string Why { get; set; } = "";
    /// <summary>Exactly this product and nothing else: the new model everybody talks about.</summary>
    public string Product { get; set; } = "";
    /// <summary>Has sat in the chair on display.</summary>
    public bool Tried { get; set; }
}

public class Mover
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Look { get; set; }
    public float X { get; set; }
    public float Z { get; set; }
    public float DirX { get; set; }
    public float DirZ { get; set; } = -1;
    public float Speed { get; set; } = 1.2f;
    /// <summary>Remaining corners of the route: x, z, x, z ...</summary>
    public List<float> Path { get; set; } = [];
    public bool Moving { get; set; }
    public int Stuck { get; set; }
}

public sealed class Customer : Mover
{
    public CustomerType Type { get; set; }
    public Doing Doing { get; set; }
    /// <summary>What to do on arrival at the end of the path.</summary>
    public Doing Next { get; set; }
    public int Timer { get; set; }
    public List<Want> Wants { get; set; } = [];
    public List<int> Basket { get; set; } = [];
    public double Patience { get; set; } = 100;
    public double PatienceRate { get; set; } = 1;
    public double Elasticity { get; set; } = 2.5;
    public int Knowledge { get; set; }
    public int Target { get; set; }
    public int Spot { get; set; }
    public int Till { get; set; }
    // Satisfaction parts, 0 to 1.
    public double Fit { get; set; } = 0.75;
    public double PriceFeel { get; set; } = 0.7;
    public double Wait { get; set; } = 1;
    public double Service { get; set; } = 0.6;
    public double Quality { get; set; } = 0.8;
    public bool Bought { get; set; }
    /// <summary>Why they leave: "" or stock, soldout, unsuitable, budget, price, looking, nohelp, advice, queue, caught or insulted.</summary>
    public string Reason { get; set; } = "";
    public Msg Say { get; set; }
    public int SayTimer { get; set; }
    /// <summary>"", repair, build, return, pickup, collect, sell or order; returned after a refusal.</summary>
    public string Visit { get; set; } = "";
    public int JobId { get; set; }
    public int OrderId { get; set; }
    public int UnitId { get; set; }
    public Taka Offer { get; set; }
    public int Helper { get; set; }
    public double Discount { get; set; }
    public bool Female { get; set; }
    public int EnterTick { get; set; }
    /// <summary>What they paid on this visit.</summary>
    public Taka Paid { get; set; }
    /// <summary>Came to take something without paying. Stolen is the item in their pocket, Spotted that somebody saw it.</summary>
    public bool Sly { get; set; }
    public int Stolen { get; set; }
    public bool Spotted { get; set; }
    /// <summary>The regular customer this is, or 0.</summary>
    public int Regular { get; set; }
    /// <summary>Selling something used: the least they accept, what is really wrong with it, and what a test showed.</summary>
    public Taka Floor { get; set; }
    public Defect Hidden { get; set; }
    public Defect Found { get; set; }
    public bool Checked { get; set; }
    public int Rounds { get; set; }
}

public enum TillStep { Idle, Scan, Pay, Change, Done }

public sealed class Till
{
    /// <summary>Same id as the counter it stands on.</summary>
    public int Id { get; set; }
    public List<int> Queue { get; set; } = [];
    public int Customer { get; set; }
    public List<int> Units { get; set; } = [];
    public List<int> Scanned { get; set; } = [];
    public TillStep Step { get; set; }
    public bool Card { get; set; }
    public Taka Due { get; set; }
    public Taka Tendered { get; set; }
    public int Timer { get; set; }
    /// <summary>Staff member working here, or 0.</summary>
    public int Staff { get; set; }
}

public sealed class WebOrder
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Town { get; set; } = "";
    public List<OrderLine> Lines { get; set; } = [];
    /// <summary>pickup, local, standard or express.</summary>
    public string Method { get; set; } = "standard";
    public Taka Total { get; set; }
    public int Day { get; set; }
    public int ShipBy { get; set; }
    /// <summary>new, packing, packed, out, sent, delivered, returned or cancelled.</summary>
    public string Status { get; set; } = "new";
    public List<int> Units { get; set; } = [];
    public string Box { get; set; } = "";
    public bool Padding { get; set; }
    public bool Paper { get; set; }
    public bool Taped { get; set; }
    public string Label { get; set; } = "";
    public int ArriveDay { get; set; }
    public int Table { get; set; }
    public double Damage { get; set; }
    /// <summary>The employee who is taking it to the customer, or 0.</summary>
    public int Driver { get; set; }
}

public sealed class Staff : Mover
{
    public string Role { get; set; } = "";
    public int Skill { get; set; }
    public int Energy { get; set; } = 100;
    public double Morale { get; set; } = 70;
    public Taka Wage { get; set; }
    public int HiredDay { get; set; }
    public bool Working { get; set; }
    public string Task { get; set; } = "";
    public int Target { get; set; }
    public int Timer { get; set; }
    public int Post { get; set; }
    public int Xp { get; set; }
    /// <summary>What they are doing, for people to read.</summary>
    public Msg Status { get; set; }
    public bool Female { get; set; }
    /// <summary>Days off: one bit for each weekday, Monday first.</summary>
    public int Off { get; set; }
    /// <summary>Days worked since the last day off.</summary>
    public int Streak { get; set; }
    /// <summary>0, or 1 for somebody who was promoted.</summary>
    public int Rank { get; set; }
    /// <summary>Pieces of work finished: today, on the last day of work, and in all.</summary>
    public int Done { get; set; }
    public int LastDone { get; set; }
    public int DoneInAll { get; set; }
    /// <summary>Tens of seconds at work today, and how many of them with something to do.</summary>
    public int Shift { get; set; }
    public int Busy { get; set; }
    /// <summary>The busy share of the last day of work in percent; -1 before the first.</summary>
    public int LastLoad { get; set; } = -1;
}

/// <summary>Somebody who likes the shop and keeps coming back.</summary>
public sealed class Regular
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Look { get; set; }
    public bool Female { get; set; }
    public CustomerType Type { get; set; }
    public int Visits { get; set; }
    public int Since { get; set; }
    public int LastDay { get; set; }
    public int NextDay { get; set; }
    /// <summary>How much they like the shop, 0 to 100. Below a limit they stay away for good.</summary>
    public double Love { get; set; } = 60;
    public Taka Spent { get; set; }
}

/// <summary>A company that wants many things at once, for a fixed price and by a certain day.</summary>
public sealed class Contract
{
    public int Id { get; set; }
    public string Company { get; set; } = "";
    public string Contact { get; set; } = "";
    public int Look { get; set; }
    public bool Female { get; set; }
    /// <summary>Cost is the agreed price of one item.</summary>
    public List<OrderLine> Lines { get; set; } = [];
    public Taka Price { get; set; }
    public Msg Story { get; set; }
    public int Day { get; set; }
    /// <summary>Last day to accept the offer.</summary>
    public int AnswerBy { get; set; }
    public int DueDay { get; set; }
    /// <summary>offer, open, ready, delivered, failed or declined.</summary>
    public string Status { get; set; } = "offer";
    /// <summary>When everything was set aside; the buyer comes some time later.</summary>
    public int ReadyDay { get; set; }
    public int ReadyMinute { get; set; }
    public bool Coming { get; set; }
}

/// <summary>Something that lasts for some days, from the first to the last one. Cost is what it takes to put it right.</summary>
public sealed class Effect { public string Kind { get; set; } = ""; public int From { get; set; } public int Until { get; set; } public Taka Cost { get; set; } }

/// <summary>A letter that asks for a decision.</summary>
public sealed class Letter
{
    public int Id { get; set; }
    public string Kind { get; set; } = "";
    public int Day { get; set; }
    /// <summary>Last day to answer.</summary>
    public int EndDay { get; set; }
    public Taka Cost { get; set; }
    /// <summary>What it is about, for example a product.</summary>
    public string About { get; set; } = "";
    public int Amount { get; set; }
}

public sealed class Review
{
    public int Day { get; set; }
    public string Name { get; set; } = "";
    public int Stars { get; set; }
    public Msg Text { get; set; }
    public bool Web { get; set; }
}

public sealed class LedgerEntry { public int Day { get; set; } public string Kind { get; set; } = ""; public Taka Amount { get; set; } public Msg Note { get; set; } }

public sealed class DayStats
{
    public int Day { get; set; }
    public int Visitors { get; set; }
    public int Buyers { get; set; }
    public int UnitsSold { get; set; }
    public int WebOrders { get; set; }
    public int Jobs { get; set; }
    public double Satisfaction { get; set; }
    public int Rated { get; set; }
    public Taka Cash { get; set; }
    public Taka CostOfGoods { get; set; }
    public SortedDictionary<string, Taka> Money { get; set; } = new(StringComparer.Ordinal);
    public SortedDictionary<string, Taka> SalesByCategory { get; set; } = new(StringComparer.Ordinal);
    public SortedDictionary<string, int> SoldByProduct { get; set; } = new(StringComparer.Ordinal);
    /// <summary>Why people left without buying, for example "price|gpu". The reasons are those of <see cref="Customer.Reason"/>.</summary>
    public SortedDictionary<string, int> Lost { get; set; } = new(StringComparer.Ordinal);
    /// <summary>Items that were taken without paying, and what they had cost.</summary>
    public int Stolen { get; set; }
    public Taka StolenValue { get; set; }
}

/// <summary>A running loan. Id is that of the offer, or rescue for the emergency loan.</summary>
public sealed class Loan { public string Id { get; set; } = ""; public Taka Left { get; set; } public Taka PerDay { get; set; } public double Rate { get; set; } [JsonIgnore] public Msg Name => T($"loan.{Id}"); }

public sealed class Sold
{
    public int Unit { get; set; }
    public string Product { get; set; } = "";
    public int Day { get; set; }
    public Taka Price { get; set; }
    public string Customer { get; set; } = "";
    public int ReturnDay { get; set; }
    /// <summary>Why it will come back: dead, crash, scratch, unfit or mind.</summary>
    public string Why { get; set; } = "";
    public Condition Condition { get; set; }
    /// <summary>Who delivered it, and what it had cost: a supplier pays for faults under warranty.</summary>
    public string Supplier { get; set; } = "";
    public Taka Cost { get; set; }
    /// <summary>The last day of its warranty.</summary>
    public int Until { get; set; }
    public int Look { get; set; }
    public bool Female { get; set; }
}

public sealed class Hand
{
    public int Actor { get; set; }
    public int Carton { get; set; }
    public List<int> Units { get; set; } = [];
    public string Name { get; set; } = "";
}

/// <summary>The whole saved game.</summary>
public sealed class ShopState
{
    public int Version { get; set; } = Upgrade.Now;
    public string ShopName { get; set; } = "Testbench";
    public string Mode { get; set; } = "career";
    public ulong Seed { get; set; }
    public List<ulong> Rng { get; set; } = [];
    public int NextId { get; set; } = 100;
    public int Tick { get; set; }
    public int Day { get; set; } = 1;
    /// <summary>Tenths of a minute since midnight.</summary>
    public int Clock { get; set; }
    public Phase Phase { get; set; }
    public int Stage { get; set; } = 1;
    public string Weather { get; set; } = "sun";

    public Taka Cash { get; set; }
    public Taka TaxDue { get; set; }
    public List<Loan> Loans { get; set; } = [];
    public List<LedgerEntry> Ledger { get; set; } = [];
    public List<DayStats> Days { get; set; } = [];
    public DayStats Today { get; set; } = new();
    public int DebtDays { get; set; }

    public int Xp { get; set; }
    public int Level { get; set; } = 1;
    public double Rating { get; set; } = 3.6;
    public List<Review> Reviews { get; set; } = [];
    public SortedDictionary<string, int> Counters { get; set; } = new(StringComparer.Ordinal);
    public int Goal { get; set; }
    /// <summary>Countdown to the next shopper and the next online order.</summary>
    public double NextVisitor { get; set; }
    public double NextWeb { get; set; }

    public List<Unit> Units { get; set; } = [];
    public List<Furniture> Furniture { get; set; } = [];
    public List<Carton> Cartons { get; set; } = [];
    public List<Hand> Hands { get; set; } = [];
    public SortedDictionary<string, Taka> Prices { get; set; } = new(StringComparer.Ordinal);
    public SortedDictionary<string, int> Sale { get; set; } = new(StringComparer.Ordinal);

    public List<MarketItem> Market { get; set; } = [];
    public List<NewsItem> News { get; set; } = [];
    public List<PurchaseOrder> Orders { get; set; } = [];
    public List<Complaint> Complaints { get; set; } = [];
    public SortedDictionary<string, int> SupplierTrust { get; set; } = new(StringComparer.Ordinal);
    public SortedDictionary<string, int> AutoOrder { get; set; } = new(StringComparer.Ordinal);

    public List<Customer> Customers { get; set; } = [];
    public List<Till> Tills { get; set; } = [];
    public List<Sold> SoldLog { get; set; } = [];

    public bool WebOpen { get; set; }
    public List<WebOrder> WebOrders { get; set; } = [];
    public SortedDictionary<string, bool> WebHidden { get; set; } = new(StringComparer.Ordinal);
    public List<PcJob> Jobs { get; set; } = [];
    public List<Pc> Pcs { get; set; } = [];
    public List<Staff> Staff { get; set; } = [];
    public List<Staff> Applicants { get; set; } = [];

    public string FloorFinish { get; set; } = "oak";
    public string WallFinish { get; set; } = "white";
    public string AccentFinish { get; set; } = "teal";
    public string LightFinish { get; set; } = "neutral";
    /// <summary>Equipment the shop owns, by id.</summary>
    public List<string> Tools { get; set; } = [];
    public string AdCampaign { get; set; } = "";
    public int AdDaysLeft { get; set; }

    // How this game was set up.
    public double VolatilitySetting { get; set; } = 1;
    public double DemandSetting { get; set; } = 1;
    /// <summary>Sales tax in percent of the price before tax.</summary>
    public int TaxPercent { get; set; } = 5;
    public bool Theft { get; set; } = true;
    public bool PowerCuts { get; set; } = true;

    public List<Regular> Regulars { get; set; } = [];
    public bool Loyalty { get; set; }
    public List<Contract> Contracts { get; set; } = [];
    public List<Letter> Letters { get; set; } = [];
    /// <summary>The kinds of the latest letters, so that they do not repeat.</summary>
    public List<string> LetterLog { get; set; } = [];
    public bool Insured { get; set; }
    public List<Effect> Effects { get; set; } = [];
    public bool PowerOut { get; set; }
    /// <summary>Minutes since the power went off, and the last day it did.</summary>
    public int PowerMinutes { get; set; }
    public int PowerDay { get; set; }
    /// <summary>The day of the next gaming evening, or 0.</summary>
    public int EventDay { get; set; }
    [JsonIgnore] public bool Sandbox => Mode == "sandbox";
}
