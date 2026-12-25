using PCShop.Sim;

namespace Shop.Tests;

public class Claims_Bad_deliveries_are_noticed_and_paid_for
{
    static void Ok(World w, Op op, int a = 0, int b = 0, string s = "", float x = 0, float z = 0) { string no = w.Do(1, new Cmd(op, a, b, X: x, Z: z, S: s))!; Assert.True(no == null, $"{op} {s}: {no}"); }

    /// <summary>A morning on which a crushed carton and one with too few pieces have come from a supplier.</summary>
    internal static (World W, Complaint Crushed, Complaint Missing) Morning(string supplier)
    {
        var w = Quiet.Shop(6);
        w.S.Cash = 90_000_000;
        for (int day = 0; day < 40; day++)
        {
            if (w.S.Complaints.Find(q => q.Crushed) is { } a && w.S.Complaints.Find(q => !q.Crushed) is { } b && a.Day == w.S.Day && b.Day == w.S.Day) return (w, a, b);
            w.S.Cartons.Clear(); w.S.Units.RemoveAll(u => u.At == Place.Carton); w.S.Complaints.Clear();
            w = World.Load(DataTests.Data, w.Save());
            Ok(w, Op.PlaceOrder, s: supplier + "|mouse-quillon-m1*25,cable-oakline-hdmi*25,headset-sondry-h1*20");
            Quiet.NextDay(w);
        }
        throw new Exception("nothing ever went wrong");
    }

    [Fact]
    public void Bad_deliveries_are_noticed_and_paid_for()
    {
        var (w, crushed, missing) = Morning("nordhall");
        var k = w.CartonById(crushed.Carton)!; var few = w.CartonById(missing.Carton)!;
        Assert.True(k.Crushed && !few.Crushed);
        Assert.Equal(w.Data.P(k.Product).PackSize, k.Units.Count);
        Assert.Equal(w.Data.P(few.Product).PackSize - missing.Pieces, few.Units.Count);
        Assert.Contains(k.Units, u => w.U(u).Defect != Defect.None);
        // Nobody has touched the cartons yet, so nobody knows.
        Assert.Contains("nothing to report", w.Do(1, new Cmd(Op.Claim, crushed.Id)));
        Ok(w, Op.PickCarton, k.Id);
        Assert.True(crushed.Found);
        Assert.Contains("Put the carton down", w.Do(1, new Cmd(Op.Claim, crushed.Id, 1)));
        Ok(w, Op.DropCarton, x: k.X, z: k.Z);
        Ok(w, Op.PickCarton, few.Id);
        Assert.True(missing.Found);
        Ok(w, Op.DropCarton, x: few.X, z: few.Z);

        long cash = w.S.Cash; int units = w.S.Units.Count, whole = k.Units.Count;
        Assert.Contains("nothing to send back", w.Do(1, new Cmd(Op.Claim, missing.Id, 1)));
        Ok(w, Op.Claim, missing.Id);
        Assert.Equal(cash + missing.Value, w.S.Cash);
        Ok(w, Op.Claim, crushed.Id, 1);
        Assert.Equal(cash + missing.Value + crushed.Value, w.S.Cash);
        Assert.Equal(units - whole, w.S.Units.Count);
        Assert.Null(w.CartonById(crushed.Carton));
        Assert.Contains("nothing to report", w.Do(1, new Cmd(Op.Claim, crushed.Id, 1)));
        Quiet.Books(w);
    }
}

public class Claims_Keeping_waiting_and_the_manager
{
    [Fact]
    public void Keeping_waiting_and_the_manager()
    {
        // Farport pays less. Who keeps the carton gets part of the value and cheaper goods.
        var (w, crushed, missing) = Claims_Bad_deliveries_are_noticed_and_paid_for.Morning("cityparts");
        string text = w.Save();
        var k = w.CartonById(crushed.Carton)!;
        Assert.Null(w.Do(1, new Cmd(Op.PickCarton, k.Id)));
        long cash = w.S.Cash, cost = w.U(k.Units[0]).Cost, pays = w.Refund(crushed, false);
        Assert.InRange(pays, crushed.Value * 39 / 100, crushed.Value * 41 / 100);
        Assert.Null(w.Do(1, new Cmd(Op.Claim, crushed.Id)));
        Assert.Equal(cash + pays, w.S.Cash);
        Assert.InRange(w.U(k.Units[0]).Cost, cost * 59 / 100, cost * 61 / 100 + 1);
        Quiet.Books(w);
        // Two days later nobody wants to hear about it.
        w = World.Load(DataTests.Data, text);
        Assert.Null(w.Do(1, new Cmd(Op.PickCarton, crushed.Carton)));
        Assert.Null(w.Do(1, new Cmd(Op.DropCarton, X: k.X, Z: k.Z)));
        Quiet.NextDay(w);
        Assert.Contains(w.S.Complaints, q => q.Id == crushed.Id && q.Found);
        Quiet.NextDay(w);
        Assert.DoesNotContain(w.S.Complaints, q => q.Id == crushed.Id);
        // A manager writes to the supplier as soon as somebody has noticed something.
        w = World.Load(DataTests.Data, text);
        Career_Results_are_counted_and_judged.Hire(w, "manager", 5);
        if (w.S.Phase == Phase.Morning) Assert.Null(w.Do(1, new Cmd(Op.OpenShop)));
        Assert.Null(w.Do(1, new Cmd(Op.PickCarton, missing.Carton)));
        var few = w.CartonById(missing.Carton)!;
        Assert.Null(w.Do(1, new Cmd(Op.DropCarton, X: k.X, Z: k.Z + 0.9f)));
        Assert.True(Quiet.Until(w, () => !w.S.Complaints.Exists(q => q.Id == missing.Id), 1500), "the manager reported nothing");
        Assert.Contains(w.S.Ledger, l => l.Kind == "stock" && l.Cents == missing.Value);
        Quiet.Books(w);
    }
}
