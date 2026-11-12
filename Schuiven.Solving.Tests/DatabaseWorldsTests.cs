using Schuiven.Game.Model;
using Schuiven.Game.Worlds;
using Schuiven.Solving.Heuristics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Xunit.Abstractions;

namespace Schuiven.Solving.Tests;

// Every world from the MongoDB database must be solved, and the solution must win on the real game.
// The worlds come from a JSON export of the "worlds" collection, so the tests run without internet.
public class DatabaseWorldsTests
{
    private static readonly SolverLimits Limits = new(5_000_000, TimeSpan.FromSeconds(60));

    // Worlds in the database that are meant to be unsolvable: every solver must prove it
    private static readonly string[] UnsolvableWorlds = { "Onoplosbaar" };

    // One document of the export: "_id" holds the name of the world
    private sealed record DatabaseWorld(
        [property: JsonPropertyName("_id")] string Name,
        [property: JsonPropertyName("order")] int Order,
        [property: JsonPropertyName("length")] int Length,
        [property: JsonPropertyName("width")] int Width,
        [property: JsonPropertyName("map")] string Map);
    private readonly ITestOutputHelper _output;

    // xUnit passes this in; whatever is written to it appears under the test in Test Explorer
    public DatabaseWorldsTests(ITestOutputHelper output) => _output = output;
    private static IReadOnlyList<WorldDefinition> LoadWorlds()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "TestData", "database-worlds.json");
        var worlds = JsonSerializer.Deserialize<List<DatabaseWorld>>(File.ReadAllText(path)) ?? [];

        return worlds
            .OrderBy(w => w.Order)
            .Select(w => new WorldDefinition(w.Name, w.Order, w.Length, w.Width, w.Map))
            .ToList();
    }

    // One test case per solvable world, so Test Explorer shows exactly which world fails
    public static TheoryData<string> WorldNames()
    {
        var data = new TheoryData<string>();
        foreach (var world in LoadWorlds())
            if (!UnsolvableWorlds.Contains(world.Name))
                data.Add(world.Name);
        return data;
    }

    public static TheoryData<string> UnsolvableWorldNames()
    {
        var data = new TheoryData<string>();
        foreach (var name in UnsolvableWorlds)
            data.Add(name);
        return data;
    }

    [Fact]
    public void Export_ContainsWorlds()
    {
        Assert.NotEmpty(LoadWorlds());
    }

    // Guards against a typo in UnsolvableWorlds or a world that disappeared from the database
    [Fact]
    public void Export_ContainsTheUnsolvableWorlds()
    {
        foreach (var name in UnsolvableWorlds)
            Assert.Contains(LoadWorlds(), w => w.Name == name);
    }

    // The solver must not only solve worlds, but also recognise one that cannot be solved
    [Theory]
    [MemberData(nameof(UnsolvableWorldNames))]
    public void AllSolvers_RecogniseUnsolvableDatabaseWorld(string name)
    {
        var definition = LoadWorlds().Single(w => w.Name == name);
        var solvers = new ISolver[]
        {
            new BfsSolver(),
            new AStarSolver(new ColumnDistanceHeuristic()),
            new AStarSolver(new WallDistanceHeuristic())
        };

        foreach (var solver in solvers)
        {
            var result = solver.Solve(WorldParser.Parse(definition), Limits);
            _output.WriteLine($"{name} | {solver.Name}: {result.Outcome}, " +
                              $"{result.ExploredStates:N0} toestanden, {result.Elapsed.TotalMilliseconds:N1} ms");

            Assert.Equal(SolverOutcome.NoSolution, result.Outcome);
            Assert.Empty(result.Moves);
        }
    }

    [Theory]
    [MemberData(nameof(WorldNames))]
    public void Bfs_SolvesDatabaseWorld(string name)
    {
        var definition = LoadWorlds().Single(w => w.Name == name);
        var world = WorldParser.Parse(definition);

        var result = new BfsSolver().Solve(world, Limits);
        _output.WriteLine($"{name}: {result.Outcome}, {result.Moves.Count} zetten, " +
                  $"{result.ExploredStates:N0} toestanden, {result.Elapsed.TotalMilliseconds:N1} ms");

        Assert.Equal(SolverOutcome.Solved, result.Outcome);
        foreach (var move in result.Moves)
            Assert.NotEqual(MoveResult.Blocked, world.TryMove(move));
        Assert.True(world.IsWon);
    }

    // Both A* variants must find a solution exactly as short as BFS: their heuristics never overestimate
    [Theory]
    [MemberData(nameof(WorldNames))]
    public void AStar_FindsAsShortASolutionAsBfs(string name)
    {
        var definition = LoadWorlds().Single(w => w.Name == name);
        var bfs = new BfsSolver().Solve(WorldParser.Parse(definition), Limits);
        _output.WriteLine($"{name}: {bfs.Moves.Count} zetten");
        _output.WriteLine($"    BFS: {bfs.ExploredStates:N0} bekeken, {bfs.StoredStates:N0} bewaard, " +
                          $"{bfs.AllocatedMegabytes:N1} MB, {bfs.Elapsed.TotalMilliseconds:N1} ms");

        var variants = new ISolver[]
        {
            new AStarSolver(new ColumnDistanceHeuristic()),
            new AStarSolver(new WallDistanceHeuristic())
        };

        foreach (var solver in variants)
        {
            var world = WorldParser.Parse(definition);
            var result = solver.Solve(world, Limits);
            _output.WriteLine($"    {solver.Name}: {result.ExploredStates:N0} bekeken, {result.StoredStates:N0} bewaard, " +
                  $"{result.AllocatedMegabytes:N1} MB, {result.Elapsed.TotalMilliseconds:N1} ms");

            Assert.Equal(SolverOutcome.Solved, result.Outcome);
            Assert.Equal(bfs.Moves.Count, result.Moves.Count);
            foreach (var move in result.Moves)
                Assert.NotEqual(MoveResult.Blocked, world.TryMove(move));
            Assert.True(world.IsWon);
        }
    }
}