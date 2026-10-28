using Schuiven.Game.Model;
using Schuiven.Game.Worlds;

namespace Schuiven.Generation;

public enum Cell
{
    Empty,
    Wall,
    Box
}

// A world under construction: a grid of empty cells, walls and boxes; the player always starts top-left.
// Immutable: a neighbour is a changed copy, so the current and the best candidate never change by accident.
public sealed class Candidate
{
    public const int PlayerCell = 0;

    private readonly Cell[] _cells; // index = row * Columns + column, like the solver's cell numbers

    public Candidate(int rows, int columns, Cell[] cells)
    {
        if (rows <= 0) throw new ArgumentOutOfRangeException(nameof(rows));
        if (columns <= 0) throw new ArgumentOutOfRangeException(nameof(columns));
        if (cells.Length != rows * columns)
            throw new ArgumentException($"Expected {rows * columns} cells, got {cells.Length}.", nameof(cells));
        if (cells[PlayerCell] != Cell.Empty)
            throw new ArgumentException("The player's start cell must be empty.", nameof(cells));

        Rows = rows;
        Columns = columns;
        _cells = (Cell[])cells.Clone();
    }

    public int Rows { get; }
    public int Columns { get; }
    public int CellCount => _cells.Length;

    public Cell this[int index] => _cells[index];

    // A copy with one cell changed
    public Candidate With(int index, Cell cell)
    {
        if (index == PlayerCell)
            throw new ArgumentException("The player's start cell cannot change.", nameof(index));

        var cells = (Cell[])_cells.Clone();
        cells[index] = cell;
        return new Candidate(Rows, Columns, cells);
    }

    // A random start: each cell (except the player's) is a wall or a box with the given chance
    public static Candidate Random(int rows, int columns, double wallChance, double boxChance, Random random)
    {
        var cells = new Cell[rows * columns];
        for (int i = 1; i < cells.Length; i++)
        {
            double roll = random.NextDouble();
            cells[i] = roll < wallChance ? Cell.Wall
                     : roll < wallChance + boxChance ? Cell.Box
                     : Cell.Empty;
        }
        return new Candidate(rows, columns, cells);
    }

    // From map rows like "P.B#": # = wall, B = box, anything else = empty
    public static Candidate Parse(params string[] rows)
    {
        int columns = rows[0].Length;
        var cells = new Cell[rows.Length * columns];
        for (int row = 0; row < rows.Length; row++)
            for (int column = 0; column < columns; column++)
                cells[row * columns + column] = rows[row][column] switch
                {
                    WorldParser.Wall => Cell.Wall,
                    WorldParser.Box => Cell.Box,
                    _ => Cell.Empty
                };
        return new Candidate(rows.Length, columns, cells);
    }

    // The same format as the database, so the game, the parser and the solver can use it
    public WorldDefinition ToDefinition(string name, int order = 0)
    {
        var lines = new string[Rows];
        for (int row = 0; row < Rows; row++)
        {
            var line = new char[Columns];
            for (int column = 0; column < Columns; column++)
            {
                int index = row * Columns + column;
                line[column] = index == PlayerCell ? WorldParser.Player : _cells[index] switch
                {
                    Cell.Wall => WorldParser.Wall,
                    Cell.Box => WorldParser.Box,
                    _ => '.'
                };
            }
            lines[row] = new string(line);
        }
        return new WorldDefinition(name, order, Length: Columns, Width: Rows, Map: string.Join("\n", lines));
    }

    public World ToWorld() => WorldParser.Parse(ToDefinition("Kandidaat"));
}