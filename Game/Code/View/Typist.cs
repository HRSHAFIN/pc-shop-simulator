using Godot;

namespace PCShop.View;

/// <summary>What one hears of somebody at a keyboard: keys and clicks in an uneven rhythm. Whoever plays a game taps single keys and clicks a lot; whoever writes types words with pauses in between.</summary>
public sealed class Typist
{
    private double _key = 0.4, _click = 0.9;
    private int _word;

    public void Frame(double delta, bool game, Vector3 keys, Vector3 mouse, RandomNumberGenerator rng)
    {
        if ((_key -= delta) <= 0)
        {
            App.I.Sound.Play("key", keys + new Vector3(rng.RandfRange(-0.08f, 0.08f), 0, 0), rng.RandfRange(-3, 1));
            if (game) _key = rng.Randf() < 0.3f ? rng.RandfRange(0.10f, 0.18f) : rng.RandfRange(0.25f, 0.85f);
            else if (--_word > 0) _key = rng.RandfRange(0.075f, 0.19f);
            else { _word = rng.RandiRange(4, 24); _key = rng.RandfRange(0.6f, 2.9f); if (rng.Randf() < 0.5f) _click = Math.Min(_click, rng.RandfRange(0.3f, 0.6f)); }
        }
        if ((_click -= delta) <= 0)
        {
            App.I.Sound.Play("mouse", mouse, rng.RandfRange(-2, 1));
            _click = rng.Randf() < (game ? 0.45f : 0.3f) ? rng.RandfRange(0.14f, 0.28f) : game ? rng.RandfRange(0.4f, 1.6f) : rng.RandfRange(2, 7);
        }
    }
}
