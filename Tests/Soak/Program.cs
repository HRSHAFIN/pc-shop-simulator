using System.Diagnostics;
using PCShop.Sim;

// Lets the automated shopkeeper run shops for many days and reports how they do.
// Usage: Soak days seed[,seed...] [nostaff] [noweb] [nowork] [slow] [sandbox] [quiet] [gaps] ...
bool showcase = args.Length > 2 && args[0] == "showcase"; // showcase LAYOUT OUT
int days = args.Length > 0 && !showcase ? int.Parse(args[0]) : 10;
ulong[] seeds = args.Length > 1 && !showcase ? args[1].Split(',').Select(ulong.Parse).ToArray() : [1, 2, 3];
bool Has(string f) => args.Contains(f);
string root = AppContext.BaseDirectory;
while (!Directory.Exists(Path.Combine(root, "Game", "Data"))) root = Path.GetDirectoryName(root)!;
// DATA_DIR: other tables, to compare with.
string Read(string f) => File.ReadAllText(Environment.GetEnvironmentVariable("DATA_DIR") is { } other && File.Exists(Path.Combine(other, f)) ? Path.Combine(other, f) : Path.Combine(root, "Game", "Data", f));
var data = GameData.Load(name => Read(name + ".json"));
Lang.Current = Lang.Load("en", Read("text/en.json")); Lang.BengaliDigits = false;
data.AddTexts(Lang.Current);
if (showcase) return Showcase.Run(data, args[1], args[2]);
var texts = new string[seeds.Length];
Parallel.For(0, seeds.Length, i => texts[i] = Play(seeds[i]));
foreach (string t in texts) Console.WriteLine(t);
return 0;

// Everything the shop owns at what it cost, less its loans: how well it grows.
long Worth(World w) => (w.S.Cash + w.S.Units.Where(u => u.Supplier != "customer").Sum(u => u.Cost) + w.S.Furniture.Sum(f => w.Data.F(f.Def).Price) + w.S.Orders.Where(o => !o.Arrived).Sum(o => o.Total)
    + w.Economy.Expansions.Where(e => e.Stage <= w.S.Stage).Sum(e => e.Price) + w.Economy.Tools.Where(t => w.S.Tools.Contains(t.Id)).Sum(t => t.Price) - w.S.Loans.Sum(l => l.Left)).N;

