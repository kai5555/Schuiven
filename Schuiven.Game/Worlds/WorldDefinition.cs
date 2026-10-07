namespace Schuiven.Game.Worlds;

// Raw world data as it is stored, before it is turned into a playable world
public sealed record WorldDefinition(string Name, int Order, int Length, int Width, string Map);