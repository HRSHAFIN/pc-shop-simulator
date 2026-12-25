using Godot;
using PCShop.Sim;

namespace PCShop.View;

/// <summary>Shows shoppers and staff as animated people. The simulation says where they are and what they do; this decides how it looks.</summary>
public partial class Crowd : Node3D
{
    /// <summary>One person on screen with everything they carry.</summary>
    public sealed class Body
    {
        public int Id;
        public Person P = null!;
        public Vector3 From, To;
        public float YawFrom, YawTo;
        public bool Moving;
        public float Speed;
        public string Act = "";
        public double NextIdle;
        public string Walk = "walk_neutral_01";
        public Node3D? Basket, Bag, Phone, Stack, Means;
        /// <summary>What someone pays with right now: Note, BankCard, Phone or nothing; and whether they wait for the receipt.</summary>
        public (string With, bool Slip) Pays = ("", false);
        public BoxCloud? Items;
        public OpenCarton? Carton;
        public BoxCloud? Closed;
        public int Load = -1;
        public float Lift;
        public bool Gone;
        /// <summary>How far someone steps aside for the player, only on this screen.</summary>
        public Vector3 Aside;
        /// <summary>Sitting down: 0 stands, 1 sits; at a desk 1 is turned round to it.</summary>
        public float Sit;
        public bool Sitting, Desk, PutDown;
        public Vector3 Seat;
        public float SeatYaw;
        public Node3D? Chair;
        /// <summary>The sound of the keyboard somebody uses.</summary>
        public Typist? Types;
        /// <summary>Seconds since something began to disappear in a pocket, or -1.</summary>
        public float Grab = -1;
        public BoxCloud? Loot;
        /// <summary>From here on the body sits.</summary>
        public float Down => Desk ? 0.30f : 0.42f;
    }

    public readonly Dictionary<int, Body> Bodies = [];
    /// <summary>The swivel chair that belongs to a piece of furniture.</summary>
    public Func<int, Node3D?>? ChairOf;
    /// <summary>Time stands still: nobody types.</summary>
    public bool Silent;
    /// <summary>How an empty swivel chair stands, compared with facing the room.</summary>
    public const float ChairRest = 2.55f, TryRest = -0.45f;
    private Sim.World _w = null!;
    private readonly RandomNumberGenerator _rng = new();
    /// <summary>Where the local player looks from; people nearby look back.</summary>
    public Vector3 Eye = new(0, 1.65f, 0);
    /// <summary>Is there a player on foot whom people have to walk around?</summary>
    public bool Player;
    private double _time;

    public void Setup(Sim.World w) => _w = w;

    private Body Make(int id, bool female, int look, float x, float z, float dx, float dz)
    {
        var b = new Body { Id = id, P = Person.Create(female, look, (ulong)id * 7919 + 3).OnStreet() };
        b.P.Scale = Vector3.One * (0.965f + (id * 37 % 17) * 0.004f);
        b.Walk = (id * 13 % 5) switch { 0 => "walk_neutral_01", 1 => "walk_neutral_02", 2 => "walk_neutral_03", 3 => "walk_neutral_02", _ => "walk_neutral_01" };
        b.From = b.To = new Vector3(x, 0, z);
        b.YawFrom = b.YawTo = MathF.Atan2(dx, dz);
        AddChild(b.P);
        b.P.Position = b.To;
        b.P.Rotation = new Vector3(0, b.YawTo, 0);
        return b;
    }

    /// <summary>Reads the new positions after a step of the simulation.</summary>
    public void Tick()
    {
        foreach (var b in Bodies.Values) b.Gone = true;
        foreach (var c in _w.S.Customers) if (c.Doing != Doing.Gone) Update(c, c.Female, true);
        foreach (var s in _w.S.Staff) if (s.Working && s.Task != "out") Update(s, s.Female, false); // whoever delivers in town is not to be seen
        List<int>? left = null;
        foreach (var (id, b) in Bodies) if (b.Gone) (left ??= []).Add(id);
        if (left != null) foreach (int id in left) { var b = Bodies[id]; if (b.PutDown) Drop(b); foreach (var n in new[] { b.Basket, b.Bag }) if (n != null && n.GetParent() == this) n.QueueFree(); b.P.QueueFree(); Bodies.Remove(id); }
    }

