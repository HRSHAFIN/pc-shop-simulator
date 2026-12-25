using Godot;
using PCShop.View;

namespace PCShop;

/// <summary>Reads people and their clothes in the background while the game already runs, so nobody makes the picture stop when they come in.</summary>
public partial class Ahead : Node
{
    private readonly Queue<string> _waiting = new();
    private readonly List<Resource> _kept = [];
    private readonly List<string> _busy = [];

    public override void _Ready()
    {
        foreach (string tune in new[] { "day1", "day2", "day3", "evening", "night" }) _waiting.Enqueue($"res://Assets/Audio/music-{tune}.ogg");
        foreach (var who in Person.All)
        {
            _waiting.Enqueue($"res://Assets/People/{who.Name}.glb");
            foreach (string part in new[] { "body_color.jpg", "body_normal.jpg", "body_gloss.jpg", "head_color.jpg", "head_normal.jpg", "head_gloss.jpg", "opacity_color.png", "body_color_1.jpg", "body_color_2.jpg" })
                if (ResourceLoader.Exists($"res://Assets/People/{who.Look}_{part}")) _waiting.Enqueue($"res://Assets/People/{who.Look}_{part}");
        }
    }

    public override void _Process(double delta)
    {
        for (int i = _busy.Count - 1; i >= 0; i--)
        {
            var state = ResourceLoader.LoadThreadedGetStatus(_busy[i]);
            if (state == ResourceLoader.ThreadLoadStatus.InProgress) continue;
            if (state == ResourceLoader.ThreadLoadStatus.Loaded) _kept.Add(ResourceLoader.LoadThreadedGet(_busy[i]));
            _busy.RemoveAt(i);
            break; // one at a time reaches the graphics card
        }
        while (_busy.Count < 3 && _waiting.Count > 0) { string next = _waiting.Dequeue(); if (ResourceLoader.LoadThreadedRequest(next) == Error.Ok) _busy.Add(next); }
        if (_busy.Count == 0 && _waiting.Count == 0) SetProcess(false);
    }
}
