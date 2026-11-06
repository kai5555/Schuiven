namespace Schuiven.Generation;

// Makes generators of one kind; the dashboard only knows this interface
public interface IGeneratorFactory
{
    string Name { get; }

    // A fresh set of settings with their default values, for the dashboard to show and edit
    IReadOnlyList<GeneratorParameter> CreateParameters();

    // A new generator with the given settings
    IGenerator Create(IReadOnlyList<GeneratorParameter> parameters);
}