    private void Update(Mover m, bool female, bool customer)
    {
        if (!Bodies.TryGetValue(m.Id, out var b)) Bodies[m.Id] = b = Make(m.Id, female, m.Look, m.X, m.Z, m.DirX, m.DirZ);
        b.Gone = false;
        var to = new Vector3(m.X, 0, m.Z);
        float yaw = MathF.Atan2(m.DirX, m.DirZ);
        b.Sitting = m is Customer { Doing: Doing.Sit or Doing.Demo } && !m.Moving;
        if (b.Sitting && b.Sit <= 0)
        {
            // The seat is behind the standing place; a swivel chair stands in front of its desk.
            if (_w.FurnitureById(((Customer)m).Target) is { } seat)
            {
                var d = _w.Data.F(seat.Def);
                var (fx, fz) = Nav.Facing(seat);
                float back = d.D / 2 + 0.40f;
                b.SeatYaw = MathF.Atan2(fx, fz);
                b.Desk = d.Kind == "demo";
                b.Chair = d.Kind is "demo" or "try" ? ChairOf?.Invoke(seat.Id) : null;
                b.Seat = b.Chair != null ? b.Chair.GlobalPosition + new Vector3(fx, 0, fz) * (b.Desk ? 0.02f : -0.045f) + Vector3.Up * 0.012f : new Vector3(m.X - fx * back, d.Id == "Sofa" ? -0.045f : -0.05f, m.Z - fz * back);
            }
            else b.Sitting = false;
        }
        b.From = b.To; b.YawFrom = b.YawTo;
        if (b.From.DistanceSquaredTo(to) > 9) b.From = to;
        b.To = to; b.YawTo = yaw;
        b.Moving = m.Moving;
        b.Speed = new Vector2(b.To.X - b.From.X, b.To.Z - b.From.Z).Length() * Sim.World.TicksPerSecond;
        if (customer) Dress(b, (Customer)m); else Dress(b, (Staff)m);
    }

    // ---- what they do

