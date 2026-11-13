using Schuiven.Game.Model;

namespace Schuiven.Game.Tests;

public class WinConditionTests
{
    [Fact]
    public void NewWorld_IsNotWon()
    {
        var world = TestWorlds.FromRows("P...");

        Assert.False(world.IsWon);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void ReachingRightmostColumn_WinsOnAnyRow(int startRow)
    {
        var rows = new[] { "...", "...", "..." };
        rows[startRow] = "P..";
        var world = TestWorlds.FromRows(rows);

        world.TryMove(Direction.Right);
        Assert.False(world.IsWon);

        world.TryMove(Direction.Right);
        Assert.True(world.IsWon);
    }

    [Fact]
    public void AfterWinning_MovesAreBlocked()
    {
        var world = TestWorlds.FromRows("P.");
        world.TryMove(Direction.Right);

        var result = world.TryMove(Direction.Left);

        Assert.Equal(MoveResult.Blocked, result);
        Assert.Equal(new Position(0, 1), world.Player);
    }
}