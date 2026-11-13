using Schuiven.Game.Worlds;

namespace Schuiven.Game.Tests;

public class WorldDefinitionTests
{
    [Theory]
    [InlineData("P.B\n..#", 3, 2)]       // line breaks between rows, like worlds.json
    [InlineData("P.B\r\n..#", 3, 2)]     // Windows line breaks
    [InlineData("P..B", 4, 1)]           // a single row
    public void IsValid_AcceptsAMapThatFitsItsSize(string map, int length, int width)
    {
        Assert.True(new WorldDefinition("Test", 1, length, width, map).IsValid());
    }

    [Theory]
    [InlineData("P.B\n..#", 3, 3)]       // too few rows
    [InlineData("P.B\n..", 3, 2)]        // a row too short
    [InlineData("P.B..#", 3, 2)]         // no line breaks: right total, wrong rows
    [InlineData("", 3, 2)]               // empty map
    public void IsValid_RejectsAMapThatDoesNotFit(string map, int length, int width)
    {
        Assert.False(new WorldDefinition("Test", 1, length, width, map).IsValid());
    }

    [Fact]
    public void IsValid_RejectsAMissingMap()
    {
        // What System.Text.Json produces for an object without a "map" key
        Assert.False(new WorldDefinition("Test", 1, 3, 2, null!).IsValid());
    }
}