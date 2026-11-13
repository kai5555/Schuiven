namespace Schuiven.Solving;

// The chosen bound: stop after this many states or this much time, whichever comes first
public sealed record SolverLimits(int MaxStates, TimeSpan MaxTime)
{
    public static SolverLimits Default { get; } = new(1_000_000, TimeSpan.FromSeconds(10));
}