namespace Schuiven.Game.Model;

public sealed class World
{
    private readonly bool[,] _walls; // [row, column]
    private readonly List<Position> _boxes; // index = box number, stays the same when a box is pushed
    private readonly Position _playerStart;
    private readonly List<Position> _boxStarts = new();

    public bool IsWon => Player.Column == Columns - 1;

    public World(string name, int rows, int columns,
                 IEnumerable<Position> walls, IEnumerable<Position> boxes, Position playerStart)
    {
        if (rows <= 0) throw new ArgumentOutOfRangeException(nameof(rows));
        if (columns <= 0) throw new ArgumentOutOfRangeException(nameof(columns));

        Name = name;
        Rows = rows;
        Columns = columns;

        _walls = new bool[rows, columns];
        foreach (var wall in walls)
        {
            EnsureInside(wall, nameof(walls));
            _walls[wall.Row, wall.Column] = true;
        }

        _boxes = new List<Position>();
        foreach (var box in boxes)
        {
            EnsureInside(box, nameof(boxes));
            if (_boxes.Contains(box)) continue; // never two boxes on one cell
            _boxes.Add(box);
            _boxStarts.Add(box);
        }

        EnsureInside(playerStart, nameof(playerStart));
        Player = playerStart;
        _playerStart = playerStart;
    }

    public string Name { get; }
    public int Rows { get; }
    public int Columns { get; }
    public Position Player { get; private set; }
    public IReadOnlyList<Position> Boxes => _boxes;

    public bool IsInside(Position position) =>
        position.Row >= 0 && position.Row < Rows &&
        position.Column >= 0 && position.Column < Columns;

    public bool IsWall(Position position) => IsInside(position) && _walls[position.Row, position.Column];

    public bool HasBox(Position position) => _boxes.Contains(position);

    public MoveResult TryMove(Direction direction)
    {
        if (IsWon)
            return MoveResult.Blocked;

        var target = Player.Step(direction);

        // Never off the grid, never through a wall
        if (!IsInside(target) || IsWall(target))
            return MoveResult.Blocked;

        // Empty cell: just walk
        if (!HasBox(target))
        {
            Player = target;
            return MoveResult.Moved;
        }

        // A box: it moves one cell further in the same direction, if that cell is free.
        // If the next cell holds another box, the move is refused: never two boxes at once.
        var boxTarget = target.Step(direction);
        if (!IsInside(boxTarget) || IsWall(boxTarget) || HasBox(boxTarget))
            return MoveResult.Blocked;

        _boxes[_boxes.IndexOf(target)] = boxTarget; // same box, new position
        Player = target;
        return MoveResult.PushedBox;
    }
    public void Restart()
    {
        _boxes.Clear();
        _boxes.AddRange(_boxStarts);
        Player = _playerStart;
    }

    private void EnsureInside(Position position, string parameterName)
    {
        if (!IsInside(position))
            throw new ArgumentException($"Position {position} is outside the {Rows}x{Columns} grid.", parameterName);
    }
}