    private void Dress(Body b, Customer c)
    {
        var p = b.P;
        p.Talking = c.SayTimer > 0;
        bool near = Eye.DistanceSquaredTo(b.To + Vector3.Up * 1.6f) < 7;
        if (b.Sit > b.Down)
        {
            if (b.Desk) Act(b, "game", "sit_chair_idle_neutral_01"); else Act(b, "sit", "sit_chair_idle_neutral_01", "sit_chair_idle_neutral_02", "sit_chair_idle_waiting_01");
            if (!b.PutDown) { b.PutDown = true; SetDown(b); }
            bool plays = b.Desk && b.Sit > 0.93f;
            p.LookAtPoint = b.Desk ? plays ? b.Seat + new Basis(Vector3.Up, b.SeatYaw) * new Vector3(0.04f + 0.10f * MathF.Sin((float)_time * 0.9f + b.Id), 1.10f + 0.05f * MathF.Sin((float)_time * 1.3f), -0.88f) : null : near ? Eye : null;
            // Left hand on the keys, right hand on the mouse, which never lies still for long.
            // Whoever tries a chair leans back and puts both arms on the rests.
            bool tries = b.Chair != null && !b.Desk && b.Sit > 0.8f;
            p.Lean = tries ? 0.36f : 0;
            if (tries) p.Hold = (new Vector3(0.315f, 0.725f, 0.17f), new Vector3(-0.315f, 0.725f, 0.17f));
            if (b.Desk) p.Hold = plays ? (new Vector3(0.125f, 0.79f, 0.45f), new Vector3(-0.30f + 0.020f * MathF.Sin((float)_time * 2.1f + b.Id), 0.79f, 0.45f + 0.015f * MathF.Sin((float)_time * 1.7f))) : null;
            return;
        }
        if (b.PutDown) { b.PutDown = false; Drop(b); b.Load = -1; p.Lean = 0; if (b.Chair != null) p.Hold = null; }
        switch (c.Doing)
        {
            case Doing.Sit or Doing.Demo when !b.Moving: Act(b, "turn", "idle_neutral_01"); break;
            case Doing.WantHelp when !b.Moving: Act(b, "help", "idle_waiting_01", "idle_look_around_01", "gestic_thoughtful_01"); break;
            case Doing.Haggle when !b.Moving: Act(b, "haggle", "gestic_talk_neutral_01", "gestic_talk_neutral_02"); break;
            case Doing.Queue when !b.Moving: Act(b, "queue", c.Id % 3 == 0 && c.Basket.Count == 0 ? "cell_phone_textmessage" : "idle_waiting_01", "idle_neutral_02", "idle_neutral_04"); break;
            case Doing.AtTill or Doing.AtService when !b.Moving: Act(b, c.SayTimer > 0 ? "talk" : "till", c.SayTimer > 0 ? "gestic_talk_neutral_02" : "idle_neutral_03", c.SayTimer > 0 ? "gestic_talk_relaxed_01" : "gestic_listen_neutral_01"); break;
            // Somebody who means to steal looks around too much.
            case Doing.Browse when c.Sly && !b.Moving: Act(b, "sly", "idle_nervous_01", "idle_look_around_01", "idle_look_around_02"); break;
            default: if (b.Moving) b.Act = "walk"; else Act(b, "browse", "idle_neutral_01", "gestic_thoughtful_01", "idle_neutral_03", "idle_touch_face_01", "idle_look_around_02", "idle_neutral_05"); break;
        }
        // Annoyed after a long wait, glad with something good in the bag, friendly to whoever talks to them.
        p.Mood = c.Patience < 30 ? -1 : c.Patience < 55 ? -0.45f : c.Bought ? 0.9f : c.Reason != "" ? -0.5f : near && c.Doing is Doing.WantHelp or Doing.Haggle or Doing.AtTill or Doing.AtService ? 0.55f : 0.08f;
        // Look at the goods, the cashier, or the player who is close.
        p.LookAtPoint = b.Moving ? null
            : near && c.Doing is Doing.WantHelp or Doing.Haggle or Doing.AtTill or Doing.AtService ? Eye
            : c.Doing is Doing.Browse or Doing.WantHelp && _w.FurnitureById(c.Target) is { } f ? new Vector3(f.X, 0.7f + (int)(_time / 2.5 + c.Id) * 7 % 5 * 0.22f, f.Z)
            : c.Doing is Doing.AtTill && _w.TillById(c.Till) is { Staff: > 0 } t && Bodies.TryGetValue(t.Staff, out var staff) ? staff.To + Vector3.Up * 1.6f : null;
        Paying(b, c);
        Carry(b, c);
    }

    private static readonly Color[] CardColors = [new("12474f"), new("7a1f2b"), new("1d2b57"), new("20242a"), new("8a6a2c"), new("2f5d3a")];

