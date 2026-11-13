namespace Schuiven.Data;

// Loads the worlds to play from wherever they are available (online database, local file)
public interface IWorldLoader
{
    Task<WorldLoadResult> LoadAsync(CancellationToken cancellationToken = default);
}