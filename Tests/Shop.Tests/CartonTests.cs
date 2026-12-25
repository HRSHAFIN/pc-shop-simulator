using PCShop.Sim;

namespace Shop.Tests;

public class CartonTests
{
    [Fact]
    public void Every_product_fills_its_carton_exactly_and_fits()
    {
        var data = DataTests.Data;
        var bad = new List<string>();
        foreach (var p in data.Products)
        {
            var k = p.Pack;
            if (k.Nx * k.Ny * k.Nz != p.PackSize) bad.Add($"{p.Id}: holds {k.Nx * k.Ny * k.Nz}, needs {p.PackSize}");
            if (p.PackSize > 1 && (k.H > 0.46f || k.D > World.RackSlotWidth || k.W > 0.72f)) bad.Add($"{p.Id}: {k.W:0.00} x {k.H:0.00} x {k.D:0.00} does not fit a rack");
            for (int i = 0; i < p.PackSize; i++)
            {
                var (x, y, z) = k.At(i);
                if (Math.Abs(x) + k.Bx / 2 > k.W / 2 || Math.Abs(z) + k.Bz / 2 > k.D / 2 || y - k.By / 2 < 0 || y + k.By / 2 > k.H) bad.Add($"{p.Id}: box {i} sticks out");
                for (int j = 0; j < i; j++)
                {
                    var (a, b, c) = k.At(j);
                    if (Math.Abs(a - x) < k.Bx - 0.001f && Math.Abs(b - y) < k.By - 0.001f && Math.Abs(c - z) < k.Bz - 0.001f) bad.Add($"{p.Id}: boxes {i} and {j} overlap");
                }
            }
        }
        Assert.Empty(bad);
    }

    [Fact]
    public void Cartons_stack_and_settle()
    {
        var w = World.Create(DataTests.Data, new NewGame { Seed = 7, Player = "Tester" });
        var on = w.S.Cartons.Where(c => c.Rack != 0).Take(2).ToArray();
        foreach (var k in on)
        {
            Assert.Null(w.Do(1, new Cmd(Op.PickCarton, k.Id)));
            Assert.Null(w.Do(1, new Cmd(Op.DropCarton, 0, X: 0.5f, Z: -10.5f)));
        }
        Assert.Equal(0, on[0].Y);
        Assert.Equal(w.Data.P(on[0].Product).Pack.H, on[1].Y, 3);
        Assert.Null(w.Do(1, new Cmd(Op.PickCarton, on[0].Id)));
        Assert.Equal(0, on[1].Y);
        Assert.Contains("in the way", w.Check(1, new Cmd(Op.DropCarton, 0, X: 1.05f, Z: -13.2f)));
        Assert.Contains("wall", w.Check(1, new Cmd(Op.DropCarton, 0, X: 4.95f, Z: -10.5f)) ?? "");
    }
}
