using System.Text.Json;
using Schuiven.Game.Worlds;

namespace Schuiven.Data;

public sealed class FileWorldRepository : IWorldRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly string _path;

    public FileWorldRepository(string path) => _path = path;

    public async Task<IReadOnlyList<WorldDefinition>> GetWorldsAsync(CancellationToken cancellationToken = default)
    {
        await using var stream = File.OpenRead(_path);
        var worlds = await JsonSerializer.DeserializeAsync<List<WorldDefinition>>(stream, JsonOptions, cancellationToken);
        return (worlds ?? new()).OrderBy(w => w.Order).ToList();
    }
}