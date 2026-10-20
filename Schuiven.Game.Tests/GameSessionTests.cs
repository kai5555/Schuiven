using Schuiven.Game.Model;
using Schuiven.Game.Worlds;

namespace Schuiven.Game.Tests;

public class GameSessionTests
{
    // Two tiny worlds of 2 columns: one step right wins
    private static GameSession TwoWorlds() => new(new[]
    {
        new WorldDefinition("Eerste", 1, Length: 2, Width: 1, Map: "P."),
        new WorldDefinition("Tweede", 2, Length: 2, Width: 1, Map: "P."),
    });

    [Fact]
    public void NewSession_StartsInFirstWorld()
    {
        var session = TwoWorlds();

        Assert.Equal(0, session.LevelIndex);
        Assert.Equal(2, session.LevelCount);
        Assert.Equal("Eerste", session.CurrentWorld.Name);
    }

    [Fact]
    public void Constructor_WithoutWorlds_Throws()
    {
        Assert.Throws<ArgumentException>(() => new GameSession(Array.Empty<WorldDefinition>()));
    }

    [Fact]
    public void CanGoToNextWorld_OnlyAfterWinning()
    {
        var session = TwoWorlds();
        Assert.False(session.CanGoToNextWorld);

        session.Move(Direction.Right);

        Assert.True(session.CanGoToNextWorld);
    }

    [Fact]
    public void GoToNextWorld_BeforeWinning_Throws()
    {
        var session = TwoWorlds();

        Assert.Throws<InvalidOperationException>(() => session.GoToNextWorld());
    }

    [Fact]
    public void GoToNextWorld_LoadsNextWorldFromItsStart()
    {
        var session = TwoWorlds();
        session.Move(Direction.Right);

        session.GoToNextWorld();

        Assert.Equal(1, session.LevelIndex);
        Assert.Equal("Tweede", session.CurrentWorld.Name);
        Assert.False(session.CurrentWorld.IsWon);
        Assert.Equal(new Position(0, 0), session.CurrentWorld.Player);
    }

    [Fact]
    public void WinningLastWorld_FinishesSession()
    {
        var session = TwoWorlds();
        session.Move(Direction.Right);
        session.GoToNextWorld();

        session.Move(Direction.Right);

        Assert.True(session.IsFinished);
        Assert.False(session.CanGoToNextWorld);
    }

    [Fact]
    public void Restart_StaysInCurrentWorld()
    {
        var session = TwoWorlds();
        session.Move(Direction.Right);
        session.GoToNextWorld();
        session.Move(Direction.Right);

        session.Restart();

        Assert.Equal(1, session.LevelIndex);
        Assert.False(session.CurrentWorld.IsWon);
    }

    [Fact]
    public void GoToWorld_LoadsChosenWorldWithoutWinning()
    {
        var session = TwoWorlds();

        session.GoToWorld(1);

        Assert.Equal(1, session.LevelIndex);
        Assert.Equal("Tweede", session.CurrentWorld.Name);
        Assert.Equal(new Position(0, 0), session.CurrentWorld.Player);
    }

    [Fact]
    public void GoToWorld_ChosenWorldStartsFresh()
    {
        var session = TwoWorlds();
        session.Move(Direction.Right); // win the first world

        session.GoToWorld(0);

        Assert.False(session.CurrentWorld.IsWon);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    public void GoToWorld_OutsideTheList_Throws(int index)
    {
        var session = TwoWorlds();

        Assert.Throws<ArgumentOutOfRangeException>(() => session.GoToWorld(index));
    }
}