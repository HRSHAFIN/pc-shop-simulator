using System.Globalization;
using PCShop.Sim;

/// <summary>
/// Builds the shop behind the main menu from a list of lines and saves it. Every line that the rules refuse is reported.
/// Lines: seed N, name TEXT, stage N, cash N, buy DEF x z rot, move ID x z rot, finish kind:id, days N, hour H, minutes N, hands (empty the hands),
/// shelf x z LIST… (what goes on each level of the shelf there; a list is categories or products joined by commas), full (every label filled up).
/// </summary>
internal static class Showcase
{
    public static int Run(GameData data, string layout, string to)
    {
        World w = World.Create(data, new NewGame { Seed = 11 });
        var bot = new World.Bot(w) { EagerToHire = true, Furnishes = false };
        int bad = 0, made = 0;
        void Do(string line, Cmd c) { if (w.Do(1, c) is { } no) { bad++; Console.WriteLine($"{line} -> {no}"); } }
        bool Put(Furniture f, int level, float x, string product)
        {
            w.Conjure(product, 1);
            if (w.Do(1, new Cmd(Op.PutUnit, f.Id, level, X: x)) is not { } no) return true;
            Console.WriteLine($"{product} on {f.Def} {f.Id} level {level} -> {no}"); bad++;
            return false;
        }
        float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        foreach (string raw in File.ReadAllLines(layout))
        {
            string line = raw.Split('#')[0].Trim();
            if (line == "") continue;
            string[] a = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            switch (a[0])
            {
                case "seed":
                    w = World.Create(data, new NewGame { Seed = ulong.Parse(a[1]) });
                    bot = new World.Bot(w) { EagerToHire = true, Furnishes = false };
                    w.S.Level = World.MaxLevel; w.S.Xp = World.LevelXp[World.MaxLevel];
                    break;
                case "name": w.S.ShopName = line[5..]; break;
                case "cash": w.S.Cash = long.Parse(a[1]) * 100; break;
                case "stage": while (w.S.Stage < int.Parse(a[1])) { int s = w.S.Stage; Do(line, new Cmd(Op.Expand)); if (w.S.Stage == s) break; } break;
                case "buy": Do(line, new Cmd(Op.BuyFurniture, a.Length > 4 ? int.Parse(a[4]) : 0, X: F(a[2]), Z: F(a[3]), S: a[1])); break;
                case "move": Do(line, new Cmd(Op.MoveFurniture, int.Parse(a[1]), int.Parse(a[4]), X: F(a[2]), Z: F(a[3]))); break;
                case "finish": Do(line, new Cmd(Op.SetFinish, S: a[1])); break;
                case "shelf":
                {
                    var f = w.S.Furniture.Where(f => data.F(f.Def).HoldsStock).MinBy(f => MathF.Pow(f.X - F(a[1]), 2) + MathF.Pow(f.Z - F(a[2]), 2))!;
                    for (int level = 0; level < data.F(f.Def).Levels.Count; level++)
                    {
                        string[] want = a[3 + level % (a.Length - 3)].Split(',');
                        var list = data.Products.Where(p => want.Contains(p.Id) || want.Contains(p.Category)).ToList();
                        // From left to right until nothing fits any more; the next level goes on where this one stopped.
                        for (float x = 0; x < data.F(f.Def).UsableWidth; x += 0.01f)
                        {
                            if (f.Lanes.Exists(l => l.Level == level && x < l.X + World.LaneWidth(data.P(l.Product)) && x > l.X - 0.005f)) continue;
                            for (int tries = 0; tries < list.Count; tries++)
                            {
                                var p = list[made++ % list.Count];
                                var (lane, at, no) = w.FindSpot(f, level, x + World.LaneWidth(p) / 2, p);
                                if (no != null || lane != null || at < x - 0.012f || at > x + 0.012f) continue;
                                Put(f, level, at + World.LaneWidth(p) / 2, p.Id);
                                break;
                            }
                        }
                        made = 0;
                    }
                    break;
                }
                case "full":
                    foreach (var f in w.S.Furniture) foreach (var l in f.Lanes.ToList()) { int room = w.Capacity(f, l) - (f.Id * 5 + l.Id) % 3; while (l.Units.Count < room && Put(f, l.Level, l.X + World.LaneWidth(data.P(l.Product)) / 2, l.Product)) { } }
                    break;
                case "days": for (int to2 = w.S.Day + int.Parse(a[1]); w.S.Day < to2;) { bot.Step(); w.Step(); w.Events.Clear(); } break;
                case "hour": while (w.S.Clock < F(a[1]) * 600 || w.S.Phase != Phase.Open) { bot.Step(); w.Step(); w.Events.Clear(); } break;
                // The player puts down whatever they carry.
                case "hands": for (int i = 0; i < 20000 && (w.HandOf(1).Carton != 0 || w.HandOf(1).Units.Count > 0); i++) { bot.Step(); w.Step(); w.Events.Clear(); } break;
                // Without the bot, as in the menu: only the employees work.
                case "minutes": for (int i = 0; i < int.Parse(a[1]) * 10; i++) { w.Step(); w.Events.Clear(); } break;
                case "furniture": foreach (var f in w.S.Furniture) Console.WriteLine($"{f.Id} {f.Def} x {f.X:0.00} z {f.Z:0.00} rot {f.Rot} lanes {f.Lanes.Count} units {f.Lanes.Sum(l => l.Units.Count)}"); break;
                default: Console.WriteLine("Unknown line: " + line); bad++; break;
            }
        }
        foreach (string p in w.Audit()) { Console.WriteLine("AUDIT " + p); bad++; }
        string json = w.Save();
        File.WriteAllText(to, json);
        Console.WriteLine($"day {w.S.Day} {w.ClockText}, stage {w.S.Stage}, cash {w.S.Cash / 100}, stars {w.S.Rating:0.0}, appeal {w.Appeal():0.00}, {w.S.Customers.Count} customers, staff {string.Join(" ", w.S.Staff.Select(s => s.Role))}, on shelves {w.S.Furniture.Sum(f => f.Lanes.Sum(l => l.Units.Count))} of {w.S.Units.Count}, {json.Length / 1024} KB");
        foreach (var (k, n) in bot.Refused) Console.WriteLine($"bot refused {n}x {k}");
        // Does it keep going on its own?
        for (int i = 0; i < 3600 && w.S.Phase == Phase.Open; i++) { w.Step(); w.Events.Clear(); }
        Console.WriteLine($"an hour of six minutes later: {w.ClockText}, {w.S.Customers.Count} customers, waiting {w.S.Tills.Sum(t => t.Queue.Count)}, on shelves {w.S.Furniture.Sum(f => f.Lanes.Sum(l => l.Units.Count))}");
        return bad;
    }
}
