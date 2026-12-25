using Godot;
using PCShop.Sim;

namespace PCShop.Play;

/// <summary>A way of working at one place with a fixed camera and a mouse pointer: the till, the workbench, the packing table, moving furniture.</summary>
public abstract partial class Mode : Node3D
{
    public Game G = null!;
    protected World W => G.W;
    /// <summary>The mode's own panels. Added to the interface layer and removed again when leaving.</summary>
    protected Control Panel = null!;
    /// <summary>How much of the right edge the mode's panel covers. Messages move aside for it.</summary>
    public virtual float Side => 0;

    // For controllers: the pointer jumps between the controls of the panel and the things on the table.
    public Control Area => Panel;
    /// <summary>The right stick turns the view here.</summary>
    public virtual bool Turns => false;
    /// <summary>The pointer is over something that can be used.</summary>
    public virtual bool Grip => false;
    /// <summary>The work is on the table and not in the panel: the pointer starts in the middle of the picture.</summary>
    public virtual bool Hands => false;
    /// <summary>Where the things on the table are on the screen.</summary>
    public virtual IEnumerable<Vector2> Spots() => [];
    /// <summary>Builds the labels again, because other keys have to be named.</summary>
    public virtual void Again() { }

    public virtual void Enter()
    {
        Panel = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Theme = UI.Ui.Theme };
        UI.Ui.Full(Panel);
        G.Layer.AddChild(Panel);
        G.Layer.MoveChild(Panel, 0);
    }

    public virtual void Leave() { Panel.QueueFree(); foreach (var f in G.View.Furniture.Values) f.Visible = true; }
    public virtual void Frame(double delta) { }
    public virtual void Input(InputEvent e) { }
    public virtual void Happened(SimEvent e) { }

    /// <summary>The line under the mouse pointer, from the camera into the shop.</summary>
    protected (Vector3 From, Vector3 Dir) Pointer()
    {
        return Ray(At);
    }

    private (Vector3 From, Vector3 Dir) Ray(Vector2 m) { var c = G.P.Camera; return (c.ProjectRayOrigin(m), c.ProjectRayNormal(m)); }

    /// <summary>The pointer on the screen, whoever moves it.</summary>
    protected Vector2 At => Pointed ?? Pad.At ?? G.GetViewport().GetMousePosition();

    /// <summary>A point on the screen where a thing can be seen and is hit first, or nothing when other things cover it.</summary>
    protected Vector2? Seen(Transform3D at, Vector3 size, Func<Vector3, Vector3, bool> hits)
    {
        var c = G.P.Camera;
        foreach (var (x, y) in new[] { (0f, 0f), (0.32f, 0f), (-0.32f, 0f), (0f, 0.32f), (0f, -0.32f), (0.36f, 0.36f), (-0.36f, 0.36f), (0.36f, -0.36f), (-0.36f, -0.36f) })
        {
            // The two longer sides of the thing span the area that is searched.
            var off = size.X <= size.Y && size.X <= size.Z ? new Vector3(0, x * size.Y, y * size.Z) : size.Y <= size.Z ? new Vector3(x * size.X, 0, y * size.Z) : new Vector3(x * size.X, y * size.Y, 0);
            var p = at * off;
            if (c.IsPositionBehind(p)) continue;
            var s = c.UnprojectPosition(p);
            var (from, dir) = Ray(s);
            if (hits(from, dir)) return s;
        }
        return null;
    }

    /// <summary>Hides furniture that stands between the camera and the points the player works at.</summary>
    protected void Unblock(int keep, Vector3 eye, params Vector3[] points)
    {
        foreach (var (id, v) in G.View.Furniture)
        {
            if (id == keep || v.D.Wall) { v.Visible = true; continue; }
            var box = v.Model.GetAabb().Grow(0.03f);
            var inv = v.Transform.AffineInverse();
            var from = inv * eye;
            v.Visible = !box.HasPoint(from) && !Array.Exists(points, p => box.IntersectsSegment(from, inv * p));
        }
    }

    /// <summary>Used by the automated checks instead of the real mouse.</summary>
    public static Vector2? Pointed;
}
