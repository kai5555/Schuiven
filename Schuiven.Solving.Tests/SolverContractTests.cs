using Schuiven.Game.Model;
using Schuiven.Solving.Heuristics;

namespace Schuiven.Solving.Tests;

// The cases every solver must pass; each subclass below runs them for one solver
public abstract class SolverContractTests
{
    protected abstract ISolver Solver { get; }

    // Plays the found moves on the real game: none may be refused, and the world must be won
    private static List<MoveResult> ReplayAndAssertWon(World world, IReadOnlyList<Direction> moves)
    {
        var results = new List<MoveResult>();
        foreach (var move in moves)
        {
            var result = world.TryMove(move);
            Assert.NotEqual(MoveResult.Blocked, result);
            results.Add(result);
        }
        Assert.True(world.IsWon);
        return results;
    }

    [Fact]
    public void PlayerAlreadyInGoalColumn_SolvedWithoutMoves()
    {
        var world = TestWorlds.FromRows("P"); // one column: the start is the goal

        var result = Solver.Solve(world, SolverLimits.Default);

        Assert.Equal(SolverOutcome.Solved, result.Outcome);
        Assert.Empty(result.Moves);
    }

    [Fact]
    public void OpenRow_TakesShortestPath()
    {
        var world = TestWorlds.FromRows("P...");

        var result = Solver.Solve(world, SolverLimits.Default);

        Assert.Equal(SolverOutcome.Solved, result.Outcome);
        Assert.Equal(new[] { Direction.Right, Direction.Right, Direction.Right }, result.Moves);
        Assert.True(result.ExploredStates > 0);
        Assert.True(result.Elapsed >= TimeSpan.Zero);
    }

    [Fact]
    public void WallInTheWay_GoesAround()
    {
        var world = TestWorlds.FromRows(
            "P#.",
            "...");

        var result = Solver.Solve(world, SolverLimits.Default);

        Assert.Equal(SolverOutcome.Solved, result.Outcome);
        Assert.Equal(3, result.Moves.Count); // down, right, right
        ReplayAndAssertWon(world, result.Moves);
    }

    [Fact]
    public void BoxInTheWay_IsPushed()
    {
        // The walls below force the player to push the box twice before going around it
        var world = TestWorlds.FromRows(
            "PB..",
            "##..");

        var result = Solver.Solve(world, SolverLimits.Default);

        Assert.Equal(SolverOutcome.Solved, result.Outcome);
        Assert.Equal(4, result.Moves.Count);
        var played = ReplayAndAssertWon(world, result.Moves);
        Assert.Contains(MoveResult.PushedBox, played);
    }

    [Fact]
    public void TwoBoxesInARow_GoesAroundInsteadOfPushingBoth()
    {
        var world = TestWorlds.FromRows(
            "PBB.",
            "....");

        var result = Solver.Solve(world, SolverLimits.Default);

        Assert.Equal(SolverOutcome.Solved, result.Outcome);
        Assert.Equal(4, result.Moves.Count); // down, then three times right
        ReplayAndAssertWon(world, result.Moves);
    }

    [Fact]
    public void WalledOff_HasNoSolution()
    {
        var world = TestWorlds.FromRows("P#.");

        var result = Solver.Solve(world, SolverLimits.Default);

        Assert.Equal(SolverOutcome.NoSolution, result.Outcome);
        Assert.Empty(result.Moves);
    }

    [Fact]
    public void BoxStuckAtTheEdge_HasNoSolution()
    {
        // After one push the box sits in the goal column, and it cannot be pushed off the grid
        var world = TestWorlds.FromRows("PB.");

        var result = Solver.Solve(world, SolverLimits.Default);

        Assert.Equal(SolverOutcome.NoSolution, result.Outcome);
    }

    [Fact]
    public void StateLimitReached_ReportsLimitNotNoSolution()
    {
        var world = TestWorlds.FromRows("P....");
        var limits = new SolverLimits(MaxStates: 1, MaxTime: TimeSpan.FromSeconds(10));

        var result = Solver.Solve(world, limits);

        Assert.Equal(SolverOutcome.LimitReached, result.Outcome);
        Assert.Empty(result.Moves);
    }

    [Fact]
    public void CancelledBeforeStart_ReportsCancelled()
    {
        var world = TestWorlds.FromRows("P...");
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var result = Solver.Solve(world, SolverLimits.Default, cancellation.Token);

        Assert.Equal(SolverOutcome.Cancelled, result.Outcome);
    }

    // Every state that was explored is also stored (visited set), so StoredStates can never be smaller
    [Fact]
    public void Result_ReportsStoredStatesAndMemory()
    {
        var world = TestWorlds.FromRows(
            "P.B.",
            "..#.",
            "....");

        var result = Solver.Solve(world, SolverLimits.Default);

        Assert.Equal(SolverOutcome.Solved, result.Outcome);
        Assert.True(result.StoredStates >= result.ExploredStates);
        Assert.True(result.AllocatedBytes > 0);
    }
}

public class BfsSolverTests : SolverContractTests
{
    protected override ISolver Solver { get; } = new BfsSolver();
}

public class AStarColumnDistanceTests : SolverContractTests
{
    protected override ISolver Solver { get; } = new AStarSolver(new ColumnDistanceHeuristic());
}

public class AStarWallDistanceTests : SolverContractTests
{
    protected override ISolver Solver { get; } = new AStarSolver(new WallDistanceHeuristic());
}