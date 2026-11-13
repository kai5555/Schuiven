using Schuiven.Game.Model;

namespace Schuiven.Solving;

// The fixed part of a world: size and walls. Only the state (player + boxes) changes while solving.
public sealed class SolverGrid
{
    private readonly bool[] _walls; // index = cell number

    public SolverGrid(World world)
    {
        ArgumentNullException.ThrowIfNull(world);

        Rows = world.Rows;
        Columns = world.Columns;
        if (Rows * Columns > SolverState.MaxCells)
            throw new ArgumentException($"The solver supports at most {SolverState.MaxCells} cells.", nameof(world));

        _walls = new bool[Rows * Columns];
        for (int row = 0; row < Rows; row++)
            for (int column = 0; column < Columns; column++)
                _walls[row * Columns + column] = world.IsWall(new Position(row, column));

        var start = new SolverState(Cell(world.Player), 0, 0, 0);
        foreach (var box in world.Boxes)
            start = start.WithBox(Cell(box));
        Start = start;
    }

    public int Rows { get; }
    public int Columns { get; }
    public SolverState Start { get; }

    public int Cell(Position position) => position.Row * Columns + position.Column;

    public bool IsGoal(SolverState state) => state.Player % Columns == Columns - 1;

    public int CellCount => Rows * Columns;

    public bool IsWall(int cell) => _walls[cell];

    // The neighbouring cell in a direction, or -1 when that is off the grid
    public int Neighbour(int cell, Direction direction)
    {
        int row = cell / Columns;
        int column = cell % Columns;
        return direction switch
        {
            Direction.Up => row > 0 ? cell - Columns : -1,
            Direction.Down => row < Rows - 1 ? cell + Columns : -1,
            Direction.Left => column > 0 ? cell - 1 : -1,
            Direction.Right => column < Columns - 1 ? cell + 1 : -1,
            _ => throw new ArgumentOutOfRangeException(nameof(direction))
        };
    }

    // Same rules as World.TryMove: walk, push one box, never two boxes, never off the grid or into a wall
    public bool TryMove(SolverState state, Direction direction, out SolverState next)
    {
        next = state;

        int target = Neighbour(state.Player, direction);
        if (target < 0 || _walls[target])
            return false;

        if (!state.HasBox(target))
        {
            next = state.WithPlayer(target);
            return true;
        }

        int boxTarget = Neighbour(target, direction);
        if (boxTarget < 0 || _walls[boxTarget] || state.HasBox(boxTarget))
            return false;

        next = state.WithPush(target, boxTarget);
        return true;
    }
}