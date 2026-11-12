using Schuiven.Data;

namespace Schuiven.Generation.Tests;

public class SavedWorldsTests
{
    [Fact]
    public async Task SavedWorld_LoadsBackIdentical()
    {
        var original = Candidate.Parse(
            "PB.#",
            "..B.").ToDefinition("Gegenereerd test", order: 1);
        var path = Path.Combine(Path.GetTempPath(), $"schuiven-{Guid.NewGuid()}.json");

        try
        {
            var repository = new FileWorldRepository(path);
            await repository.SaveWorldsAsync(new[] { original });
            var loaded = await repository.GetWorldsAsync();

            Assert.Equal(original, Assert.Single(loaded)); // record: every field must be equal
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task SavedFile_UsesTheFormatOfWorldsJson()
    {
        var path = Path.Combine(Path.GetTempPath(), $"schuiven-{Guid.NewGuid()}.json");

        try
        {
            await new FileWorldRepository(path).SaveWorldsAsync(new[] { Candidate.Parse("P..").ToDefinition("x") });
            var text = await File.ReadAllTextAsync(path);

            Assert.Contains("\"name\"", text);
            Assert.Contains("\"length\"", text);
            Assert.Contains("\"width\"", text);
            Assert.Contains("\"map\"", text);
        }
        finally
        {
            File.Delete(path);
        }
    }
}