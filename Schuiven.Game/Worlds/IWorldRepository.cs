namespace Schuiven.Game.Worlds;

public interface IWorldRepository
{
    Task<IReadOnlyList<WorldDefinition>> GetWorldsAsync(CancellationToken cancellationToken = default);
}