namespace PCShop.Sim;

/// <summary>
/// How the retail boxes of one product sit in a delivery carton, and how big that carton is.
/// Turn: 0 upright, 1 upright and turned, 2 lying on the back, 3 lying and turned, 4 on the side, 5 on the side and turned.
/// </summary>
public readonly record struct Packing(int Turn, int Nx, int Ny, int Nz, float Bx, float By, float Bz, float W, float H, float D)
{
    public const float Wall = 0.010f;

    /// <summary>The side lengths of a box when turned: along x, y and z.</summary>
    public static (float X, float Y, float Z) Turned(ProductDef p, int turn) => turn switch
    {
        0 => (p.W, p.H, p.D), 1 => (p.D, p.H, p.W), 2 => (p.W, p.D, p.H), 3 => (p.H, p.D, p.W), 4 => (p.H, p.W, p.D), _ => (p.D, p.W, p.H),
    };

    /// <summary>Tries every way to stack the boxes and keeps the handiest carton: compact, not too tall, and narrow enough for a stock rack when possible.</summary>
    public static Packing Of(ProductDef p)
    {
        Packing best = default;
        double low = double.MaxValue;
        for (int turn = 0; turn < 6; turn++)
        {
            var (bx, by, bz) = Turned(p, turn);
            for (int ny = 1; ny <= p.PackSize; ny++)
                for (int nz = 1; nz * ny <= p.PackSize; nz++)
                {
                    if (p.PackSize % (ny * nz) != 0) continue;
                    int nx = p.PackSize / (ny * nz);
                    float w = nx * bx + 2 * Wall, h = ny * by + 2 * Wall, d = nz * bz + 2 * Wall;
                    if (w < d - 0.0005f) continue; // the long side is the front
                    double cost = w * h + w * d + h * d;
                    cost *= 1 + 0.25 * Math.Max(0, w / d - 1.6) + 0.35 * Math.Max(0, h / d - 1.0) + turn * 0.03;
                    if (d > 0.45f) cost *= 1.6;
                    if (w > 0.60f) cost *= 1.3 + w;
                    if (h > 0.45f) cost *= 1.5;
                    if (h < 0.12f) cost *= 1.3;
                    if (p.PackSize == 1 && turn is not (0 or 1)) cost *= 4; // big single boxes stand up
                    if (cost < low) { low = cost; best = new Packing(turn, nx, ny, nz, bx, by, bz, w, h, d); }
                }
        }
        return best;
    }

    /// <summary>Middle of box number i inside the carton, counted from the bottom layer; the origin is the middle of the carton's floor.</summary>
    public (float X, float Y, float Z) At(int i)
    {
        int layer = i / (Nx * Nz), k = i % (Nx * Nz);
        return ((k % Nx + 0.5f) * Bx - Nx * Bx / 2, Wall + (layer + 0.5f) * By, (k / Nx + 0.5f) * Bz - Nz * Bz / 2);
    }
}
