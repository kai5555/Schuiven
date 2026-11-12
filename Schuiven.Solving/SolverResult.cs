using Schuiven.Game.Model;

namespace Schuiven.Solving;

public enum SolverOutcome
{
    Solved,
    NoSolution,    // every reachable state was tried: this world cannot be solved
    LimitReached,  // stopped at the state or time limit: unknown whether a solution exists
    Cancelled
}

public sealed record SolverResult(
    SolverOutcome Outcome,
    IReadOnlyList<Direction> Moves,
    int ExploredStates,
    TimeSpan Elapsed,
    int StoredStates,      // states kept in memory at the end (visited + still in the frontier)
    long AllocatedBytes)   // memory allocated by this search, measured on the solving thread
{
    public bool IsSolved => Outcome == SolverOutcome.Solved;
    public double AllocatedMegabytes => AllocatedBytes / (1024.0 * 1024.0);
}