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
    TimeSpan Elapsed)
{
    public bool IsSolved => Outcome == SolverOutcome.Solved;
}