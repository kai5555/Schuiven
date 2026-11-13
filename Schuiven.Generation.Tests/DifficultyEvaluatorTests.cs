using Schuiven.Game.Model;
using Schuiven.Solving;
using Schuiven.Solving.Heuristics;

namespace Schuiven.Generation.Tests;

public class DifficultyEvaluatorTests
{
    private static readonly SolverLimits Limits = new(200_000, TimeSpan.FromSeconds(2));

    // A stand-in solver with a known answer, so the score can be checked exactly
    private sealed class FixedSolver(SolverOutcome outcome, IReadOnlyList<Direction> moves, int explored) : ISolver
    {
        public string Name => "vast resultaat";
        public SolverResult Solve(World world, SolverLimits limits, CancellationToken cancellationToken = default) =>
            new(outcome, moves, explored, TimeSpan.Zero, StoredStates: explored, AllocatedBytes: 0);
    }

    private static DifficultyEvaluator RealEvaluator() =>
        new(new AStarSolver(new WallDistanceHeuristic()), Limits, new EvaluationWeights());

    [Fact]
    public void Score_IsWeightedSumOfMovesPushesAndSearch()
    {
        // Known solution: right (push), right (push), down, right = 4 moves, 2 pushes; 100 states
        var candidate = Candidate.Parse(
            "PB..",
            "##..");
        var moves = new[] { Direction.Right, Direction.Right, Direction.Down, Direction.Right };
        var evaluator = new DifficultyEvaluator(new FixedSolver(SolverOutcome.Solved, moves, 100),
                                                Limits, new EvaluationWeights(Moves: 1, Pushes: 3, Search: 10,
                                                    DistinctBoxes: 0, Detour: 0, UnusedBoxes: 0));
        var evaluation = evaluator.Evaluate(candidate);

        Assert.Equal(4, evaluation.Moves);
        Assert.Equal(2, evaluation.Pushes);
        Assert.Equal(30, evaluation.Score, 6); // 1 x 4 + 3 x 2 + 10 x log10(100)
    }

    [Fact]
    public void Weights_ChangeTheScore()
    {
        var candidate = Candidate.Parse(
            "PB..",
            "##..");
        var moves = new[] { Direction.Right, Direction.Right, Direction.Down, Direction.Right };
        var evaluator = new DifficultyEvaluator(new FixedSolver(SolverOutcome.Solved, moves, 100),
                                                Limits, new EvaluationWeights(Moves: 0, Pushes: 1, Search: 0, DistinctBoxes: 0, Detour: 0, UnusedBoxes: 0));

        Assert.Equal(2, evaluator.Evaluate(candidate).Score, 6); // only the pushes count
    }

    [Fact]
    public void OpenRow_HasExpectedScore()
    {
        // A* walks straight to the goal: 3 moves, 0 pushes, 4 states (start + 3)
        var evaluation = RealEvaluator().Evaluate(Candidate.Parse("P..."));

        Assert.Equal(3, evaluation.Moves);
        Assert.Equal(0, evaluation.Pushes);
        Assert.Equal(4, evaluation.ExploredStates);
        Assert.Equal(9.02, evaluation.Score, 2); // 3 + 0 + 10 x log10(4)
    }

    [Fact]
    public void UnsolvableWorld_ScoresZero()
    {
        var evaluation = RealEvaluator().Evaluate(Candidate.Parse("P#."));

        Assert.False(evaluation.IsSolvable);
        Assert.Equal(0, evaluation.Score);
    }

    [Fact]
    public void LimitReached_ScoresZero()
    {
        var evaluator = new DifficultyEvaluator(new FixedSolver(SolverOutcome.LimitReached, [], 200_000),
                                                Limits, new EvaluationWeights());

        Assert.Equal(0, evaluator.Evaluate(Candidate.Parse("P...")).Score);
    }

