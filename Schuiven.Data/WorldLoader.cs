using System.Diagnostics;
using Schuiven.Game.Worlds;

namespace Schuiven.Data;

public enum WorldSource
{
    Online,
    Local,
    None
}

public sealed record WorldLoadResult(IReadOnlyList<WorldDefinition> Worlds, WorldSource Source);

public sealed class WorldLoader : IWorldLoader
{
    private readonly IWorldRepository _online;
    private readonly IWorldRepository _local;

    public WorldLoader(IWorldRepository online, IWorldRepository local)
    {
        _online = online;
        _local = local;
    }

    public async Task<WorldLoadResult> LoadAsync(CancellationToken cancellationToken = default)
    {
        var online = await TryLoadAsync(_online, cancellationToken);
        if (online.Count > 0)
            return new WorldLoadResult(online, WorldSource.Online);

        var local = await TryLoadAsync(_local, cancellationToken);
        if (local.Count > 0)
            return new WorldLoadResult(local, WorldSource.Local);

        return new WorldLoadResult(Array.Empty<WorldDefinition>(), WorldSource.None);
    }

    // Any failure (no internet, DNS, timeout, missing file, bad config) must never crash the game
    private static async Task<IReadOnlyList<WorldDefinition>> TryLoadAsync(
        IWorldRepository repository, CancellationToken cancellationToken)
    {
        try
        {
            return await repository.GetWorldsAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Loading worlds via {repository.GetType().Name} failed: {ex.Message}");
            return Array.Empty<WorldDefinition>();
        }
    }
}