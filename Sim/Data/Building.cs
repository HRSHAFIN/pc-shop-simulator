using System.Text.Json;

namespace PCShop.Sim;

/// <summary>The shop's floor plan, loaded from Game/Data/building.json. Metres; x is east, z is south (the street).</summary>
public sealed class Building
{
    public sealed class Room { public string Id { get; set; } = ""; public string Zone { get; set; } = ""; public float X0 { get; set; } public float X1 { get; set; } public float Z0 { get; set; } public float Z1 { get; set; } }
    /// <summary>A gap in a wall. Axis is the direction the wall runs; At is its fixed coordinate; A0..A1 the span along it.</summary>
    public sealed class Opening { public string Id { get; set; } = ""; public string Kind { get; set; } = ""; public string Axis { get; set; } = "x"; public float At { get; set; } public float A0 { get; set; } public float A1 { get; set; } public float Y0 { get; set; } public float Y1 { get; set; } }
    /// <summary>Something fixed to a wall that belongs to the building. X and Z lie on the wall, Y is the height of its middle where that is not fixed, Rot is the way it looks; W and D is the place in front that stays free (0 = needs none).</summary>
    public sealed class Fixture { public string Kind { get; set; } = ""; public string Name { get; set; } = ""; public float X { get; set; } public float Y { get; set; } public float Z { get; set; } public int Rot { get; set; } public float W { get; set; } public float D { get; set; } }
    public sealed class Stage { public List<Room> Rooms { get; set; } = []; public List<Opening> Openings { get; set; } = []; public List<JsonElement[]> Lamps { get; set; } = []; public List<Fixture> Fixtures { get; set; } = []; }

    public float Height { get; set; }
    public List<Stage> Stages { get; set; } = [];

    public static Building Parse(string json) => JsonSerializer.Deserialize<Building>(json) ?? throw new InvalidDataException("building.json is empty");

    public IEnumerable<Room> RoomsAt(int stage) => Stages.Take(stage).SelectMany(s => s.Rooms);
    public IEnumerable<Opening> OpeningsAt(int stage) => Stages.Take(stage).SelectMany(s => s.Openings);
    public IEnumerable<Fixture> FixturesAt(int stage) => Stages.Take(stage).SelectMany(s => s.Fixtures);
    public IEnumerable<(float X, float Z, string Zone)> LampsAt(int stage) =>
        Stages.Take(stage).SelectMany(s => s.Lamps).Select(l => (l[0].GetSingle(), l[1].GetSingle(), l[2].GetString()!));
}
