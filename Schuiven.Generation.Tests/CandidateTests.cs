namespace Schuiven.Generation.Tests;

public class CandidateTests
{
    [Fact]
    public void ToDefinition_WritesMapWithPlayerTopLeft()
    {
        var candidate = Candidate.Parse(
            ".B#",
            "...");

        var definition = candidate.ToDefinition("Test");

        Assert.Equal("PB#\n...", definition.Map);
        Assert.Equal(3, definition.Length);
        Assert.Equal(2, definition.Width);
    }

    [Fact]
    public void With_ReturnsChangedCopy_OriginalUnchanged()
    {
        var original = Candidate.Parse("....");

        var changed = original.With(2, Cell.Wall);

        Assert.Equal(Cell.Wall, changed[2]);
        Assert.Equal(Cell.Empty, original[2]);
    }

    [Fact]
    public void With_PlayerCell_Throws()
    {
        var candidate = Candidate.Parse("....");

        Assert.Throws<ArgumentException>(() => candidate.With(Candidate.PlayerCell, Cell.Wall));
    }

    [Fact]
    public void Random_HasRightSizeAndEmptyPlayerCell()
    {
        var candidate = Candidate.Random(9, 16, wallChance: 0.5, boxChance: 0.5, new Random(1));

        Assert.Equal(144, candidate.CellCount);
        Assert.Equal(Cell.Empty, candidate[Candidate.PlayerCell]);
    }
}