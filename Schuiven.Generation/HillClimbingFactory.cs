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
        new GeneratorParameter("walls", "Muren in de startwereld (%)", 20, 0, 60,
            "Kans dat een vakje van de willekeurige startwereld een muur is."),
        new GeneratorParameter("boxes", "Dozen in de startwereld (%)", 10, 0, 60,
            "Kans dat een vakje van de willekeurige startwereld een doos is."),
        new GeneratorParameter("seed", "Seed (0 = willekeurig)", 0, 0, 10_000,
            "Met dezelfde seed doet de generator exact hetzelfde: handig om instellingen eerlijk te vergelijken."),
    }
    .Concat(EvaluationParameters.Create())
    .ToList();

    public IGenerator Create(IReadOnlyList<GeneratorParameter> parameters)
    {
        int seed = (int)parameters.Get("seed");
        var settings = new HillClimbingSettings(
            Restarts: (int)parameters.Get("restarts"),
            NeighboursPerStep: (int)parameters.Get("neighbours"),
            WallChance: parameters.Get("walls") / 100,
            BoxChance: parameters.Get("boxes") / 100,
            Seed: seed == 0 ? null : seed);
        var evaluator = new DifficultyEvaluator(_solver, _limits, EvaluationParameters.ReadWeights(parameters));

        return new HillClimbingGenerator(settings, _neighbourhood, evaluator);
    }
}