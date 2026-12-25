using Godot;
using PCShop.Play;

namespace PCShop.UI;

/// <summary>Escape: save, settings, invite friends, leave. The clock stands still while playing alone.</summary>
public partial class PauseMenu(Game g, string page = "") : Sheet(g)
{
    private string _page = page;
    public override bool Pauses => true;
    protected override float Wide => 430;
    protected override string Title => G.S.Net == null ? T("menu.pause") : T("menu.menu");
    protected override string Symbol => "pause";
    protected override float Shade => 0.5f;

    protected override void Fill()
    {
        Heading.Text = _page switch { "settings" => T("menu.settings"), "together" => T("menu.play-together"), _ => Title };
        Frame.CustomMinimumSize = new Vector2(_page == "" ? 430 : 760, _page == "settings" ? 680 : 0);
        if (_page == "settings") { Body.SizeFlagsVertical = SizeFlags.ExpandFill; Body.AddChild(new SettingsPage().Min(0, 540)); Body.AddChild(Ui.Row(Ui.Button(T("common.back"), () => Go("")), Ui.Spring())); return; }
        if (_page == "together") { Together(); return; }
        bool guest = G.S.Net is { IsHost: false };
        Button B(string text, string icon, Action act, string kind = "") { var b = Ui.Button(text, act, kind, icon).Min(0, 48); b.Alignment = HorizontalAlignment.Left; return b; }
        Body.AddChild(B(T("menu.continue"), "play", () => G.Close(this), "main"));
        if (!guest) Body.AddChild(B(T("menu.save-the-game"), "save", Save));
        if (!guest) Body.AddChild(B(G.S.Net == null ? T("menu.play-together") : T("menu.friends", G.S.Net.Guests), "users", () => Go("together")));
        Body.AddChild(B(T("menu.settings"), "gear", () => Go("settings")));
        Body.AddChild(new HSeparator());
        Body.AddChild(B(guest ? T("menu.leave-your-friends-shop") : T("menu.save-and-go-to-the"), "home", () => { if (!guest && Saves.Write(G.S, true) is { } bad) { G.Hud.Refused(bad); return; } App.I.ToMenu(); }));
        Body.AddChild(B(guest ? T("menu.quit-the-game") : T("menu.save-and-quit"), "exit", App.I.Quit));
    }

    private void Go(string page) { _page = page; Body.SizeFlagsVertical = SizeFlags.Fill; Refill(); }

    private void Save()
    {
        string? bad = Saves.Write(G.S, false);
        G.Hud.Toast(bad ?? T("menu.your-game-is-saved"), bad == null ? "good" : "bad", "save");
        if (bad == null) G.Close(this);
    }

    private void Together()
    {
        if (G.S.Net == null)
        {
            Body.AddChild(Ui.Label(T("menu.open-your-shop-and-up"), 17, Ui.Soft, false, true));
            Body.AddChild(Ui.Button(T("menu.open-the-shop-for-friends"), () => { if (!App.I.OpenForFriends(G.S, out string? error)) { G.Hud.Refused(error!); return; } G.Connect(); Refill(); }, "main", "users"));
        }
        else
        {
            var a = string.Join("   ", Net.MyAddresses().Take(4));
            Body.AddChild(Ui.Label(T("menu.your-shop-is-open-for"), 17, Ui.Soft, false, true));
            Body.AddChild(Ui.Card(Ui.Row(10, Ui.Label(a, 20, Ui.Teal, true, true).Wide(), Ui.Button(T("menu.copy"), () => DisplayServer.ClipboardSet(Net.MyAddresses().FirstOrDefault() ?? ""))), 14));
            Body.AddChild(Ui.Label(T("menu.over-the-internet-your-router"), 15, Ui.Faint, false, true));
            foreach (var f in G.S.Net.Friends.Values) Body.AddChild(Ui.Row(10, Ui.Icon("user", 20, Ui.Teal), Ui.Label(f.Name, 18)));
        }
        Body.AddChild(Ui.Row(Ui.Button(T("common.back"), () => Go("")), Ui.Spring()));
    }
}
