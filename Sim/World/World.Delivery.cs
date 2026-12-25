namespace PCShop.Sim;

// Local deliveries by an employee of the shop.
public sealed partial class World
{
    /// <summary>Whether somebody who delivers in town works today.</summary>
    public bool HasDriver() { foreach (var s in S.Staff) if (s.Role == "driver" && !OffOn(s, S.Day)) return true; return false; }

    /// <summary>Whether the parcel service takes this order, or a customer or one of the staff.</summary>
    public bool ByCourier(WebOrder o) => o.Method is "standard" or "express" || (o.Method == "local" && !S.Staff.Exists(s => s.Role == "driver"));

    private void Driver(Staff s)
    {
        switch (s.Task)
        {
            case "leave":
                s.Status = T("delivery.on-the-way-to-customers");
                if (s.Path.Count < 2 && s.Z < 1 && !Send(s, Nav.WayRight, Nav.WayZ)) { s.Task = "out"; return; }
                if (!Walk(s)) return;
                s.Task = "out";
                s.Status = T("delivery.delivering-in-town");
                s.Timer = (30 + 9 * S.WebOrders.Count(o => o.Driver == s.Id && o.Status == "out")) * 10;
                return;
            case "out":
                DropOff(s);
                s.Task = "";
                s.DirX = 0; s.DirZ = 1;
                return;
        }
        var ready = S.WebOrders.Where(o => o.Status == "packed" && o.Method == "local").OrderBy(o => o.Id).Take(4).ToList();
        if (ready.Count == 0 || Minute > CloseMinute - 40) { Idle(s, T("delivery.waiting-for-local-orders")); return; }
        var table = FurnitureById(ready[0].Table) ?? S.Furniture.Find(f => Data.F(f.Def).Kind == "packing");
        if (table == null) { Idle(s, T("delivery.waiting-for-local-orders")); return; }
        s.Task = "fetch";
        s.Status = T("delivery.collecting-parcels");
        if (!Be(s, WorkSpot(table))) return;
        foreach (var o in ready) { o.Status = "out"; o.Driver = s.Id; }
        Say("driver", s.Id, ready.Count);
        s.Task = "leave";
        s.Timer = Ticks(s, 1.2);
    }

    /// <summary>Everything this person has with them reaches the customers.</summary>
    private void DropOff(Staff s)
    {
        foreach (var o in S.WebOrders)
        {
            if (o.Status != "out" || o.Driver != s.Id) continue;
            o.Status = "delivered";
            o.Driver = 0;
            EarnTaxed(o.Total - o.Lines.Sum(l => l.Cost * l.Qty), "shipping", T("common.delivery-charge"));
            bool broken = _rWeb.Chance(o.Damage * 0.4);
            var goods = o.Lines.Sum(l => l.Cost * l.Qty);
            foreach (int id in o.Units.ToArray())
            {
                var u = U(id);
                broken |= u.Defect == Defect.Dead;
                BookSale(u, o.Lines.Find(l => l.Product == u.Product)!.Cost, null, "online");
            }
            Count("shipped");
            Count("local");
            s.Xp += 8;
            Worked(s);
            AddXp(8);
            if (broken)
            {
                Pay(goods, "refunds", T("common.damaged-in-transit", o.Name));
                Note(T("common.a-parcel-for-arrived-damaged", o.Name, goods), "bad");
                AddReview(o.Name, 24, Words(o.Padding ? WebBroken : WebLoose, o.Id), true);
            }
            else if (_rWeb.Chance(0.40)) AddReview(o.Name, 82 + (o.Paper ? 6 : 0) + s.Skill - (S.Day > o.ShipBy ? 30 : 0), Words(S.Day > o.ShipBy ? WebLate : WebLocal, o.Id, Data.P(o.Lines[0].Product).Category), true);
        }
    }
}