    /// <summary>At the till the right hand holds out card, phone or banknotes, and the left one takes the receipt.</summary>
    private void Paying(Body b, Customer c)
    {
        var t = c.Doing == Doing.AtTill && !b.Moving ? _w.TillById(c.Till) : null;
        if (t?.Customer != c.Id) t = null;
        bool slip = t?.Step == TillStep.Done;
        string with = t == null || t.Step != TillStep.Pay && !(slip && t.Card) ? "" : !t.Card ? "Note" : Sim.World.ByPhone(c) ? "Phone" : "BankCard";
        if (b.Pays == (with, slip)) return;
        if (b.Pays.With != with)
        {
            b.Means?.GetParent()?.QueueFree(); b.Means = null;
            if (with != "")
            {
                if (b.Phone != null) b.Phone.Visible = false;
                var n = new MeshInstance3D { Mesh = Models.Get("Props/" + with) };
                if (with == "BankCard")
                    for (int i = 0; i < n.Mesh.GetSurfaceCount(); i++)
                        if (n.Mesh.SurfaceGetMaterial(i) is BaseMaterial3D { ResourceName: "CardFace" } face) { var own = (BaseMaterial3D)face.Duplicate(); own.AlbedoColor = CardColors[c.Id % CardColors.Length]; n.SetSurfaceOverrideMaterial(i, own); }
                b.P.InHand(false, b.Means = n);
                (n.Position, n.RotationDegrees) = with switch
                {
                    "Phone" => (new Vector3(0.10f, 0.03f, 0.015f), new Vector3(0, 90, 60)),
                    "BankCard" => (new Vector3(0.125f, 0.03f, 0.010f), new Vector3(0, 0, 0)),
                    _ => (new Vector3(0.14f, 0.03f, 0.010f), new Vector3(0, 0, 0)),
                };
            }
        }
        b.Pays = (with, slip);
        Vector3 left = slip ? new(0.16f, 1.13f, 0.38f) : new(0.21f, 0.93f, 0.13f), right = with switch { "" => new(-0.21f, 0.93f, 0.13f), "Note" => new(-0.16f, 1.15f, 0.40f), _ => new(-0.31f, 1.15f, 0.44f) };
        b.P.Hold = with != "" || slip ? (left, right) : null;
    }

    private void Dress(Body b, Staff s)
    {
        var p = b.P;
        p.LookAtPoint = null;
        p.Talking = false;
        p.Mood = 0.2f;
        var h = _w.HandOf(s.Id);
        bool busy = s.Timer > 0 || !s.Moving && s.Target != 0;
        if (b.Moving) b.Act = "walk";
        else if (s.Role == "cashier" && s.Task == "till" && s.Post >= 0 && _w.S.Tills.Find(t => t.Staff == s.Id) is { Customer: > 0 } till) { Act(b, "scan", "work_table"); if (Bodies.TryGetValue(till.Customer, out var buyer)) p.LookAtPoint = buyer.To + Vector3.Up * 1.5f; }
        else if (s.Role is "technician" or "packer" && s.Status.StartsWith("Working") || s.Status.StartsWith("Packing")) Act(b, "bench", "work_table");
        else if (s.Role == "stocker" && h.Carton != 0) Act(b, "shelf", "idle_neutral_01");
        else if (s.Role == "adviser" && s.Status.StartsWith("Helping")) { Act(b, "advise", "gestic_talk_neutral_01", "gestic_presentation_left_01"); p.Talking = true; if (Bodies.TryGetValue(s.Target, out var c)) p.LookAtPoint = c.To + Vector3.Up * 1.55f; }
        else if (s.Role == "manager" && s.Status.StartsWith("Planning")) Act(b, "office", "documents_check", "work_table", "documents_idle");
        else Act(b, busy ? "busy" : "idle", "idle_neutral_01", "idle_neutral_02", "idle_breathe_02", "idle_look_around_01");
        if (s.Role == "driver" && _w.S.WebOrders.Where(o => o.Status == "out" && o.Driver == s.Id).ToList() is { Count: > 0 } parcels) CarryParcels(b, parcels); else CarryCarton(b, h);
    }

