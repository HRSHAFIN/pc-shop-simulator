using Godot;
using PCShop.Sim;

namespace PCShop.View;

/// <summary>Short movements of boxes from a hand to a shelf, or of cartons to the floor. The real thing appears when the flight ends.</summary>
public partial class Flights : Node3D
{
    private sealed class Flight { public Vector3 Size; public int Layer; public Transform3D From, To; public float T, Length, Arc; public bool Carton, Crushed; public Action? End; }
    private readonly List<Flight> _list = [];
    private readonly BoxCloud _boxes = new(), _cartons = new(true), _crushed = new(true, true);

    public override void _Ready() { AddChild(_boxes); AddChild(_cartons); AddChild(_crushed); }

    public void Send(ProductDef p, Transform3D from, Transform3D to, float seconds, bool carton, Action? end = null, float arc = 0.10f, bool crushed = false) => _list.Add(new Flight
    {
        Size = carton ? new Vector3(p.Pack.W, p.Pack.H, p.Pack.D) : new Vector3(p.W, p.H, p.D), Layer = Goods.Layer(p.Id), From = from.Orthonormalized(), To = to.Orthonormalized(), Length = seconds, Carton = carton, Crushed = crushed, End = end, Arc = arc,
    });

    public override void _Process(double delta)
    {
        if (_list.Count == 0) { if (_boxes.Visible || _cartons.Visible || _crushed.Visible) { _boxes.Set([]); _cartons.Set([]); _crushed.Set([]); } return; }
        var boxes = new List<BoxItem>(); var cartons = new List<BoxItem>(); var crushed = new List<BoxItem>();
        foreach (var f in _list)
        {
            f.T += (float)delta / f.Length;
            float t = Math.Min(f.T, 1), e = 1 - (1 - t) * (1 - t);
            var at = new Transform3D(new Basis(f.From.Basis.GetRotationQuaternion().Slerp(f.To.Basis.GetRotationQuaternion(), e)), f.From.Origin.Lerp(f.To.Origin, e) + new Vector3(0, MathF.Sin(e * Mathf.Pi) * f.Arc, 0));
            (f.Crushed ? crushed : f.Carton ? cartons : boxes).Add(new BoxItem(at, f.Size, f.Layer, f.Crushed));
        }
        _boxes.Set(boxes); _cartons.Set(cartons); _crushed.Set(crushed);
        foreach (var f in _list.Where(f => f.T >= 1).ToList()) { _list.Remove(f); f.End?.Invoke(); }
    }
}
