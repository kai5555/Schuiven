using System.Diagnostics;

namespace Schuiven.Generation;

public sealed record HillClimbingSettings(
    int Restarts = 10,             // how many times to start over from a new random world
    int NeighboursPerStep = 100,   // how many random neighbours to try before calling it a local maximum
    double WallChance = 0.2,       // share of walls in a random start
    double BoxChance = 0.1,        // share of boxes in a random start
    int Rows = 9,
    int Columns = 16,
    int? Seed = null);             // fixed seed = the same run every time (tests, fair comparisons)

// First-choice hill climbing with random restarts:
// from a random world, try random neighbours and move to the first one that scores higher.
// When none of NeighboursPerStep neighbours is better, it is stuck on a local maximum: start over.
public sealed class HillClimbingGenerator : IGenerator
{
    private const int ReportEvery = 25; // evaluations between two progress reports

    private readonly HillClimbingSettings _settings;
    private readonly INeighbourhood _neighbourhood;
    private readonly IEvaluator _evaluator;

    public HillClimbingGenerator(HillClimbingSettings settings, INeighbourhood neighbourhood, IEvaluator evaluator)
    {
        _settings = settings;
        _neighbourhood = neighbourhood;
        _evaluator = evaluator;
    }

    public HillClimbingSettings Settings => _settings;

    public string Name => "Hill climbing (random restart)";

    public string Description =>
        $"{_settings.Restarts} herstarts, {_settings.NeighboursPerStep} buren per stap, " +
        $"start met {_settings.WallChance:P0} muren en {_settings.BoxChance:P0} dozen, " +
        $"buur: {_neighbourhood.Name}, evaluatie: {_evaluator.Name}";

    public GeneratedWorld? Generate(IProgress<GeneratorProgress>? progress = null,
                                    CancellationToken cancellationToken = default)
    {
        var random = _settings.Seed is int seed ? new Random(seed) : new Random();
        var stopwatch = Stopwatch.StartNew();

        Candidate? best = null;
        Evaluation? bestEvaluation = null;
        int iteration = 0;
        int restart = 0;
        double currentScore = 0;

        while (restart < _settings.Restarts && !cancellationToken.IsCancellationRequested)
        {
            restart++;
            var current = Candidate.Random(_settings.Rows, _settings.Columns,
                                           _settings.WallChance, _settings.BoxChance, random);
            var currentEvaluation = Evaluate(current);
            currentScore = currentEvaluation.Score;

            bool improved = true;
            while (improved && !cancellationToken.IsCancellationRequested)
            {
                improved = false;
                for (int i = 0; i < _settings.NeighboursPerStep && !cancellationToken.IsCancellationRequested; i++)
                {
                    var neighbour = _neighbourhood.RandomNeighbour(current, random);
                    var evaluation = Evaluate(neighbour);

                    if (evaluation.Score > currentEvaluation.Score)
                    {
                        current = neighbour; // first-choice: take the first better neighbour
                        currentEvaluation = evaluation;
                        currentScore = evaluation.Score;
                        improved = true;
                        break;
                    }
                }
            }
            // No better neighbour among the tries: a local maximum, so the loop starts over
        }

        Report();
        return best is null || bestEvaluation is null
            ? null
            : new GeneratedWorld(best, bestEvaluation, Name, Description, DateTime.Now);

        // Evaluates a candidate, remembers it if it is the best so far, and reports now and then
        Evaluation Evaluate(Candidate candidate)
        {
            var evaluation = _evaluator.Evaluate(candidate, cancellationToken);
            iteration++;

            if (evaluation.IsSolvable && (bestEvaluation is null || evaluation.Score > bestEvaluation.Score))
            {
                best = candidate;
                bestEvaluation = evaluation;
            }

            if (iteration % ReportEvery == 0)
                Report();
            return evaluation;
        }

        void Report() => progress?.Report(new GeneratorProgress(
            iteration, restart, currentScore, bestEvaluation?.Score ?? 0, stopwatch.Elapsed));
    }
}