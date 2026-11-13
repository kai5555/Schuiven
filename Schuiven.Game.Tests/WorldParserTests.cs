using Schuiven.Game.Model;
using Schuiven.Game.Worlds;

namespace Schuiven.Game.Tests;

public class WorldParserTests
{
    [Fact]
    public void Parse_UsesLengthAsColumnsAndWidthAsRows()
    {
        var definition = new WorldDefinition("Test", 1, Length: 16, Width: 9, Map: "P");

        var world = WorldParser.Parse(definition);

        Assert.Equal(16, world.Columns);
        Assert.Equal(9, world.Rows);
    }

    [Fact]
    public void Parse_ReadsPlayerWallsAndBoxes()
    {
        var world = TestWorlds.FromRows(
            "P.#",
            ".B.");

        Assert.Equal(new Position(0, 0), world.Player);
        Assert.True(world.IsWall(new Position(0, 2)));
        Assert.True(world.HasBox(new Position(1, 1)));
        Assert.False(world.IsWall(new Position(0, 1)));
        Assert.False(world.HasBox(new Position(0, 1)));
    }

    [Fact]
    public void Parse_IgnoresTrailingNewline()
    {
        var definition = new WorldDefinition("Test", 1, Length: 3, Width: 2, Map: "P..\n..#\n");

        var world = WorldParser.Parse(definition);

        Assert.Equal(2, world.Rows);
        Assert.True(world.IsWall(new Position(1, 2)));
    }

    [Fact]
    public void Parse_HandlesWindowsLineEndings()
    {
        var definition = new WorldDefinition("Test", 1, Length: 3, Width: 2, Map: "P..\r\n..#");

        var world = WorldParser.Parse(definition);

        Assert.True(world.IsWall(new Position(1, 2)));
    }

    [Fact]
    public void Parse_TreatsMissingRowsAsEmpty()
    {
        // Like "Twee muren": width says 3 rows, but the map only has 2
        var definition = new WorldDefinition("Test", 1, Length: 3, Width: 3, Map: "P.#\n..#");

        var world = WorldParser.Parse(definition);

        Assert.Equal(3, world.Rows);
        Assert.False(world.IsWall(new Position(2, 2)));
    }

    [Fact]
    public void Parse_UsesPlayerPositionFromMap()
    {
        // Like "Omweg": P is not in the top-left corner
        var world = TestWorlds.FromRows(
            "...",
            "P..");

        Assert.Equal(new Position(1, 0), world.Player);
    }

    [Fact]
    public void Parse_WithoutPlayer_StartsTopLeft()
    {
        var world = TestWorlds.FromRows(
            "...",
            "..#");

        Assert.Equal(new Position(0, 0), world.Player);
    }
}