using Schuiven.Solving;

namespace Schuiven.Generation;

public sealed class HillClimbingFactory : IGeneratorFactory
{
    private readonly INeighbourhood _neighbourhood;
    private readonly ISolver _solver;
    private readonly SolverLimits _limits;

    public HillClimbingFactory(INeighbourhood neighbourhood, ISolver solver, SolverLimits limits)
    {
        _neighbourhood = neighbourhood;
        _solver = solver;
        _limits = limits;
    }

    public string Name => "Hill climbing (random restart)";

    public IReadOnlyList<GeneratorParameter> CreateParameters() => new[]
    {
        new GeneratorParameter("restarts", "Aantal herstarts", 10, 1, 200,
            "Hoe vaak de generator opnieuw begint met een willekeurige wereld."),
        new GeneratorParameter("neighbours", "Buren per stap", 100, 1, 1000,
            "Hoeveel willekeurige buren hij probeert voor hij besluit dat hij op een lokaal maximum zit."),
    }
    .Concat(StartWorldParameters.Create())
    .Concat(EvaluationParameters.Create())
    .ToList();

    public IGenerator Create(IReadOnlyList<GeneratorParameter> parameters)
    {
        var settings = new HillClimbingSettings(
            Restarts: (int)parameters.Get("restarts"),
            NeighboursPerStep: (int)parameters.Get("neighbours"),
            WallChance: StartWorldParameters.WallChance(parameters),
            BoxChance: StartWorldParameters.BoxChance(parameters),
            Seed: StartWorldParameters.Seed(parameters));
        var evaluator = new DifficultyEvaluator(_solver, _limits, EvaluationParameters.ReadWeights(parameters));

        return new HillClimbingGenerator(settings, _neighbourhood, evaluator);
    }
}