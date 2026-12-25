namespace PCShop.Sim;

// Deliveries that are not as they should be, and what the supplier pays for it.
public sealed partial class World
{
    /// <summary>What a supplier pays of the value when the shop keeps a crushed carton.</summary>
    public const double CrushedShare = 0.4;
    /// <summary>On how many days a complaint counts. The day of the delivery is the first.</summary>
    public const int ClaimDays = 2;

    /// <summary>Now and then a carton was dropped on the way, or somebody in the warehouse miscounted. Returns how many pieces are missing.</summary>
    private int Mishap(Supplier s, Carton k, int pieces, long cost)
    {
        if (S.Day < 3 || !_rLife.Chance(s.Careless)) return 0;
        k.Crushed = pieces < 3 || _rLife.Chance(0.55);
        int missing = k.Crushed ? 0 : _rLife.Range(1, pieces / 3 + 1);
        S.Complaints.Add(new Complaint { Id = NewId(), Supplier = s.Id, Product = k.Product, Carton = k.Id, Crushed = k.Crushed, Pieces = k.Crushed ? pieces : missing, Value = cost * (k.Crushed ? pieces : missing), Day = S.Day });
        return missing;
    }

    /// <summary>Nobody has opened it yet. From outside, a carton with missing pieces looks like any other.</summary>
    public bool Sealed(Carton k) { int full = Data.P(k.Product).PackSize; return k.Units.Count >= full || S.Complaints.Find(q => q.Carton == k.Id && !q.Crushed) is { } q && k.Units.Count + q.Pieces >= full; }

    /// <summary>What a fall does to a box in a crushed carton.</summary>
    private Defect Bruise() => _rLife.NextDouble() switch { < 0.14 => Defect.Dead, < 0.60 => Defect.Cosmetic, _ => Defect.None };

    /// <summary>Whoever lifts a carton notices that it is crushed or too light. Employees may overlook that something is missing.</summary>
    private void Notice(Carton k, int actor)
    {
        if (S.Complaints.Find(x => x.Carton == k.Id && !x.Found) is not { } q) return;
        if (!q.Crushed && StaffById(actor) is { } s && !_rStaff.Chance(0.45 + 0.055 * s.Skill)) return;
        q.Found = true;
        string what = Data.P(q.Product).Name, from = SupplierById(q.Supplier).Name;
        Note(q.Crushed ? $"The carton with the {what} is crushed. Tell {from}, on the Suppliers page." : $"{q.Pieces} {what} {(q.Pieces == 1 ? "is" : "are")} missing in this carton. Tell {from}, on the Suppliers page.", "warn");
        Say("fault", k.Id, actor);
    }

    /// <summary>What the supplier pays when the carton is kept, or sent back.</summary>
    public long Refund(Complaint q, bool back) => (long)(q.Value * SupplierById(q.Supplier).Pays * (q.Crushed && !back ? CrushedShare : 1));

    /// <summary>Reports a fault to the supplier. A complaint, B 1 to send the carton back.</summary>
    private string? Claim(in Cmd c, bool apply)
    {
        int id = c.A;
        bool back = c.B == 1;
        if (S.Complaints.Find(x => x.Id == id) is not { Found: true } q) return "There is nothing to report.";
        var k = CartonById(q.Carton);
        if (back)
        {
            if (!q.Crushed) return "There is nothing to send back.";
            if (k == null || k.Units.Count < q.Pieces) return "Some of it is already unpacked.";
            if (k.Holder != 0) return "Put the carton down first.";
            if (k.Units.Exists(u => U(u).Reserved != 0)) return "Some of it is set aside for an order.";
        }
        if (!apply) return null;
        long pays = Refund(q, back);
        if (back) { foreach (int u in k!.Units.ToArray()) Discard(U(u)); RemoveCarton(k); Settle(); }
        else if (q.Crushed && k != null) foreach (int u in k.Units) U(u).Cost -= (long)(U(u).Cost * CrushedShare * SupplierById(q.Supplier).Pays);
        S.Complaints.Remove(q);
        Earn(pays, "stock", $"{SupplierById(q.Supplier).Name}, {(q.Crushed ? "crushed carton" : "missing goods")}");
        Count("claims");
        Say("claimed", q.Id, back ? 1 : 0, 0, 0, SupplierById(q.Supplier).Name, pays);
        return null;
    }

    /// <summary>A shop manager reports faults as soon as somebody has noticed them.</summary>
    private void ClaimMinute()
    {
        if (S.Complaints.Count == 0 || S.Staff.Find(s => s.Role == "manager" && s.Working) is not { } boss) return;
        foreach (var q in S.Complaints.ToArray())
        {
            if (!q.Found || CartonById(q.Carton) is { Holder: not 0 }) continue;
            bool back = Check(1, new Cmd(Op.Claim, q.Id, 1)) == null;
            long pays = Refund(q, back);
            if (Do(MaxPlayers + 1, new Cmd(Op.Claim, q.Id, back ? 1 : 0)) != null) continue;
            Worked(boss);
            Note($"Your manager {(back ? "sent a crushed carton back to" : q.Crushed ? "reported a crushed carton to" : "reported missing goods to")} {SupplierById(q.Supplier).Name}: {Det.Money(pays)} back.");
        }
    }

    /// <summary>For tests and pictures: treats a carton the way a careless supplier does.</summary>
    public void Spoil(Carton k, bool crushed)
    {
        int full = k.Units.Count, missing = crushed ? 0 : Math.Max(1, full / 4);
        if (full == 0 || S.Complaints.Exists(q => q.Carton == k.Id)) return;
        k.Crushed = crushed;
        S.Complaints.Add(new Complaint { Id = NewId(), Supplier = k.Supplier == "" ? "cityparts" : k.Supplier, Product = k.Product, Carton = k.Id, Crushed = crushed, Pieces = crushed ? full : missing, Value = U(k.Units[0]).Cost * (crushed ? full : missing), Day = S.Day });
        if (crushed) foreach (int u in k.Units) U(u).Defect = Bruise();
        for (int i = 0; i < missing; i++) Discard(U(k.Units[^1]));
        StockVersion++;
    }

    private void ClaimsMorning()
    {
        foreach (var q in S.Complaints) if (q.Found && q.Day + ClaimDays <= S.Day) Note($"It is too late now to complain to {SupplierById(q.Supplier).Name}.", "bad");
        S.Complaints.RemoveAll(q => q.Day + ClaimDays <= S.Day);
    }
}