    [Fact]
    public void WorldThatNeedsPushes_ScoresHigherThanOpenWorld()
    {
        var open = RealEvaluator().Evaluate(Candidate.Parse(
            "P...",
            "...."));
        var pushes = RealEvaluator().Evaluate(Candidate.Parse(
            "PB..",
            "##.."));

        Assert.True(pushes.Score > open.Score);
    }

    [Fact]
    public void SameBoxPushedTwice_CountsAsOneBox()
    {
        // Right (push), right (push), down, right: one box pushed twice.
        // Without boxes the walk is 3 steps to the right, so the detour is 4 - 3 = 1.
        var candidate = Candidate.Parse(
            "PB..",
            "##..");
        var moves = new[] { Direction.Right, Direction.Right, Direction.Down, Direction.Right };
        var evaluator = new DifficultyEvaluator(new FixedSolver(SolverOutcome.Solved, moves, 1),
                                                Limits, new EvaluationWeights());

        var evaluation = evaluator.Evaluate(candidate);

        Assert.Equal(2, evaluation.Pushes);
        Assert.Equal(1, evaluation.DistinctBoxes);
        Assert.Equal(1, evaluation.Detour);
    }

    [Fact]
    public void DistinctBoxesAndDetour_CountWithTheirWeights()
    {
        // Right (push A), down, right (push B), right (push B), up, right:
        // 6 moves, 3 pushes of 2 different boxes; without boxes the walk is 4, so the detour is 2
        var candidate = Candidate.Parse(
            "PB...",
            "..B..");
        var moves = new[] { Direction.Right, Direction.Down, Direction.Right,
                            Direction.Right, Direction.Up, Direction.Right };
        var weights = new EvaluationWeights(Moves: 0, Pushes: 0, Search: 0, DistinctBoxes: 10, Detour: 1, UnusedBoxes: 0);
        var evaluator = new DifficultyEvaluator(new FixedSolver(SolverOutcome.Solved, moves, 1), Limits, weights);

        var evaluation = evaluator.Evaluate(candidate);

        Assert.Equal(3, evaluation.Pushes);
        Assert.Equal(2, evaluation.DistinctBoxes);
        Assert.Equal(2, evaluation.Detour);
        Assert.Equal(22, evaluation.Score, 6); // 10 x 2 boxes + 1 x 2 detour
    }

    [Fact]
    public void DashboardDefaults_MatchTheCodeDefaults()
    {
        var weights = EvaluationParameters.ReadWeights(EvaluationParameters.Create().ToList());

        Assert.Equal(new EvaluationWeights(), weights);
    }

    // The box in the second row is never pushed: it counts as clutter
    [Fact]
    public void UnusedBoxes_AreCountedAndSubtracted()
    {
        var evaluator = new DifficultyEvaluator(new AStarSolver(new WallDistanceHeuristic()), Limits,
                                                new EvaluationWeights(Moves: 1, Pushes: 0, Search: 0,
                                                    DistinctBoxes: 0, Detour: 0, UnusedBoxes: 1));

        var evaluation = evaluator.Evaluate(Candidate.Parse(
            "P...",
            "..B."));

        Assert.Equal(1, evaluation.UnusedBoxes);
        Assert.Equal(3 - 1, evaluation.Score, precision: 6); // 3 moves, minus 1 unused box
    }

    // A heavy penalty must never make a solvable world score like an unsolvable one
    [Fact]
    public void Penalty_NeverDropsASolvableWorldToZero()
    {
        var evaluator = new DifficultyEvaluator(new AStarSolver(new WallDistanceHeuristic()), Limits,
                                                new EvaluationWeights(Moves: 1, Pushes: 0, Search: 0,
                                                    DistinctBoxes: 0, Detour: 0, UnusedBoxes: 10));

        var evaluation = evaluator.Evaluate(Candidate.Parse(
            "P...",
            "BB.."));

        Assert.True(evaluation.IsSolvable);
        Assert.Equal(DifficultyEvaluator.MinimumSolvableScore, evaluation.Score);
    }
}