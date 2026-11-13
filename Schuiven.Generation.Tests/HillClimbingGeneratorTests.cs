using Schuiven.Solving;
using Schuiven.Solving.Heuristics;


namespace Schuiven.Generation.Tests;

public class HillClimbingGeneratorTests
{
    // A small, fast setup: 4 x 6 grid, few restarts, fixed seed
    private static HillClimbingGenerator Create(int seed = 1) => new(
        new HillClimbingSettings(Restarts: 3, NeighboursPerStep: 30, Rows: 4, Columns: 6, Seed: seed),
        new ChangeOneCellNeighbourhood(),
        new DifficultyEvaluator(new AStarSolver(new WallDistanceHeuristic()),
                                new SolverLimits(50_000, TimeSpan.FromSeconds(2)),
                                new EvaluationWeights()));

    // Collects reports right away, unlike Progress<T>, which posts them to another thread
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
        Assert.True(result.Evaluation.Score > 0);
    }

    [Fact]
    public void Generate_ScoreMatchesAFreshEvaluation()
    {
        var result = Create().Generate()!;
        var evaluator = new DifficultyEvaluator(new AStarSolver(new WallDistanceHeuristic()),
                                                new SolverLimits(50_000, TimeSpan.FromSeconds(2)),
                                                new EvaluationWeights());

        Assert.Equal(result.Evaluation.Score, evaluator.Evaluate(result.Candidate).Score, 6);
    }

    [Fact]
    public void Generate_SameSeed_SameWorld()
    {
        var first = Create(seed: 7).Generate()!;
        var second = Create(seed: 7).Generate()!;

        Assert.Equal(first.Candidate.ToDefinition("x").Map, second.Candidate.ToDefinition("x").Map);
    }

    [Fact]
    public void Generate_ReportsProgress_BestScoreNeverDrops()
    {
        var progress = new ListProgress();

        Create().Generate(progress);

        Assert.NotEmpty(progress.Reports);
        for (int i = 1; i < progress.Reports.Count; i++)
        {
            Assert.True(progress.Reports[i].Iteration >= progress.Reports[i - 1].Iteration);
            Assert.True(progress.Reports[i].BestScore >= progress.Reports[i - 1].BestScore);
        }
    }

    [Fact]
    public void Generate_CancelledBeforeStart_ReturnsNothing()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Null(Create().Generate(cancellationToken: cancellation.Token));
    }

    [Fact]
    public void Factory_UsesTheChosenSettings()
    {
        var factory = new HillClimbingFactory(new ChangeOneCellNeighbourhood(),
                                              new AStarSolver(new WallDistanceHeuristic()),
                                              new SolverLimits(50_000, TimeSpan.FromSeconds(2)));
        var parameters = factory.CreateParameters();
        parameters.Single(p => p.Key == "restarts").Value = 5;
        parameters.Single(p => p.Key == "w-pushes").Value = 0;

        var generator = factory.Create(parameters);

        Assert.Contains("5 herstarts", generator.Description);
        Assert.Contains("0 × duwen", generator.Description);
    }

    [Fact]
    public void Parameter_StaysWithinItsLimits()
    {
        var parameter = new GeneratorParameter("x", "X", 10, 1, 200, "");

        parameter.Value = 5000;

        Assert.Equal(200, parameter.Value);
    }
}