using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PCShop.Sim;

/// <summary>Good: exactly what was written. Damaged: cut off or changed. Missing: only copies are left. Newer: from a later version of the game. Locked: another program holds it.</summary>
public enum SaveState { Good, Damaged, Missing, Newer, Locked }

/// <summary>What a list of saves shows about one of them.</summary>
public sealed class SaveInfo
{
    public string Shop { get; set; } = "";
    public string Mode { get; set; } = "";
    public int Day { get; set; }
    /// <summary>The time in the shop, in minutes after midnight.</summary>
    public int Minute { get; set; }
    public int Level { get; set; }
    public int Stage { get; set; }
    public Taka Cash { get; set; }
    public double Rating { get; set; }
    /// <summary>Seconds.</summary>
    public double Played { get; set; }
    public DateTime When { get; set; }
    public bool Auto { get; set; }
    /// <summary>The kind of state inside, see <see cref="Upgrade.Now"/>.</summary>
    public int State { get; set; } = 1;

    /// <summary>The slot: the file name without its ending. A copy has the slot it belongs to.</summary>
    [JsonIgnore] public string Slot = "";
    [JsonIgnore] public string File = "";
    [JsonIgnore] public SaveState Is;
    /// <summary>What is wrong with a damaged save: empty, cut, changed or strange.</summary>
    [JsonIgnore] public string Why = "";
    /// <summary>The newest copy that can be opened, when the save itself cannot.</summary>
    [JsonIgnore] public SaveInfo? Copy;
}

/// <summary>
/// The saved games of a player. A save is one file: a line with a checksum, a line that describes it, and the compressed state.
/// Nothing is ever changed in place. A new save is written beside the old one, read back and compared, and only then takes its place; the old one becomes a copy.
/// Kept are the last three copies, the first one of each of the last three days in the shop, and the last one that an older version of the game has written.
/// The checksum shows whether a file is still what was written. If it is not, the newest copy that is fine can be opened in its place.
/// </summary>
public sealed class SaveFolder(string folder)
{
    public const int Format = 2, Recent = 3, Days = 3;
    private const string Mark = "PCSHOP", End = ".shop";
    private string Copies => Path.Combine(folder, "copies");
    private string PathOf(string slot) => Path.GetFileName(slot) == slot && slot != "" && !slot.Contains('~') ? Path.Combine(folder, slot + End) : throw new ArgumentException("Not a name for a save: " + slot);

    // ---- writing

