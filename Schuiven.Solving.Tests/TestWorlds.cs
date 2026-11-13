using Schuiven.Game.Model;
using Schuiven.Game.Worlds;

namespace Schuiven.Solving.Tests;

internal static class TestWorlds
{
    // Builds a world from rows of map text, e.g. FromRows("P.B.", "..#.")
    public static World FromRows(params string[] rows) =>
        WorldParser.Parse(new WorldDefinition(
            Name: "Test",
            Order: 1,
            Length: rows[0].Length,
            Width: rows.Length,
            Map: string.Join("\n", rows)));
}