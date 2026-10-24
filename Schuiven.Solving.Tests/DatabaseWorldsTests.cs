using System.Text.Json;
using System.Text.Json.Serialization;
using Schuiven.Game.Model;
using Schuiven.Game.Worlds;

namespace Schuiven.Solving.Tests;

// Every world from the MongoDB database must be solved, and the solution must win on the real game.
// The worlds come from a JSON export of the "worlds" collection, so the tests run without internet.
public class DatabaseWorldsTests
{
    private static readonly SolverLimits Limits = new(5_000_000, TimeSpan.FromSeconds(60));

    // One document of the export: "_id" holds the name of the world
    private sealed record DatabaseWorld(
        [property: JsonPropertyName("_id")] string Name,
        [property: JsonPropertyName("order")] int Order,
        [property: JsonPropertyName("length")] int Length,
        [property: JsonPropertyName("width")] int Width,
        [property: JsonPropertyName("map")] string Map);

    private static IReadOnlyList<WorldDefinition> LoadWorlds()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "TestData", "database-worlds.json");
        var worlds = JsonSerializer.Deserialize<List<DatabaseWorld>>(File.ReadAllText(path)) ?? [];

        return worlds
            .OrderBy(w => w.Order)
            .Select(w => new WorldDefinition(w.Name, w.Order, w.Length, w.Width, w.Map))
            .ToList();
    }

    // One test case per world, so Test Explorer shows exactly which world fails
    public static TheoryData<string> WorldNames()
    {
        var data = new TheoryData<string>();
        foreach (var world in LoadWorlds())
            data.Add(world.Name);
        return data;
    }

    [Fact]
    public void Export_ContainsWorlds()
    {
        Assert.NotEmpty(LoadWorlds());
    }

    [Theory]
    [MemberData(nameof(WorldNames))]
    public void Bfs_SolvesDatabaseWorld(string name)
    {
        var definition = LoadWorlds().Single(w => w.Name == name);
        var world = WorldParser.Parse(definition);

        var result = new BfsSolver().Solve(world, Limits);

        Assert.Equal(SolverOutcome.Solved, result.Outcome);
        foreach (var move in result.Moves)
            Assert.NotEqual(MoveResult.Blocked, world.TryMove(move));
        Assert.True(world.IsWon);
    }
}