namespace Schuiven.Generation.Tests;

public class NeighbourhoodTests
{
    [Fact]
    public void ChangeOneCell_ChangesExactlyOneCell_NeverThePlayerCell()
    {
        var random = new Random(42); // fixed seed: the test does the same every run
        var neighbourhood = new ChangeOneCellNeighbourhood();
        var candidate = Candidate.Random(9, 16, 0.2, 0.1, random);

        for (int i = 0; i < 1000; i++)
        {
            var neighbour = neighbourhood.RandomNeighbour(candidate, random);

            var changed = Enumerable.Range(0, candidate.CellCount)
                                    .Where(c => candidate[c] != neighbour[c])
                                    .ToList();
            Assert.Single(changed);
            Assert.NotEqual(Candidate.PlayerCell, changed[0]);

            candidate = neighbour;
        }
    }
}