    /// <summary>Parcels on the way to customers in town: a stack in both arms, the biggest at the bottom.</summary>
    private static void CarryParcels(Body b, List<WebOrder> list)
    {
        int load = HashCode.Combine(list.Count, list[0].Id, 77);
        if (load == b.Load) return;
        b.Load = load;
        Drop(b);
        b.P.AddChild(b.Stack = new Node3D());
        float y = 0.90f, wide = 0, deep = 0, first = 0;
        foreach (var o in list.OrderByDescending(o => PackView.Size(o).X * PackView.Size(o).Z))
        {
            var size = PackView.Size(o);
            if (first > 0 && y + size.Y > 1.40f) break;
            var n = PackView.Parcel(o);
            n.Position = new Vector3(0, y, 0.17f + size.Z / 2);
            n.Rotation = new Vector3(0, (o.Id * 37 % 9 - 4) * 0.012f, 0);
            b.Stack.AddChild(n);
            wide = Math.Max(wide, size.X); deep = Math.Max(deep, size.Z); if (first == 0) first = size.Y;
            y += size.Y;
        }
        float reach = Math.Min(wide / 2 + 0.01f, 0.36f), z = 0.16f + Math.Min(deep * 0.55f, 0.24f), at = 0.90f + Math.Min(first * 0.35f, 0.12f);
        b.P.Hold = (new Vector3(reach, at, z), new Vector3(-reach, at, z));
    }

    /// <summary>Plays one of a few fitting movements and changes between them now and then.</summary>
    private void Act(Body b, string act, params string[] clips)
    {
        if (b.Act == act && _time < b.NextIdle) return;
        string clip = b.Act == act ? clips[_rng.RandiRange(0, clips.Length - 1)] : clips[0];
        b.Act = act;
        b.NextIdle = _time + 5 + _rng.Randf() * 8;
        b.P.Play(clip, 1, 0.35f);
        bool phone = clip == "cell_phone_textmessage";
        if (phone && b.Phone == null) { b.Phone = Models.Spawn(this, "Props/Phone", Vector3.Zero); b.P.InHand(false, Reparented(b.Phone)); b.Phone.Position = new Vector3(0.09f, 0.03f, 0.015f); b.Phone.RotationDegrees = new Vector3(0, 90, 60); }
        if (b.Phone != null) b.Phone.Visible = phone;
    }

    private static Node3D Reparented(Node3D n) { n.GetParent()?.RemoveChild(n); return n; }

    /// <summary>A quick hand: something from the shelf goes into the jacket.</summary>
    public void Pocket(int id, string product)
    {
        if (!Bodies.TryGetValue(id, out var b)) return;
        var p = _w.Data.P(product);
        b.Loot?.QueueFree();
        b.P.AddChild(b.Loot = new BoxCloud());
        b.Loot.Set([new BoxItem(Transform3D.Identity, new Vector3(p.W, p.H, p.D), Goods.Layer(p.Id))]);
        b.Grab = 0;
    }

    private static readonly (float At, Vector3 Left, Vector3 Right)[] Pocketing =
    [
        (0f, new(0.20f, 0.98f, 0.20f), new(-0.20f, 1.10f, 0.34f)), (0.40f, new(0.18f, 1.05f, 0.17f), new(-0.13f, 1.16f, 0.50f)), (0.85f, new(0.13f, 1.17f, 0.17f), new(-0.10f, 1.13f, 0.27f)),
        (1.25f, new(0.12f, 1.18f, 0.18f), new(0.01f, 1.10f, 0.13f)), (1.75f, new(0.13f, 1.14f, 0.18f), new(-0.02f, 1.08f, 0.14f)),
    ];

    private static void Pocketed(Body b, float dt)
    {
        b.Grab += dt;
        int i = 0;
        while (i < Pocketing.Length - 2 && Pocketing[i + 1].At <= b.Grab) i++;
        var (from, to) = (Pocketing[i], Pocketing[i + 1]);
        float t = Math.Clamp((b.Grab - from.At) / (to.At - from.At), 0, 1); t = t * t * (3 - 2 * t);
        var right = from.Right.Lerp(to.Right, t);
        b.P.Hold = (from.Left.Lerp(to.Left, t), right);
        if (b.Loot != null) { b.Loot.Visible = b.Grab is > 0.35f and < 1.22f; b.Loot.Position = right + new Vector3(0.03f, 0.04f, 0.06f); b.Loot.Rotation = new Vector3(-0.5f, 0.35f, 0.2f); }
        if (b.Grab < Pocketing[^1].At) return;
        b.Grab = -1; b.P.Hold = null; b.Loot?.QueueFree(); b.Loot = null;
    }

