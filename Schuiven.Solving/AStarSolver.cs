using System.Diagnostics;
using Schuiven.Game.Model;
using Schuiven.Solving.Heuristics;

namespace Schuiven.Solving;

// A* over the state graph. Every move still costs 1, but the frontier is ordered by
// f = g + h: the moves so far plus an estimate h of the moves still needed (the heuristic).
// As long as h never overestimates, the first goal taken from the frontier is a shortest solution.
public sealed class AStarSolver : ISolver
{
    private static readonly Direction[] Directions =
        { Direction.Up, Direction.Down, Direction.Left, Direction.Right };

    private readonly IHeuristic _heuristic;

    public AStarSolver(IHeuristic heuristic) => _heuristic = heuristic;

    public string Name => $"A* ({_heuristic.Name})";

    public SolverResult Solve(World world, SolverLimits limits, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(limits);

        long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var stopwatch = Stopwatch.StartNew();
        var grid = new SolverGrid(world);
        var start = grid.Start;
        var heuristic = _heuristic.For(grid);

        // Per reached state: the cheapest known number of moves, where it came from and with which move
        var best = new Dictionary<SolverState, (int Cost, SolverState Previous, Direction Move)>
        {
            [start] = (0, start, default)
        };
        var expanded = new HashSet<SolverState>();

        // Lowest f first; on equal f the state with more moves first (it is closer to the goal)
        var frontier = new PriorityQueue<SolverState, (int F, int NegativeG)>();
        frontier.Enqueue(start, (heuristic(start), 0));
        int explored = 0;

        SolverResult Result(SolverOutcome outcome, IReadOnlyList<Direction> moves) =>
            new(outcome, moves, explored, stopwatch.Elapsed, best.Count,
                GC.GetAllocatedBytesForCurrentThread() - allocatedBefore);

        while (frontier.TryDequeue(out var state, out _))
        {
            // A state can be in the queue more than once; only its cheapest copy is expanded
            if (!expanded.Add(state))
                continue;

            if (cancellationToken.IsCancellationRequested)
                return Result(SolverOutcome.Cancelled, []);
            if (explored >= limits.MaxStates || stopwatch.Elapsed > limits.MaxTime)
                return Result(SolverOutcome.LimitReached, []);

            explored++;

            // Goal test when taken from the frontier, not when found: only then is it certainly the cheapest
            if (grid.IsGoal(state))
                return Result(SolverOutcome.Solved, BuildPath(best, start, state));

            int cost = best[state].Cost + 1;
            foreach (var direction in Directions)
            {
                if (!grid.TryMove(state, direction, out var next) || expanded.Contains(next))
                    continue;

                // Already reached with as few moves: this way is not better
                if (best.TryGetValue(next, out var known) && known.Cost <= cost)
                    continue;

                best[next] = (cost, state, direction);
                frontier.Enqueue(next, (cost + heuristic(next), -cost));
            }
        }

        return Result(SolverOutcome.NoSolution, []);
    }

    private static List<Direction> BuildPath(
        Dictionary<SolverState, (int Cost, SolverState Previous, Direction Move)> best,
        SolverState start, SolverState goal)
    {
        var moves = new List<Direction>();
        var current = goal;
        while (current != start)
        {
            var (_, previous, move) = best[current];
            moves.Add(move);
            current = previous;
        }
        moves.Reverse();
        return moves;
    }
}