using Godot;
using PCShop.Sim;

namespace PCShop;

/// <summary>The saved games of this player. How they are kept safe is decided in <see cref="SaveFolder"/>.</summary>
public static class Saves
{
    private static SaveFolder Folder { get { string d = ProjectSettings.GlobalizePath(App.Unattended ? "user://test/saves" : "user://saves"); Directory.CreateDirectory(d); return new SaveFolder(d); } }

    public static List<SaveInfo> List() => Folder.List();
    public static List<SaveInfo> CopiesOf(SaveInfo i) => Folder.CopiesOf(i.Slot);
    public static void Delete(SaveInfo i) => Folder.Delete(i.Slot);

    /// <summary>Saves a game. By hand every game has a place of its own, the automatic save has another one. Returns an error text or null.</summary>
    public static string? Write(Session s, bool auto)
    {
        var w = s.W.S;
        string slot = auto ? $"auto_{w.Seed:x}" : s.Slot ?? $"game_{DateTime.Now:yyyyMMdd_HHmmss}";
        var info = new SaveInfo { Shop = w.ShopName, Mode = w.Mode, Day = w.Day, Minute = s.W.Minute, Level = w.Level, Stage = w.Stage, Cash = w.Cash, Rating = w.Rating, Played = s.Played, When = DateTime.Now, Auto = auto };
        try
        {
            Folder.Write(slot, info, s.W.Save());
            if (!auto) s.Slot = slot;
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return T("game.could-not-save", e.Message); }
    }

    /// <summary>Opens a save, or the copy of one. Playing goes on in the same place either way.</summary>
    public static Session Open(GameData data, SaveInfo i)
    {
        var (info, state) = SaveFolder.Read(i.File);
        var w = World.Load(data, state);
        foreach (string odd in w.Audit()) GD.PushWarning($"Odd in the save {i.Slot}: {odd}");
        return new Session(w) { Played = info.Played, Slot = info.Auto ? null : i.Slot };
    }
}