    // ---- what they carry

    private const float BasketLimit = 0.36f;

    private void Carry(Body b, Customer c)
    {
        // What is hidden in a jacket does not show in the basket.
        int shown = c.Basket.Count - (c.Stolen != 0 ? 1 : 0);
        int load = shown == 0 ? 0 : HashCode.Combine(shown, c.Basket[^1], c.Bought);
        if (c.Doing is Doing.AtTill) load = 0; // the goods lie on the counter
        else if (c.Bought && c.Basket.Count == 0) load = 1;
        if (load == b.Load) return;
        b.Load = load;
        Drop(b);
        if (load == 0) return;
        if (load == 1) { Hang(b, b.Bag ??= Spawned("Props/PaperBag"), 0.02f); return; }
        var goods = c.Basket.Where(u => u != c.Stolen && _w.HasUnit(u)).Select(u => (Id: u, P: _w.Data.P(_w.U(u).Product))).ToList();
        if (goods.Count == 0) return;
        if (goods.Any(g => Math.Max(g.P.W, Math.Max(g.P.H, g.P.D)) > BasketLimit)) { Hug(b, goods); return; }
        Hang(b, b.Basket ??= Spawned("Props/Basket"), 0.02f);
        b.Items = new BoxCloud();
        b.Basket.AddChild(b.Items);
        var list = new List<BoxItem>();
        float x = -0.17f, y = -0.374f, row = 0;
        foreach (var (id, p) in goods.OrderByDescending(g => g.P.W * g.P.H * g.P.D).Take(8))
        {
            float w = Math.Min(p.W, p.H), h = p.D, d = Math.Max(p.W, p.H); // lying flat, long side across
            if (x + w > 0.19f) { x = -0.17f; y += row; row = 0; }
            if (d > 0.26f) d = 0.26f;
            var turn = p.H <= p.W ? new Basis(Vector3.Up, Mathf.Pi / 2) * new Basis(Vector3.Right, -Mathf.Pi / 2) : new Basis(Vector3.Right, -Mathf.Pi / 2);
            list.Add(BoxItem.Of(_w, id, new Transform3D(turn, new Vector3(x + w / 2, y + h / 2, 0))));
            x += w + 0.008f; row = Math.Max(row, h);
        }
        b.Items.Set(list);
    }

    /// <summary>Whoever sits puts the basket or bag on the floor beside the seat.</summary>
    private void SetDown(Body b)
    {
        if (b.P.Hanging is not MeshInstance3D what) return;
        b.P.Hanging = null; b.P.Arms(null);
        Reparented(what);
        AddChild(what);
        var side = new Basis(Vector3.Up, b.SeatYaw);
        what.Transform = new Transform3D(side * new Basis(Vector3.Up, 0.3f), b.Seat with { Y = -what.Mesh.GetAabb().Position.Y } + side * new Vector3(b.Desk ? 0.62f : 0.50f, 0, b.Desk ? 0.1f : 0.52f));
    }

    private static MeshInstance3D Spawned(string model) => new() { Mesh = Models.Get(model) };

    /// <summary>Something that hangs from the right hand.</summary>
    private static void Hang(Body b, Node3D what, float drop)
    {
        if (what.GetParent() != b.P) { Reparented(what); b.P.AddChild(what); }
        what.Visible = true;
        b.P.Hanging = what;
        b.P.HangDrop = drop;
        b.P.Arms(b.P.Female ? "hold_bag_idle_01" : "hold_bag_idle", "right");
    }

