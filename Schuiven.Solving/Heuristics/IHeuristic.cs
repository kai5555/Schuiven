namespace Schuiven.Solving.Heuristics;

// An estimate of the moves still needed. It must never overestimate, so A* stays optimal.
public interface IHeuristic
{
    string Name { get; }

    // Prepares the estimate for one world; called once at the start of each search
    Func<SolverState, int> For(SolverGrid grid);
}