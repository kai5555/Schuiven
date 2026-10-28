namespace Schuiven.Solving.Heuristics;

// Columns still to go. A move changes the column by at most 1, so this never overestimates.
public sealed class ColumnDistanceHeuristic : IHeuristic
{
    public string Name => "kolommen tot het doel";

    public Func<SolverState, int> For(SolverGrid grid) =>
        state => grid.Columns - 1 - state.Player % grid.Columns;
}