    /// <summary>Big boxes are carried in front of the body with both arms.</summary>
    private void Hug(Body b, List<(int Id, ProductDef P)> goods)
    {
        var list = new List<BoxItem>();
        float y = 0.86f, wide = 0, deep = 0, first = 0;
        foreach (var (id, p) in goods.OrderByDescending(g => g.P.W * g.P.D).Take(3))
        {
            bool lie = p.H > 0.34f && p.D < 0.30f; // tall flat boxes such as monitors lie on their back
            float w = Math.Max(p.W, lie ? p.H : p.D), d = Math.Min(p.W, lie ? p.H : p.D), h = lie ? p.D : p.H;
            if (list.Count > 0 && y + h > 1.42f) break;
            bool swap = (lie ? p.H : p.D) > p.W;
            var turn = (swap ? new Basis(Vector3.Up, Mathf.Pi / 2) : Basis.Identity) * (lie ? new Basis(Vector3.Right, -Mathf.Pi / 2) : Basis.Identity);
            deep = Math.Max(deep, d); wide = Math.Max(wide, w); if (first == 0) first = h;
            list.Add(BoxItem.Of(_w, id, new Transform3D(turn, new Vector3(0, y + h / 2, 0.17f + d / 2))));
            y += h;
        }
        b.P.AddChild(b.Items = new BoxCloud());
        b.Items.Set(list);
        float reach = Math.Min(wide / 2 + 0.01f, 0.36f), z = 0.16f + Math.Min(deep * 0.55f, 0.24f), at = 0.86f + Math.Min(first * 0.35f, 0.12f);
        b.P.Hold = (new Vector3(reach, at, z), new Vector3(-reach, at, z));
    }

    /// <summary>Shows what someone has in their hands: a carton or single boxes.</summary>
    public void CarryCarton(Body b, Hand h)
    {
        int load = h.Carton != 0 && _w.CartonById(h.Carton) is { } k ? HashCode.Combine(k.Id, k.Units.Count) : h.Units.Count > 0 ? HashCode.Combine(h.Units.Count, h.Units[^1]) : 0;
        if (load == b.Load) return;
        b.Load = load;
        Drop(b);
        if (load == 0) return;
        if (h.Carton != 0) CarryCarton(b, _w.CartonById(h.Carton)!); else Hug(b, [.. h.Units.Select(u => (u, _w.Data.P(_w.U(u).Product)))]);
    }

    private void CarryCarton(Body b, Carton k)
    {
        var p = _w.Data.P(k.Product);
        float at = Math.Min(0.92f, 1.32f - p.Pack.H), z = 0.17f + p.Pack.D / 2;
        if (!_w.Sealed(k))
        {
            b.P.AddChild(b.Carton = new OpenCarton { Position = new Vector3(0, at, z) });
            b.Carton.Show(_w, k);
        }
        else
        {
            b.P.AddChild(b.Closed = new BoxCloud(true, k.Crushed));
            b.Closed.Set([new BoxItem(new Transform3D(Basis.Identity, new Vector3(0, at + p.Pack.H / 2, z)), new Vector3(p.Pack.W, p.Pack.H, p.Pack.D), Goods.Layer(p.Id), k.Crushed)]);
        }
        float reach = Math.Min(p.Pack.W / 2 + 0.01f, 0.36f);
        b.P.Hold = (new Vector3(reach, at + 0.07f, z), new Vector3(-reach, at + 0.07f, z));
    }

    private static void Drop(Body b)
    {
        b.P.Hold = null; b.P.Hanging = null; b.P.Arms(null);
        if (b.Basket != null) b.Basket.Visible = false;
        if (b.Bag != null) b.Bag.Visible = false;
        b.Items?.QueueFree(); b.Items = null;
        b.Stack?.QueueFree(); b.Stack = null;
        b.Carton?.QueueFree(); b.Carton = null;
        b.Closed?.QueueFree(); b.Closed = null;
    }

    // ---- every frame

