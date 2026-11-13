using Schuiven.Solving;

namespace Schuiven.Generation;

public sealed class SimulatedAnnealingFactory : IGeneratorFactory
{
    private readonly INeighbourhood _neighbourhood;
    private readonly ISolver _solver;
    private readonly SolverLimits _limits;

    public SimulatedAnnealingFactory(INeighbourhood neighbourhood, ISolver solver, SolverLimits limits)
    {
        _neighbourhood = neighbourhood;
        _solver = solver;
        _limits = limits;
    }

    public string Name => "Simulated annealing";

    public IReadOnlyList<GeneratorParameter> CreateParameters() => new[]
    {
        new GeneratorParameter("steps", "Aantal stappen", 3000, 100, 50_000,
            "Hoeveel buren hij in totaal probeert. Meer stappen = trager afkoelen."),
        new GeneratorParameter("t-start", "Begintemperatuur", 20, 1, 500,
            "Hoe hoger, hoe vaker hij in het begin een slechtere buur aanvaardt (vrij rondzwerven)."),
        new GeneratorParameter("t-end", "Eindtemperatuur", 1, 1, 100,
            "Hoe lager, hoe meer hij op het einde alleen nog betere buren aanvaardt."),
    }
    .Concat(StartWorldParameters.Create())
    .Concat(EvaluationParameters.Create())
    .ToList();

    public IGenerator Create(IReadOnlyList<GeneratorParameter> parameters)
    {
        double start = parameters.Get("t-start");
        double end = Math.Min(parameters.Get("t-end"), start); // cooling never heats up

        var settings = new SimulatedAnnealingSettings(
            Steps: (int)parameters.Get("steps"),
            StartTemperature: start,
            EndTemperature: end,
            WallChance: StartWorldParameters.WallChance(parameters),
            BoxChance: StartWorldParameters.BoxChance(parameters),
            Seed: StartWorldParameters.Seed(parameters));
        var evaluator = new DifficultyEvaluator(_solver, _limits, EvaluationParameters.ReadWeights(parameters));

        return new SimulatedAnnealingGenerator(settings, _neighbourhood, evaluator);
    }
}