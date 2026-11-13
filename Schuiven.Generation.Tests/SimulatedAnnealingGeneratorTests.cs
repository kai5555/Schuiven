using Schuiven.Solving;
using Schuiven.Solving.Heuristics;

namespace Schuiven.Generation.Tests;

public class SimulatedAnnealingGeneratorTests
{
    private static SimulatedAnnealingGenerator Create(int seed = 1) => new(
        new SimulatedAnnealingSettings(Steps: 300, Rows: 4, Columns: 6, Seed: seed),
        new ChangeOneCellNeighbourhood(),
        new DifficultyEvaluator(new AStarSolver(new WallDistanceHeuristic()),
                                new SolverLimits(50_000, TimeSpan.FromSeconds(2)),
                                new EvaluationWeights()));

    private sealed class ListProgress : IProgress<GeneratorProgress>
    {
        public List<GeneratorProgress> Reports { get; } = new();
        public void Report(GeneratorProgress value) => Reports.Add(value);
    }

    [Fact]
    public void Generate_ReturnsSolvableWorld()
    {
        var result = Create().Generate();

        Assert.NotNull(result);
        Assert.True(result.Evaluation.IsSolvable);
    }

    [Fact]
    public void Generate_SameSeed_SameWorld()
    {
        var first = Create(seed: 7).Generate()!;
        var second = Create(seed: 7).Generate()!;

        Assert.Equal(first.Candidate.ToDefinition("x").Map, second.Candidate.ToDefinition("x").Map);
    }

    [Fact]
    public void Generate_BestScoreNeverDrops_EvenWhenCurrentDoes()
    {
        var progress = new ListProgress();

        Create().Generate(progress);

        for (int i = 1; i < progress.Reports.Count; i++)
            Assert.True(progress.Reports[i].BestScore >= progress.Reports[i - 1].BestScore);
    }

    [Fact]
    public void Generate_CancelledBeforeStart_ReturnsNothing()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Null(Create().Generate(cancellationToken: cancellation.Token));
    }

    [Theory]
    [InlineData(5, 20, 1.0)]       // better: always accepted
    [InlineData(0, 20, 1.0)]       // equal: always accepted
    [InlineData(-10, 20, 0.6065)]  // e^(-10/20) = e^-0.5
    [InlineData(-10, 1, 0.0000454)] // e^-10: almost never when cold
    public void AcceptanceProbability_FollowsTheFormula(double delta, double temperature, double expected)
    {
        Assert.Equal(expected, SimulatedAnnealingGenerator.AcceptanceProbability(delta, temperature), 4);
    }

    [Fact]
    public void Temperature_CoolsGeometricallyFromStartToEnd()
    {
        Assert.Equal(20, SimulatedAnnealingGenerator.Temperature(0, 3000, 20, 1), 6);
        Assert.Equal(1, SimulatedAnnealingGenerator.Temperature(3000, 3000, 20, 1), 6);
        // Halfway the temperature is the geometric mean: sqrt(20 x 1)
        Assert.Equal(Math.Sqrt(20), SimulatedAnnealingGenerator.Temperature(1500, 3000, 20, 1), 6);
    }

    [Fact]
    public void Factory_EndTemperatureNeverAboveStart()
    {
        var factory = new SimulatedAnnealingFactory(new ChangeOneCellNeighbourhood(),
                                                    new AStarSolver(new WallDistanceHeuristic()),
                                                    new SolverLimits(50_000, TimeSpan.FromSeconds(2)));
        var parameters = factory.CreateParameters();
        parameters.Single(p => p.Key == "t-start").Value = 5;
        parameters.Single(p => p.Key == "t-end").Value = 50;

        var generator = factory.Create(parameters);

        Assert.Contains("temperatuur 5 → 5", generator.Description);
    }

    [Fact]
    public void Generate_OnceSolvable_CurrentWorldStaysSolvable()
    {
        // A very hot start would wander onto unsolvable worlds without the rule
        var generator = new SimulatedAnnealingGenerator(
            new SimulatedAnnealingSettings(Steps: 300, StartTemperature: 500, EndTemperature: 100,
                                           Rows: 4, Columns: 6, Seed: 3),
            new ChangeOneCellNeighbourhood(),
            new DifficultyEvaluator(new AStarSolver(new WallDistanceHeuristic()),
                                    new SolverLimits(50_000, TimeSpan.FromSeconds(2)),
                                    new EvaluationWeights()));
        var progress = new ListProgress();

        generator.Generate(progress);

        var firstSolvable = progress.Reports.FindIndex(r => r.CurrentScore > 0);
        Assert.True(firstSolvable >= 0);
        Assert.All(progress.Reports.Skip(firstSolvable), r => Assert.True(r.CurrentScore > 0));
    }
}