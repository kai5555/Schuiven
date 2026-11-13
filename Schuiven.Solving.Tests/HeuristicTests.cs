using Schuiven.Solving.Heuristics;

namespace Schuiven.Solving.Tests;

public class HeuristicTests
{
    [Fact]
    public void ColumnDistance_CountsColumnsToGoal()
    {
        var grid = new SolverGrid(TestWorlds.FromRows("P#.."));

        Assert.Equal(3, new ColumnDistanceHeuristic().For(grid)(grid.Start));
    }

    [Fact]
    public void WallDistance_WalksAroundWalls()
    {
        // The wall forces a detour: down, right, right = 3, while only 2 columns remain
        var grid = new SolverGrid(TestWorlds.FromRows(
            "P#.",
            "..."));

        Assert.Equal(3, new WallDistanceHeuristic().For(grid)(grid.Start));
    }

    [Fact]
    public void WallDistance_IgnoresBoxes()
    {
        // A box is not a wall: the estimate is the straight walk, so it never overestimates
        var grid = new SolverGrid(TestWorlds.FromRows("PB.."));

        Assert.Equal(3, new WallDistanceHeuristic().For(grid)(grid.Start));
    }

    [Fact]
    public void WallDistance_WalledOffGoal_IsUnreachable()
    {
        var grid = new SolverGrid(TestWorlds.FromRows("P#."));

        Assert.Equal(WallDistanceHeuristic.Unreachable, new WallDistanceHeuristic().For(grid)(grid.Start));
    }
}