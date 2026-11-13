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

        // Bytes allocated on this thread so far; the difference at the end is what the search used.
        // Per thread, so other searches running at the same time (parallel tests, generators) do not count.
        long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var stopwatch = Stopwatch.StartNew();
        var grid = new SolverGrid(world);
        var start = grid.Start;

        // Visited set and path at once: for every reached state, where we came from and with which move
        var cameFrom = new Dictionary<SolverState, (SolverState Previous, Direction Move)>
        {
            [start] = (start, default)
        };
        var frontier = new Queue<SolverState>();
        frontier.Enqueue(start);
        int explored = 0;

        // Every exit builds its result the same way, with the measurements filled in
        SolverResult Result(SolverOutcome outcome, IReadOnlyList<Direction> moves) =>
            new(outcome, moves, explored, stopwatch.Elapsed, cameFrom.Count,
                GC.GetAllocatedBytesForCurrentThread() - allocatedBefore);

        if (grid.IsGoal(start))
            return Result(SolverOutcome.Solved, []);

        while (frontier.Count > 0)
        {
            if (cancellationToken.IsCancellationRequested)
                return Result(SolverOutcome.Cancelled, []);
            if (explored >= limits.MaxStates || stopwatch.Elapsed > limits.MaxTime)
                return Result(SolverOutcome.LimitReached, []);

            var state = frontier.Dequeue();
            explored++;

            foreach (var direction in Directions)
            {
                // TryAdd fails when the state was already reached: then we skip it
                if (!grid.TryMove(state, direction, out var next) || !cameFrom.TryAdd(next, (state, direction)))
                    continue;

                if (grid.IsGoal(next))
                    return Result(SolverOutcome.Solved, BuildPath(cameFrom, start, next));

                frontier.Enqueue(next);
            }
        }

        // The frontier is empty: every reachable state was tried without reaching the right column
        return Result(SolverOutcome.NoSolution, []);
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