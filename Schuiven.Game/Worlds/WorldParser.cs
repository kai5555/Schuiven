using Schuiven.Game.Model;

namespace Schuiven.Game.Worlds;

public static class WorldParser
{
    public const char Player = 'P';
    public const char Wall = '#';
    public const char Box = 'B';

    public static World Parse(WorldDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        // In the data, "width" is the number of rows and "length" the number of columns
        int rows = definition.Width;
        int columns = definition.Length;

        // Normalize line endings; a trailing \n gives an extra empty line, which the row limit ignores
        var lines = (definition.Map ?? "").Replace("\r", "").Split('\n');

        var walls = new List<Position>();
        var boxes = new List<Position>();
        Position? player = null;

        // Missing rows or short rows simply stay empty cells
        for (int row = 0; row < rows && row < lines.Length; row++)
        {
            for (int column = 0; column < columns && column < lines[row].Length; column++)
            {
                var position = new Position(row, column);
                switch (lines[row][column])
                {
                    case Wall: walls.Add(position); break;
                    case Box: boxes.Add(position); break;
                    case Player: player ??= position; break;
                        // '.' and any other character: empty cell
                }
            }
        }

        // Use P from the map; without a P, start top-left as the assignment describes
        return new World(definition.Name, rows, columns, walls, boxes, player ?? new Position(0, 0));
    }
}