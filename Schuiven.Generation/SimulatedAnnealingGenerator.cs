using System.Diagnostics;

namespace Schuiven.Generation;

public sealed record SimulatedAnnealingSettings(
    int Steps = 3000,               // how many neighbours to try in total
    double StartTemperature = 20,   // high: worse neighbours are often accepted (explore)
    double EndTemperature = 1,      // low: almost only better neighbours (exploit)
    double WallChance = 0.2,
    double BoxChance = 0.1,
    int Rows = 9,
    int Columns = 16,
    int? Seed = null);

// Simulated annealing: like hill climbing, but a worse neighbour is sometimes accepted,
// with chance e^(delta / T). The temperature T drops geometrically from StartTemperature
// to EndTemperature: first the search wanders freely and escapes local maxima,
// at the end it settles and almost only accepts improvements.
public sealed class SimulatedAnnealingGenerator : IGenerator
{
    private const int ReportEvery = 25; // evaluations between two progress reports

    private readonly SimulatedAnnealingSettings _settings;
    private readonly INeighbourhood _neighbourhood;
    private readonly IEvaluator _evaluator;

    public SimulatedAnnealingGenerator(SimulatedAnnealingSettings settings, INeighbourhood neighbourhood,
                                       IEvaluator evaluator)
    {
        _settings = settings;
        _neighbourhood = neighbourhood;
        _evaluator = evaluator;
    }

    public string Name => "Simulated annealing";

    public string Description =>
        $"{_settings.Steps} stappen, temperatuur {_settings.StartTemperature:0.#} → {_settings.EndTemperature:0.#} " +
        $"(geometrisch), start met {_settings.WallChance:P0} muren en {_settings.BoxChance:P0} dozen, " +
        $"buur: {_neighbourhood.Name}, evaluatie: {_evaluator.Name}";

    // Chance to accept a neighbour that scores delta higher (negative = worse) at temperature T
    public static double AcceptanceProbability(double delta, double temperature) =>
        delta >= 0 ? 1 : Math.Exp(delta / temperature);

    // Geometric cooling: start temperature at step 0, end temperature at the last step
    public static double Temperature(int step, int steps, double start, double end) =>
        start * Math.Pow(end / start, (double)step / steps);

    public GeneratedWorld? Generate(IProgress<GeneratorProgress>? progress = null,
                                    CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return null;

        var random = _settings.Seed is int seed ? new Random(seed) : new Random();
        var stopwatch = Stopwatch.StartNew();

        Candidate? best = null;
        Evaluation? bestEvaluation = null;
        int iteration = 0;
        double currentScore = 0;
        double temperature = _settings.StartTemperature;

        var current = Candidate.Random(_settings.Rows, _settings.Columns,
                                       _settings.WallChance, _settings.BoxChance, random);
        var currentEvaluation = Evaluate(current);
        currentScore = currentEvaluation.Score;

        for (int step = 0; step < _settings.Steps && !cancellationToken.IsCancellationRequested; step++)
        {
            temperature = Temperature(step, _settings.Steps, _settings.StartTemperature, _settings.EndTemperature);

            var neighbour = _neighbourhood.RandomNeighbour(current, random);
            var evaluation = Evaluate(neighbour);
            double delta = evaluation.Score - currentEvaluation.Score;
            // A generated world must stay solvable: once the current world is solvable,
            // an unsolvable neighbour is never accepted (otherwise SA can drift onto a plateau of zeros)
            if (currentEvaluation.IsSolvable && !evaluation.IsSolvable)
                continue;

            // Better is always accepted; worse with a chance that shrinks as the temperature drops
            if (random.NextDouble() < AcceptanceProbability(delta, temperature))
            {
                current = neighbour;
                currentEvaluation = evaluation;
                currentScore = evaluation.Score;
            }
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
            iteration, 0, currentScore, bestEvaluation?.Score ?? 0, stopwatch.Elapsed,
            $"Temperatuur: {temperature:0.00}"));
    }
}