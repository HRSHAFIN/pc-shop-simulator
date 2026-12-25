using Godot;
using PCShop.Sim;

namespace PCShop.View;

/// <summary>Where every part, plug and screw of a machine sits, in the machine's own space: x to the right, z out towards the person working on it. PcLayout for desktops, LaptopLayout for laptops.</summary>
public abstract class MachineLayout
{
    /// <summary>One cable: where its plug belongs, where it is now, how large the plug is, which way it points, and the wires behind it.</summary>
    public sealed record Cable(string Id, Vector3 Seat, Vector3 Now, Vector3 Size, List<Vector3[]> Wires, float Radius, Vector3 Pull);

    /// <summary>How much room it takes on the table: width, height, depth.</summary>
    public abstract Vector3 Room { get; }
    /// <summary>The middle of the processor's upper side, where the thermal paste goes, and how large a drop is there.</summary>
    public abstract Vector3 Paste { get; }
    public virtual float Drop => 1;
    /// <summary>The power button, or null when nobody can reach it.</summary>
    public abstract Vector3? Button { get; }
    /// <summary>How the machine stands on the table.</summary>
    public virtual Basis Stand => Basis.Identity;
    /// <summary>The models that show a part, each with its place. Empty when the part cannot be seen from here.</summary>
    public abstract List<(string Model, Transform3D At)> Place(string slot, ProductDef p, IReadOnlyList<(string Slot, ProductDef P)> others);
    /// <summary>The cable with this name as it lies when plugged in, or hanging loose in front of its socket.</summary>
    public abstract Cable? Wire(string id, bool plugged, IReadOnlyList<(string Slot, ProductDef P)> parts);
    /// <summary>Heads of the screws that hold a part, for showing and tightening them.</summary>
    public abstract List<Vector3> Screws(string slot, ProductDef p, IReadOnlyList<(string Slot, ProductDef P)> parts);

    protected static Transform3D T(Vector3 at) => new(Basis.Identity, at);
    /// <summary>Several wires side by side.</summary>
    protected static List<Vector3[]> Fan(int n, Vector3 across, Func<Vector3, Vector3[]> line) => [.. Enumerable.Range(0, n).Select(i => line(across * (n == 1 ? 0 : i / (n - 1f) - 0.5f)))];
}