string Play(ulong seed)
{
    var o = new System.Text.StringBuilder();
    var watch = Stopwatch.StartNew();
    var w = World.Create(data, new NewGame { Seed = seed, Mode = Has("sandbox") ? "sandbox" : "career" });
    var bot = new World.Bot(w) { Hires = !Has("nostaff"), Web = !Has("noweb"), Workshop = !Has("nowork"), Pace = Has("slow") ? 2.2 : 1, EagerToHire = Has("staffed"), HandsOff = Has("idle") };
    if (Has("staffed")) { w.S.Cash += new Taka(2_400_000); w.S.Level = 6; w.S.Xp = w.LevelXp[6]; }
    if (Has("rich")) { w.S.Cash = new(10_800_000); w.S.Level = 5; w.S.Xp = w.LevelXp[5]; bot.Web = bot.Hires = bot.Expands = false; }
    if (Has("idle")) foreach (string role in new[] { "cashier", "stocker", "stocker", "technician", "packer", "adviser" }) { w.S.Applicants.Add(new Staff { Id = ++w.S.NextId, Name = role, Role = role, Skill = 5, Wage = new(800), Speed = 1.5f }); w.Do(1, new Cmd(Op.Hire, w.S.Applicants[^1].Id)); }
    w.Do(1, new Cmd(Op.Join, S: "Bot"));
    o.AppendLine($"seed {seed}: start {w.S.Cash.N}, stock {w.S.Units.Count}, furniture {w.S.Furniture.Count}");
    var kinds = new SortedDictionary<string, int>();
    var audits = new SortedSet<string>();
    string broke = "", when = "";
    var heavy = new List<(double Ms, string When)>();
    var slow = new long[5]; double worst = 0, worstBot = 0;
    int looks = 0, lanes = 0, bare = 0, waiting = 0; // gaps: how many shelf places are empty, and how many of those although the goods are in the house
    try
    {
        while (w.S.Day <= days && w.S.Tick < days * 30000 && broke == "")
        {
            int day = w.S.Day;
            long began = Stopwatch.GetTimestamp();
            bot.Step();
            long mid = Stopwatch.GetTimestamp();
            var cleaned = GC.GetTotalPauseDuration();
            w.Step();
            double took = Stopwatch.GetElapsedTime(mid).TotalMilliseconds - (GC.GetTotalPauseDuration() - cleaned).TotalMilliseconds, thought = Stopwatch.GetElapsedTime(began, mid).TotalMilliseconds;
            slow[took < 0.1 ? 0 : took < 0.5 ? 1 : took < 2 ? 2 : took < 8 ? 3 : 4]++;
            if (took > 1.5) heavy.Add((took, $"day {w.S.Day} {w.ClockText} tick {w.S.Tick} people {w.S.Customers.Count}+{w.S.Staff.Count} {string.Join(",", w.Events.Select(e => e.Kind).Distinct().Take(6))}"));
            if (took > worst) { worst = took; when = $"day {w.S.Day} {w.ClockText} {string.Join(",", w.Events.Select(e => e.Kind).Distinct().Take(6))}"; }
            if (thought > worstBot) worstBot = thought;
            foreach (var e in w.Events)
            {
                kinds[e.Kind] = kinds.GetValueOrDefault(e.Kind) + 1;
                if (e.Kind == "bankrupt") broke = "BANKRUPT";
                if (Has("notes") && e.Kind.StartsWith("note")) o.AppendLine($"  {w.S.Day} {w.ClockText} {e.Text}");
            }
            w.Events.Clear();
            if (Has("gaps") && w.S.Phase == Phase.Open && w.S.Tick % 300 == 0)
            {
                looks++;
                var stored = w.S.Units.Where(u => u.At == Place.Carton && u.Reserved == 0).Select(u => u.Product).ToHashSet();
                foreach (var l in w.S.Furniture.SelectMany(f => f.Lanes).Where(l => l.Product != "")) { lanes++; if (l.Units.Count == 0) { bare++; if (stored.Contains(l.Product)) waiting++; } }
            }
            if (w.S.Tick % 200 == 0) foreach (string a in w.Audit()) audits.Add(a);
            if (w.S.Day == day) continue;
            var d = w.S.Days[^1];
            if (Has("gaps") && looks > 0) { o.AppendLine($"  gaps {d.Day,2}: {lanes / (double)looks:0} places, {100.0 * bare / Math.Max(1, lanes):0} % empty, {100.0 * waiting / Math.Max(1, lanes):0} % empty with goods in store; staff {string.Join(" ", w.S.Staff.GroupBy(x => x.Role).Select(g => g.Key + g.Count()))}"); looks = lanes = bare = waiting = 0; }
            if (Has("jobs")) foreach (var j in w.S.Jobs) if (j.Status is "open" or "done") o.AppendLine($"     {j.Status} {j.Kind} {j.Fault} need {j.NeedScore}/{j.NeedRam}/{j.NeedSsd}{j.NeedColor} due {j.DueDay} pc {(w.PcById(j.Pc) is { } q ? $"bench {q.Bench} shelf {q.Shelf} parts {string.Join(",", q.Parts.Select(x => x.Slot))} {q.Screen}" : "-")} hand {w.HandOf(1).Units.Count}/{w.HandOf(1).Carton}");
            if (Has("people")) o.AppendLine("     " + string.Join(" | ", w.S.Staff.Select(x => $"{x.Role} s{x.Skill} m{x.Morale:0} xp{x.Xp} {x.Status}")));
            long M(string k) => d.Money.GetValueOrDefault(k).N;
            string lost = string.Join(" ", d.Lost.GroupBy(x => x.Key.Split('|')[0]).Select(g => $"{g.Key}:{g.Sum(x => x.Value)}"));
            if (!Has("quiet")) o.AppendLine($"  day {d.Day,2} L{w.S.Level} cash {d.Cash.N,7} worth {Worth(w),7} | visit {d.Visitors,3} buy {d.Buyers,3} units {d.UnitsSold,3} web {d.WebOrders,2} jobs {d.Jobs,2} | sales {M("sales"),6} online {M("online"),6} service {M("services"),6} cogs {d.CostOfGoods.N,6} goods {M("stock"),7} wages {M("wages"),6} rent {M("rent"),5} tax {M("tax"),6} refunds {M("refunds"),6} | sat {(d.Rated == 0 ? 0 : d.Satisfaction / d.Rated),4:0} stars {w.S.Rating:0.0} staff {w.S.Staff.Count} st{w.S.Stage} shelf {w.S.Furniture.Sum(f => f.Lanes.Sum(l => l.Units.Count))}/{w.S.Units.Count} | {lost}");
        }
    }
    catch (Exception e) { o.AppendLine($"  CRASH at day {w.S.Day} {w.ClockText} tick {w.S.Tick}: {e.GetType().Name} {e.Message}\n" + string.Join("\n", (e.StackTrace ?? "").Split('\n').Take(8))); }
    if (broke != "") o.AppendLine("  " + broke);
    if (bot.Stuck != "") o.AppendLine("  STUCK " + bot.Stuck);
    foreach (var (k, n) in bot.Refused) o.AppendLine($"  refused {n}x {k}");
    foreach (string a in audits.Take(12)) o.AppendLine("  AUDIT " + a);
    if (Has("heavy")) foreach (var (ms, at) in heavy.OrderByDescending(h => h.Ms).Take(14)) o.AppendLine($"  heavy {ms:0.0} ms {at}");
    if (Has("counters")) o.AppendLine("  counters " + string.Join(" ", w.S.Counters.Select(k => k.Key + ":" + k.Value)) + $" regulars {w.S.Regulars.Count} stolen {w.S.Days.Sum(d => d.Stolen)} worth {w.S.Days.Sum(d => d.StolenValue).N} contracts {string.Join(",", w.S.Contracts.Select(q => q.Status + q.Price.N))} letters {string.Join(",", w.S.LetterLog)}\n  money " + string.Join(" ", w.S.Days.SelectMany(d => d.Money).GroupBy(m => m.Key).OrderBy(g => g.Key).Select(g => g.Key + ":" + g.Sum(m => m.Value).N)));
    if (Has("events")) o.AppendLine("  events " + string.Join(" ", kinds.Select(k => k.Key + ":" + k.Value)));
    o.AppendLine($"  {w.S.Tick} ticks in {watch.ElapsedMilliseconds} ms ({watch.Elapsed.TotalMilliseconds / Math.Max(1, w.S.Tick):0.000} ms each), save {w.Save().Length / 1024} KB, checksum {w.Checksum():x}\n  steps under 0.1 ms {slow[0]}, 0.5 {slow[1]}, 2 {slow[2]}, 8 {slow[3]}, longer {slow[4]}; slowest {worst:0.0} ms ({when}); slowest bot {worstBot:0.0} ms");
    return o.ToString();
}
