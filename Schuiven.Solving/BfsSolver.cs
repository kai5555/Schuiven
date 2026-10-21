using System.Diagnostics;
using Schuiven.Game.Model;

namespace Schuiven.Solving;

// Breadth-first search over the state graph. Every move costs 1,
// so the first goal state found has the fewest possible moves.
public sealed class BfsSolver : ISolver
{
    private static readonly Direction[] Directions =
        { Direction.Up, Direction.Down, Direction.Left, Direction.Right };

    public string Name => "BFS";

    public SolverResult Solve(World world, SolverLimits limits, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(limits);

        var stopwatch = Stopwatch.StartNew();
        var grid = new SolverGrid(world);
        var start = grid.Start;

        if (grid.IsGoal(start))
            return new SolverResult(SolverOutcome.Solved, [], 0, stopwatch.Elapsed);

        // Visited set and path at once: for every reached state, where we came from and with which move
        var cameFrom = new Dictionary<SolverState, (SolverState Previous, Direction Move)>
        {
            [start] = (start, default)
        };
        var frontier = new Queue<SolverState>();
        frontier.Enqueue(start);
        int explored = 0;

        while (frontier.Count > 0)
        {
            if (cancellationToken.IsCancellationRequested)
                return new SolverResult(SolverOutcome.Cancelled, [], explored, stopwatch.Elapsed);
            if (explored >= limits.MaxStates || stopwatch.Elapsed > limits.MaxTime)
                return new SolverResult(SolverOutcome.LimitReached, [], explored, stopwatch.Elapsed);

            var state = frontier.Dequeue();
            explored++;

            foreach (var direction in Directions)
            {
                // TryAdd fails when the state was already reached: then we skip it
                if (!grid.TryMove(state, direction, out var next) || !cameFrom.TryAdd(next, (state, direction)))
                    continue;

                if (grid.IsGoal(next))
                    return new SolverResult(SolverOutcome.Solved, BuildPath(cameFrom, start, next), explored, stopwatch.Elapsed);

                frontier.Enqueue(next);
            }
        }

        // The frontier is empty: every reachable state was tried without reaching the right column
        return new SolverResult(SolverOutcome.NoSolution, [], explored, stopwatch.Elapsed);
    }

    // Walk back from the goal to the start, then reverse
    private static List<Direction> BuildPath(
        Dictionary<SolverState, (SolverState Previous, Direction Move)> cameFrom,
        SolverState start, SolverState goal)
    {
        var moves = new List<Direction>();
        var current = goal;
        while (current != start)
        {
            var (previous, move) = cameFrom[current];
            moves.Add(move);
            current = previous;
        }
        moves.Reverse();
        return moves;
    }
}