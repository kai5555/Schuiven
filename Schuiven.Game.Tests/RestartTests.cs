using Schuiven.Game.Model;

namespace Schuiven.Game.Tests;

public class RestartTests
{
    [Fact]
    public void Restart_RestoresPlayerAndBoxes()
    {
        var world = TestWorlds.FromRows(
            "PB...",
            ".....");
        world.TryMove(Direction.Right); // pushes the box
        world.TryMove(Direction.Down);

        world.Restart();

        Assert.Equal(new Position(0, 0), world.Player);
        Assert.True(world.HasBox(new Position(0, 1)));
        Assert.False(world.HasBox(new Position(0, 2)));
    }

    [Fact]
    public void Restart_AfterWinning_AllowsPlayingAgain()
    {
        var world = TestWorlds.FromRows("P.");
        world.TryMove(Direction.Right);

        world.Restart();

        Assert.False(world.IsWon);
        Assert.Equal(MoveResult.Moved, world.TryMove(Direction.Right));
    }
}