    /// <summary>Turn round, sit down and, on a swivel chair, roll round to the desk. Getting up is the same backwards.</summary>
    private void Settle(Body b, float yaw)
    {
        static float Part(float s, float a, float z) { float t = Math.Clamp((s - a) / (z - a), 0, 1); return t * t * (3 - 2 * t); }
        float turn = Part(b.Sit, 0, b.Down), down = Part(b.Sit, b.Down - 0.06f, b.Desk ? 0.62f : 1), round = b.Desk ? Part(b.Sit, 0.60f, 0.97f) * Mathf.Pi : b.Chair != null ? Part(b.Sit, 0.9f, 1) * 0.42f * MathF.Sin((float)_time * 1.1f + b.Id) : 0; // whoever tries a chair swings to and fro
        b.P.Position = b.P.Position.Lerp(b.Seat, down);
        b.P.Rotation = new Vector3(0, Mathf.LerpAngle(yaw, b.SeatYaw, turn) + round, 0);
        if (b.Chair != null && IsInstanceValid(b.Chair)) b.Chair.GlobalRotation = new Vector3(0, Mathf.LerpAngle(b.SeatYaw + (b.Desk ? ChairRest : TryRest), b.SeatYaw, turn) + round, 0);
    }

    /// <summary>People walk around the player instead of through them.</summary>
    private Vector3 Around(Body b, Vector3 at)
    {
        const float room = 0.62f, ahead = 1.4f;
        if (!Player || !b.Moving) return Vector3.Zero;
        var step = b.To - b.From;
        if (step.LengthSquared() < 1e-6f) return Vector3.Zero;
        step = step.Normalized();
        Vector3 to = at - Eye with { Y = 0 }, side = new(-step.Z, 0, step.X);
        float along = Math.Abs(to.Dot(step)), lateral = to.Dot(side);
        if (along > ahead || Math.Abs(lateral) > room) return Vector3.Zero;
        float t = Math.Clamp((ahead - along) / (ahead - 0.45f), 0, 1);
        return side * (((lateral < 0 ? -room : room) - lateral) * t * t * (3 - 2 * t));
    }

    /// <summary>Places everybody between the last two steps. Alpha runs from 0 to 1.</summary>
    public void Frame(float alpha, double delta)
    {
        _time += delta;
        foreach (var b in Bodies.Values)
        {
            var at = b.From.Lerp(b.To, alpha);
            b.Aside = b.Aside.Lerp(Around(b, at), 1 - MathF.Exp(-5 * (float)delta));
            b.P.Position = at + b.Aside;
            float now = b.P.Rotation.Y, want = Mathf.LerpAngle(b.YawFrom, b.YawTo, alpha);
            b.Sit = Mathf.MoveToward(b.Sit, b.Sitting ? 1 : 0, (float)delta / (b.Sitting ? b.Desk ? 2.6f : 1.3f : b.Desk ? 1.5f : 0.9f));
            if (b.Sit > 0) Settle(b, want); else b.P.Rotation = new Vector3(0, Mathf.LerpAngle(now, want, 1 - MathF.Exp(-9 * (float)delta)), 0);
            if (b.Grab >= 0) Pocketed(b, (float)delta);
            if (b.Act == "walk") b.P.Walk(b.Speed > 1.42f ? "walk_fast_01" : b.Speed < 0.55f ? "walk_slow_01" : b.Walk, Math.Max(b.Speed, 0.25f));
            float d = b.P.Position.DistanceSquaredTo(Eye);
            bool plays = b.Desk && b.Sit > 0.96f && b.P.Hold != null;
            if (!Silent && d < 90 && (plays || b.Act == "office" && b.P.Playing == "work_table") && !Mains.Dead)
                (b.Types ??= new Typist()).Frame(delta, plays, b.P.ToGlobal(plays ? b.P.Hold!.Value.Left : new Vector3(0.05f, 0.8f, 0.5f)), b.P.ToGlobal(plays ? b.P.Hold!.Value.Right : new Vector3(-0.28f, 0.8f, 0.5f)), _rng);
            b.P.Every = d > 400 ? 4 : d > 120 ? 2 : 1;
        }
    }
}
