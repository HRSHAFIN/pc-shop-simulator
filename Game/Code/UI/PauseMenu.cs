using Godot;
using PCShop.Play;

namespace PCShop.UI;

/// <summary>Escape: save, settings, invite friends, leave. The clock stands still while playing alone.</summary>
public partial class PauseMenu(Game g) : Sheet(g)
{
    private string _page = "";
    public override bool Pauses => true;
    protected override float Wide => 430;
    protected override string Title => G.S.Net == null ? "Pause" : "Menu";
    protected override string Symbol => "pause";
    protected override float Shade => 0.5f;

    protected override void Fill()
    {
        Heading.Text = _page == "" ? Title : _page;
        Frame.CustomMinimumSize = new Vector2(_page == "" ? 430 : 760, _page == "Settings" ? 680 : 0);
        if (_page == "Settings") { Body.SizeFlagsVertical = SizeFlags.ExpandFill; Body.AddChild(new SettingsPage().Min(0, 540)); Body.AddChild(Ui.Row(Ui.Button("Back", () => Go("")), Ui.Spring())); return; }
        if (_page == "Play together") { Together(); return; }
        bool guest = G.S.Net is { IsHost: false };
        Button B(string text, string icon, Action act, string kind = "") { var b = Ui.Button(text, act, kind, icon).Min(0, 48); b.Alignment = HorizontalAlignment.Left; return b; }
        Body.AddChild(B("Continue", "play", () => G.Close(this), "main"));
        if (!guest) Body.AddChild(B("Save the game", "save", Save));
        if (!guest) Body.AddChild(B(G.S.Net == null ? "Play together" : $"Friends ({G.S.Net.Guests})", "users", () => Go("Play together")));
        Body.AddChild(B("Settings", "gear", () => Go("Settings")));
        Body.AddChild(new HSeparator());
        Body.AddChild(B(guest ? "Leave your friend's shop" : "Save and go to the main menu", "home", () => { if (!guest && Saves.Write(G.S, true) is { } bad) { G.Hud.Refused(bad); return; } App.I.ToMenu(); }));
        Body.AddChild(B(guest ? "Quit the game" : "Save and quit", "exit", App.I.Quit));
    }

    private void Go(string page) { _page = page; Body.SizeFlagsVertical = SizeFlags.Fill; Refill(); }

    private void Save()
    {
        string? bad = Saves.Write(G.S, false);
        G.Hud.Toast(bad ?? "Your game is saved.", bad == null ? "good" : "bad", "save");
        if (bad == null) G.Close(this);
    }

    private void Together()
    {
        if (G.S.Net == null)
        {
            Body.AddChild(Ui.Label("Open your shop, and up to three friends can walk in and help. Everything is shared: money, stock and customers.", 17, Ui.Soft, false, true));
            Body.AddChild(Ui.Button("Open the shop for friends", () => { if (!App.I.OpenForFriends(G.S, out string? error)) { G.Hud.Refused(error!); return; } G.Connect(); Refill(); }, "main", "users"));
        }
        else
        {
            var a = string.Join("   ", Net.MyAddresses().Take(4));
            Body.AddChild(Ui.Label("Your shop is open for friends. In the same network they find it under “Play together”. Otherwise tell them this address:", 17, Ui.Soft, false, true));
            Body.AddChild(Ui.Card(Ui.Row(10, Ui.Label(a, 20, Ui.Teal, true, true).Wide(), Ui.Button("Copy", () => DisplayServer.ClipboardSet(Net.MyAddresses().FirstOrDefault() ?? ""))), 14));
            Body.AddChild(Ui.Label("Over the internet your router has to let UDP port 27350 through to this computer.", 15, Ui.Faint, false, true));
            foreach (var f in G.S.Net.Friends.Values) Body.AddChild(Ui.Row(10, Ui.Icon("user", 20, Ui.Teal), Ui.Label(f.Name, 18)));
        }
        Body.AddChild(Ui.Row(Ui.Button("Back", () => Go("")), Ui.Spring()));
    }
}
