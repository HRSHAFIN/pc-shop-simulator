using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Godot;
using PCShop.Sim;

namespace PCShop;

/// <summary>Saved games: compressed files with a short description in front, so the list loads quickly.</summary>
public static class Saves
{
    public sealed class Info
    {
        public string Shop { get; set; } = "";
        public string Mode { get; set; } = "";
        public int Day { get; set; }
        public int Level { get; set; }
        public int Stage { get; set; }
        public long Cash { get; set; }
        public double Rating { get; set; }
        public double Played { get; set; }
        public DateTime When { get; set; }
        public bool Auto { get; set; }
        [System.Text.Json.Serialization.JsonIgnore] public string File = "";
    }

    private static string Folder { get { string d = ProjectSettings.GlobalizePath(App.Unattended ? "user://test/saves" : "user://saves"); Directory.CreateDirectory(d); return d; } }

    public static List<Info> List()
    {
        var list = new List<Info>();
        foreach (string f in Directory.GetFiles(Folder, "*.shop"))
            try { using var r = Open(f); var i = JsonSerializer.Deserialize<Info>(r.ReadLine() ?? "")!; i.File = f; list.Add(i); }
            catch (Exception e) when (e is IOException or InvalidDataException or JsonException) { GD.PushWarning($"Skipped a damaged save {Path.GetFileName(f)}: {e.Message}"); }
        return [.. list.OrderByDescending(i => i.When)];
    }

    private static StreamReader Open(string file) => new(new GZipStream(System.IO.File.OpenRead(file), CompressionMode.Decompress), Encoding.UTF8);

    /// <summary>Writes a save next to the old one first, so that a crash never destroys a game. Returns an error text or null.</summary>
    public static string? Write(Session s, bool auto)
    {
        var w = s.W.S;
        string file = auto ? Path.Combine(Folder, $"auto_{w.Seed:x}.shop") : s.File ?? Path.Combine(Folder, $"game_{DateTime.Now:yyyyMMdd_HHmmss}.shop");
        var info = new Info { Shop = w.ShopName, Mode = w.Mode, Day = w.Day, Level = w.Level, Stage = w.Stage, Cash = w.Cash, Rating = w.Rating, Played = s.Played, When = DateTime.Now, Auto = auto };
        try
        {
            string part = file + ".part";
            using (var o = new StreamWriter(new GZipStream(System.IO.File.Create(part), CompressionLevel.Fastest), new UTF8Encoding(false))) { o.WriteLine(JsonSerializer.Serialize(info)); o.Write(s.W.Save()); }
            System.IO.File.Move(part, file, true);
            if (!auto) s.File = file;
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return "The game could not be saved: " + e.Message; }
    }

    public static (World World, Info Info) Read(GameData data, string file)
    {
        using var r = Open(file);
        var i = JsonSerializer.Deserialize<Info>(r.ReadLine() ?? "")!;
        i.File = file;
        return (World.Load(data, r.ReadToEnd()), i);
    }

    public static void Delete(string file) { if (Path.GetDirectoryName(file) == Folder.Replace('/', Path.DirectorySeparatorChar) || file.StartsWith(Folder)) System.IO.File.Delete(file); }
}
