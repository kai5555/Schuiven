namespace Schuiven.Game.Worlds;

// Raw world data as it is stored, before it is turned into a playable world
public sealed record WorldDefinition(string Name, int Order, int Length, int Width, string Map)
{
    // A map has one line per row (Width lines), each exactly Length cells long.
    // Used to reject damaged or foreign files before a world reaches the game.
    public bool IsValid()
    {
        if (string.IsNullOrWhiteSpace(Name) || Length <= 0 || Width <= 0 || string.IsNullOrEmpty(Map))
            return false;

        var rows = Map.Replace("\r", "").Split('\n');
        return rows.Length == Width && rows.All(row => row.Length == Length);
    }
}