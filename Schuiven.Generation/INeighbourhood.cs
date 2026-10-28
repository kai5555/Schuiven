namespace Schuiven.Generation;

// How to make a small change to a candidate: what counts as a neighbour
public interface INeighbourhood
{
    string Name { get; }
    Candidate RandomNeighbour(Candidate candidate, Random random);
}

// Neighbour = one random cell (never the player's start) becomes one of the two other types
public sealed class ChangeOneCellNeighbourhood : INeighbourhood
{
    public string Name => "één vakje wijzigen";

    public Candidate RandomNeighbour(Candidate candidate, Random random)
    {
        int index = random.Next(1, candidate.CellCount); // 0 is the player's start cell
        var current = candidate[index];
        var other = (Cell)(((int)current + random.Next(1, 3)) % 3); // +1 or +2 modulo 3: always a different type
        return candidate.With(index, other);
    }
}