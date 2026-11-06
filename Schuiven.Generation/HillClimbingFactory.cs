namespace Schuiven.Generation;

public sealed class HillClimbingFactory : IGeneratorFactory
{
    private readonly INeighbourhood _neighbourhood;
    private readonly IEvaluator _evaluator;

    public HillClimbingFactory(INeighbourhood neighbourhood, IEvaluator evaluator)
    {
        _neighbourhood = neighbourhood;
        _evaluator = evaluator;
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
    };

    public IGenerator Create(IReadOnlyList<GeneratorParameter> parameters) => new HillClimbingGenerator(
        new HillClimbingSettings(
            Restarts: (int)parameters.Get("restarts"),
            NeighboursPerStep: (int)parameters.Get("neighbours"),
            WallChance: parameters.Get("walls") / 100,
            BoxChance: parameters.Get("boxes") / 100),
        _neighbourhood, _evaluator);
}