namespace Schuiven.Generation;

// What a running generator reports now and then, for the dashboard
public sealed record GeneratorProgress(
    int Iteration,        // candidates evaluated so far
    int Restart,          // which run (restart) it is in; 0 for generators without restarts
    double CurrentScore,
    double BestScore,
    TimeSpan Elapsed,
    string? Detail = null); // extra information of one algorithm, such as the temperature

// A world found by a generator, with what the overview needs to show
public sealed record GeneratedWorld(
    Candidate Candidate,
    Evaluation Evaluation,
    string GeneratorName,
    string Settings,
    DateTime FoundAt);

public interface IGenerator
{
    string Name { get; }

    // The settings in words, stored with every world it finds
    string Description { get; }

    // Searches until done or cancelled, and returns the best solvable world found (null if none)
    GeneratedWorld? Generate(IProgress<GeneratorProgress>? progress = null,
                             CancellationToken cancellationToken = default);
}