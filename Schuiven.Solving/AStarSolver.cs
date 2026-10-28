using System.Diagnostics;
using Schuiven.Game.Model;

namespace Schuiven.Solving;

// A* over the state graph. Every move still costs 1, but the frontier is ordered by
// f = g + h: the moves so far plus an estimate of the moves still needed.
// h = the number of columns between the player and the goal column. A move changes the column
// by at most 1, so h never overestimates: the first goal taken from the frontier is a shortest solution.
public sealed class AStarSolver : ISolver
{
    private static readonly Direction[] Directions =
        { Direction.Up, Direction.Down, Direction.Left, Direction.Right };

    public string Name => "A* (afstand tot de doelkolom)";

    public SolverResult Solve(World world, SolverLimits limits, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(limits);

        var stopwatch = Stopwatch.StartNew();
        var grid = new SolverGrid(world);
        var start = grid.Start;

        // Per reached state: the cheapest known number of moves, where it came from and with which move
        var best = new Dictionary<SolverState, (int Cost, SolverState Previous, Direction Move)>
        {
            [start] = (0, start, default)
        };
        var expanded = new HashSet<SolverState>();

        // Lowest f first; on equal f the state with more moves first (it is closer to the goal)
        var frontier = new PriorityQueue<SolverState, (int F, int NegativeG)>();
        frontier.Enqueue(start, (Heuristic(grid, start), 0));
        int explored = 0;

        while (frontier.TryDequeue(out var state, out _))
        {
            // A state can be in the queue more than once; only its cheapest copy is expanded
            if (!expanded.Add(state))
                continue;

            if (cancellationToken.IsCancellationRequested)
                return new SolverResult(SolverOutcome.Cancelled, [], explored, stopwatch.Elapsed);
            if (explored >= limits.MaxStates || stopwatch.Elapsed > limits.MaxTime)
                return new SolverResult(SolverOutcome.LimitReached, [], explored, stopwatch.Elapsed);

            explored++;

            // Goal test when taken from the frontier, not when found: only then is it certainly the cheapest
            if (grid.IsGoal(state))
                return new SolverResult(SolverOutcome.Solved, BuildPath(best, start, state), explored, stopwatch.Elapsed);

            int cost = best[state].Cost + 1;
            foreach (var direction in Directions)
            {
                if (!grid.TryMove(state, direction, out var next) || expanded.Contains(next))
                    continue;

                // Already reached with as few moves: this way is not better
                if (best.TryGetValue(next, out var known) && known.Cost <= cost)
                    continue;

                best[next] = (cost, state, direction);
                frontier.Enqueue(next, (cost + Heuristic(grid, next), -cost));
            }
        }

        return new SolverResult(SolverOutcome.NoSolution, [], explored, stopwatch.Elapsed);
    }

    // Columns still to go: never more than the moves still needed
    private static int Heuristic(SolverGrid grid, SolverState state) =>
        grid.Columns - 1 - state.Player % grid.Columns;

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