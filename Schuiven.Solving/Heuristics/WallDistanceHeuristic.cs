using Schuiven.Game.Model;

namespace Schuiven.Solving.Heuristics;

// The walking distance to the goal column around the walls, ignoring the boxes.
// Boxes can only make a way longer, never shorter, so this never overestimates.
public sealed class WallDistanceHeuristic : IHeuristic
{
    // For cells from which the goal column cannot be reached at all, not even without boxes
    public const int Unreachable = 1_000_000;

    private static readonly Direction[] Directions =
        { Direction.Up, Direction.Down, Direction.Left, Direction.Right };

    public string Name => "loopafstand rond de muren";

    public Func<SolverState, int> For(SolverGrid grid)
    {
        var distance = new int[grid.CellCount];
        Array.Fill(distance, Unreachable);

        // One BFS backwards from every free cell of the goal column at once
        var queue = new Queue<int>();
        for (int row = 0; row < grid.Rows; row++)
        {
            int cell = row * grid.Columns + grid.Columns - 1;
            if (!grid.IsWall(cell))
            {
                distance[cell] = 0;
                queue.Enqueue(cell);
            }
        }

        while (queue.Count > 0)
        {
            int cell = queue.Dequeue();
            foreach (var direction in Directions)
            {
                int next = grid.Neighbour(cell, direction);
                if (next < 0 || grid.IsWall(next) || distance[next] != Unreachable)
                    continue;

                distance[next] = distance[cell] + 1;
                queue.Enqueue(next);
            }
        }

        return state => distance[state.Player];
    }
}