    public void Write(string slot, SaveInfo info, string state)
    {
        string file = PathOf(slot), part = file + ".part";
        Directory.CreateDirectory(Copies);
        info.State = Upgrade.Now;
        byte[] data = Pack(info, state);
        using (var o = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None)) { o.Write(data); o.Flush(true); }
        if (!System.IO.File.ReadAllBytes(part).AsSpan().SequenceEqual(data)) throw new IOException("The disk did not keep what was written.");
        // The copy is worth a lot, but less than the new save: when there is no room for it, the game is saved all the same.
        try { Keep(slot, file); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        System.IO.File.Move(part, file, true);
        try { Tidy(slot); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    public static byte[] Pack(SaveInfo info, string state)
    {
        using var rest = new MemoryStream();
        rest.Write(JsonSerializer.SerializeToUtf8Bytes(info)); rest.WriteByte((byte)'\n');
        using (var g = new GZipStream(rest, CompressionLevel.Fastest, true)) g.Write(Encoding.UTF8.GetBytes(state));
        byte[] body = rest.ToArray();
        return [.. Encoding.ASCII.GetBytes($"{Mark} {Format} {Convert.ToHexString(SHA256.HashData(body))} {body.Length}\n"), .. body];
    }

    private void Keep(string slot, string file)
    {
        if (!System.IO.File.Exists(file)) return;
        var old = Look(file);
        string name = old.Is != SaveState.Good ? "damaged.bak" : old.State < Upgrade.Now ? $"v{old.State}{End}" : old.When.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture) + End;
        System.IO.File.Copy(file, Path.Combine(Copies, $"{slot}~{name}"), true);
    }

    private void Tidy(string slot)
    {
        var all = CopiesOf(slot).Where(c => c.State == Upgrade.Now).ToList();
        var stay = all.Take(Recent).Concat(all.GroupBy(c => c.Day).OrderByDescending(d => d.Key).Take(Days).Select(d => d.MinBy(c => c.When)!)).Select(c => c.File).ToHashSet();
        foreach (var c in all) if (!stay.Contains(c.File)) System.IO.File.Delete(c.File);
    }

    // ---- reading

    /// <summary>Opens a save or a copy. Throws when it is not exactly what was written.</summary>
    public static (SaveInfo Info, string State) Read(string file)
    {
        byte[] b = System.IO.File.ReadAllBytes(file);
        if (b.Length == 0) throw new InvalidDataException("empty");
        if (b.Length > 2 && b[0] == 0x1f && b[1] == 0x8b) return ReadFirst(b);
        int line = Array.IndexOf(b, (byte)'\n');
        string[] head = line is > 0 and < 200 ? Encoding.ASCII.GetString(b, 0, line).Split(' ') : [];
        if (head.Length < 2 || head[0] != Mark || !int.TryParse(head[1], out int format)) throw new InvalidDataException("strange");
        if (format > Format) throw new NotSupportedException("The save comes from a newer version of the game.");
        if (head.Length != 4 || !int.TryParse(head[3], out int length)) throw new InvalidDataException("strange");
        var body = b.AsSpan(line + 1);
        if (body.Length < length) throw new InvalidDataException("cut");
        if (body.Length != length || Convert.ToHexString(SHA256.HashData(body)) != head[2]) throw new InvalidDataException("changed");
        int second = body.IndexOf((byte)'\n');
        var info = JsonSerializer.Deserialize<SaveInfo>(body[..second]) ?? throw new InvalidDataException("strange");
        using var r = new StreamReader(new GZipStream(new MemoryStream(body[(second + 1)..].ToArray()), CompressionMode.Decompress), Encoding.UTF8);
        return (info, r.ReadToEnd());
    }

    /// <summary>Version 1.0 compressed the whole file and had no checksum. Amounts were cents.</summary>
    private static (SaveInfo Info, string State) ReadFirst(byte[] b)
    {
        try
        {
            using var r = new StreamReader(new GZipStream(new MemoryStream(b), CompressionMode.Decompress), Encoding.UTF8);
            var info = JsonSerializer.Deserialize<SaveInfo>(r.ReadLine() ?? "") ?? throw new InvalidDataException("strange");
            string state = r.ReadToEnd();
            using (JsonDocument.Parse(state)) { } // half a file is not noticed before this
            info.State = 1; info.Cash = Upgrade.FromCents(info.Cash.N);
            return (info, state);
        }
        catch (Exception e) when (e is JsonException or InvalidDataException) { throw new InvalidDataException("changed", e); }
    }

    /// <summary>Describes a file and says whether it can be opened.</summary>
    private SaveInfo Look(string file)
    {
        string slot = Path.GetFileNameWithoutExtension(file); int copy = slot.IndexOf('~');
        if (copy >= 0) slot = slot[..copy];
        try
        {
            var (i, _) = Read(file);
            i.Slot = slot; i.File = file; i.Is = i.State > Upgrade.Now ? SaveState.Newer : SaveState.Good;
            return i;
        }
        catch (Exception e) when (e is InvalidDataException or JsonException or NotSupportedException or IOException or UnauthorizedAccessException)
        {
            DateTime when; try { when = System.IO.File.GetLastWriteTime(file); } catch (IOException) { when = default; }
            return new SaveInfo { Slot = slot, File = file, When = when, Auto = slot.StartsWith("auto_"), Is = e switch { NotSupportedException => SaveState.Newer, IOException or UnauthorizedAccessException => SaveState.Locked, _ => SaveState.Damaged }, Why = e is InvalidDataException ? e.Message : "changed" };
        }
    }

    /// <summary>The copies of a save that can be opened, the newest first.</summary>
    public List<SaveInfo> CopiesOf(string slot) => !Directory.Exists(Copies) ? [] : [.. Directory.GetFiles(Copies, slot + "~*" + End).Select(Look).Where(c => c.Slot == slot && c.Is == SaveState.Good).OrderByDescending(c => c.When)];

    /// <summary>All saves, the newest first. What cannot be opened is listed, too, with the copy that can.</summary>
    public List<SaveInfo> List()
    {
        if (!Directory.Exists(folder)) return [];
        var list = Directory.GetFiles(folder, "*" + End).Select(Look).ToList();
        if (Directory.Exists(Copies))
            foreach (string slot in Directory.GetFiles(Copies, "*~*" + End).Select(f => Path.GetFileName(f).Split('~')[0]).Distinct().Where(s => !list.Exists(i => i.Slot == s)).ToList())
                if (CopiesOf(slot) is [var newest, ..]) list.Add(new SaveInfo { Slot = slot, File = Path.Combine(folder, slot + End), When = newest.When, Auto = newest.Auto, Is = SaveState.Missing });
        foreach (var i in list)
        {
            if (i.Is is not (SaveState.Damaged or SaveState.Missing) || CopiesOf(i.Slot).FirstOrDefault() is not { } c) continue;
            i.Copy = c;
            (i.Shop, i.Mode, i.Day, i.Minute, i.Level, i.Stage, i.Cash, i.Rating, i.Played, i.Auto) = (c.Shop, c.Mode, c.Day, c.Minute, c.Level, c.Stage, c.Cash, c.Rating, c.Played, c.Auto);
        }
        return [.. list.OrderByDescending(i => i.When)];
    }

    /// <summary>Deletes a save together with its copies.</summary>
    public void Delete(string slot)
    {
        string file = PathOf(slot);
        System.IO.File.Delete(file); System.IO.File.Delete(file + ".part");
        if (Directory.Exists(Copies)) foreach (string f in Directory.GetFiles(Copies, slot + "~*")) System.IO.File.Delete(f);
    }
}
