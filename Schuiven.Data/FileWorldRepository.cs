using System.Text.Json;
using Schuiven.Game.Worlds;

namespace Schuiven.Data;

// Worlds in a JSON file: the local fallback of the game, and the file format for saved generated worlds
public sealed class FileWorldRepository : IWorldRepository
{
    private static readonly JsonSerializerOptions ReadOptions = new() { PropertyNameCaseInsensitive = true };

    // Lower-case names ("name", "map", ...) and indented, exactly like Levels/worlds.json
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly string _path;

    public FileWorldRepository(string path) => _path = path;

    public async Task<IReadOnlyList<WorldDefinition>> GetWorldsAsync(CancellationToken cancellationToken = default)
    {
        await using var stream = File.OpenRead(_path);
        var worlds = await JsonSerializer.DeserializeAsync<List<WorldDefinition>>(stream, ReadOptions, cancellationToken);
        return (worlds ?? new()).OrderBy(w => w.Order).ToList();
    }

    // Writes the worlds in the same format, so this repository (and the game) can read them again
    public async Task SaveWorldsAsync(IEnumerable<WorldDefinition> worlds, CancellationToken cancellationToken = default)
    {
        await using var stream = File.Create(_path);
        await JsonSerializer.SerializeAsync(stream, worlds.ToList(), WriteOptions, cancellationToken);
    }
}