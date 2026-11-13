using Schuiven.Game.Model;

namespace Schuiven.Solving.Tests;

public class SolverGridTests
{
    [Fact]
    public void Start_ReadsPlayerAndBoxesFromWorld()
    {
        var grid = new SolverGrid(TestWorlds.FromRows(
            ".P",
            "B."));

        Assert.Equal(1, grid.Start.Player);    // row 0, column 1
        Assert.True(grid.Start.HasBox(2));     // row 1, column 0 = 1 * 2 + 0
        Assert.False(grid.Start.HasBox(0));
    }

    // The solver must follow exactly the same rules as the game:
    // the same move is allowed or refused, and gives the same player and boxes
    [Theory]
    [InlineData("P...", Direction.Right)] // walk
    [InlineData("P#..", Direction.Right)] // wall
    [InlineData("P...", Direction.Up)]    // off the grid
    [InlineData("PB..", Direction.Right)] // push one box
    [InlineData("PB#.", Direction.Right)] // box into a wall
    [InlineData("PBB.", Direction.Right)] // two boxes at once
    [InlineData(".PB.", Direction.Left)]  // walking away never pulls
    [InlineData("..PB", Direction.Right)] // box off the grid
    public void TryMove_GivesSameResultAsWorld(string map, Direction direction)
    {
        var world = TestWorlds.FromRows(map);
        var grid = new SolverGrid(world);

        bool moved = grid.TryMove(grid.Start, direction, out var next);
        var result = world.TryMove(direction);

        Assert.Equal(result != MoveResult.Blocked, moved);
        if (moved)
            Assert.Equal(new SolverGrid(world).Start, next); // the world after its move, read as a state
    }

    [Fact]
    public void Constructor_WorldTooLarge_Throws()
    {
        var rows = Enumerable.Repeat(new string('.', 20), 10).ToArray(); // 200 cells > 192
        rows[0] = "P" + new string('.', 19);

        Assert.Throws<ArgumentException>(() => new SolverGrid(TestWorlds.FromRows(rows)));
    }
}