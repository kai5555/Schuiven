using Schuiven.Game.Model;

namespace Schuiven.Game.Tests;

public class WorldMovementTests
{
    [Theory]
    [InlineData(Direction.Up, 0, 1)]
    [InlineData(Direction.Down, 2, 1)]
    [InlineData(Direction.Left, 1, 0)]
    [InlineData(Direction.Right, 1, 2)]
    public void TryMove_ToEmptyCell_MovesPlayer(Direction direction, int expectedRow, int expectedColumn)
    {
        var world = TestWorlds.FromRows(
            "....",
            ".P..",
            "....");

        var result = world.TryMove(direction);

        Assert.Equal(MoveResult.Moved, result);
        Assert.Equal(new Position(expectedRow, expectedColumn), world.Player);
    }

    [Fact]
    public void TryMove_IntoWall_IsBlocked()
    {
        var world = TestWorlds.FromRows("P#..");

        var result = world.TryMove(Direction.Right);

        Assert.Equal(MoveResult.Blocked, result);
        Assert.Equal(new Position(0, 0), world.Player);
    }

    [Theory]
    [InlineData(Direction.Up)]
    [InlineData(Direction.Left)]
    public void TryMove_OffTheGrid_IsBlocked(Direction direction)
    {
        var world = TestWorlds.FromRows(
            "P...",
            "....");

        var result = world.TryMove(direction);

        Assert.Equal(MoveResult.Blocked, result);
        Assert.Equal(new Position(0, 0), world.Player);
    }

    [Fact]
    public void TryMove_IntoBox_PushesBoxOneCell()
    {
        var world = TestWorlds.FromRows("PB..");

        var result = world.TryMove(Direction.Right);

        Assert.Equal(MoveResult.PushedBox, result);
        Assert.Equal(new Position(0, 1), world.Player);
        Assert.True(world.HasBox(new Position(0, 2)));
        Assert.False(world.HasBox(new Position(0, 1)));
    }

    [Fact]
    public void TryMove_PushBoxIntoWall_IsBlocked()
    {
        var world = TestWorlds.FromRows("PB#.");

        var result = world.TryMove(Direction.Right);

        Assert.Equal(MoveResult.Blocked, result);
        Assert.Equal(new Position(0, 0), world.Player);
        Assert.True(world.HasBox(new Position(0, 1)));
    }

    [Fact]
    public void TryMove_PushBoxOffTheGrid_IsBlocked()
    {
        var world = TestWorlds.FromRows(
            "B...",
            "P...");

        var result = world.TryMove(Direction.Up);

        Assert.Equal(MoveResult.Blocked, result);
        Assert.Equal(new Position(1, 0), world.Player);
        Assert.True(world.HasBox(new Position(0, 0)));
    }

    [Fact]
    public void TryMove_PushTwoBoxesAtOnce_IsBlocked()
    {
        var world = TestWorlds.FromRows("PBB..");

        var result = world.TryMove(Direction.Right);

        Assert.Equal(MoveResult.Blocked, result);
        Assert.Equal(new Position(0, 0), world.Player);
        Assert.True(world.HasBox(new Position(0, 1)));
        Assert.True(world.HasBox(new Position(0, 2)));
    }

    [Fact]
    public void TryMove_AwayFromBox_DoesNotPullIt()
    {
        var world = TestWorlds.FromRows(".PB..");

        var result = world.TryMove(Direction.Left);

        Assert.Equal(MoveResult.Moved, result);
        Assert.Equal(new Position(0, 0), world.Player);
        Assert.True(world.HasBox(new Position(0, 2)));
    }

    [Fact]
    public void TryMove_PushingABox_KeepsItsNumber()
    {
        var world = TestWorlds.FromRows("PB.B..");

        world.TryMove(Direction.Right);

        Assert.Equal(new Position(0, 2), world.Boxes[0]); // the pushed box, one cell further
        Assert.Equal(new Position(0, 3), world.Boxes[1]); // the other box, untouched
    }
}