using Schuiven.Game.Model;

namespace Schuiven.Game.Tests;

public class PositionTests
{
    [Theory]
    [InlineData(Direction.Up, 1, 2)]
    [InlineData(Direction.Down, 3, 2)]
    [InlineData(Direction.Left, 2, 1)]
    [InlineData(Direction.Right, 2, 3)]
    public void Step_MovesOneCellInDirection(Direction direction, int expectedRow, int expectedColumn)
    {
        var start = new Position(2, 2);

        var result = start.Step(direction);

        Assert.Equal(new Position(expectedRow, expectedColumn), result);
    }
}