using MongoDB.Driver;
using Schuiven.Game.Worlds;

namespace Schuiven.Data;

public sealed class MongoWorldRepository : IWorldRepository
{
    private const string DatabaseName = "schuiven";
    private const string CollectionName = "worlds";

    private readonly string _connectionString;

    public MongoWorldRepository(string connectionString) => _connectionString = connectionString;

    public async Task<IReadOnlyList<WorldDefinition>> GetWorldsAsync(CancellationToken cancellationToken = default)
    {
        var settings = MongoClientSettings.FromConnectionString(_connectionString);
        // Default wait is 30 seconds; without internet we want to give up quickly
        settings.ServerSelectionTimeout = TimeSpan.FromSeconds(5);
        settings.ConnectTimeout = TimeSpan.FromSeconds(5);

        var client = new MongoClient(settings);
        var collection = client.GetDatabase(DatabaseName).GetCollection<WorldDocument>(CollectionName);

        var documents = await collection.Find(FilterDefinition<WorldDocument>.Empty)
                                        .SortBy(d => d.Order)
                                        .ToListAsync(cancellationToken);

        return documents
            .Select(d => new WorldDefinition(d.Name, d.Order, d.Length, d.Width, d.Map))
            .ToList();
    }
}