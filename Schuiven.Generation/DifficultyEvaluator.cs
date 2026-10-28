using Schuiven.Game.Model;
using Schuiven.Solving;

namespace Schuiven.Generation;

// The result of judging one candidate; Score 0 for a world that is not (provably) solvable
public sealed record Evaluation(double Score, SolverOutcome Outcome, int Moves, int Pushes, int ExploredStates)
{
    public bool IsSolvable => Outcome == SolverOutcome.Solved;
}

// How much each measurement counts in the score
public sealed record EvaluationWeights(double Moves = 1, double Pushes = 3, double Search = 10);

public interface IEvaluator
{
    string Name { get; }
    Evaluation Evaluate(Candidate candidate, CancellationToken cancellationToken = default);
}

// Difficulty = a weighted sum of three measurements from solving the world:
//   moves in the shortest solution (a long way to find),
//   pushes in that solution (boxes really have to be moved, not just walked around),
//   log10 of the states the solver needed (search effort: many options, many ways to go wrong).
public sealed class DifficultyEvaluator : IEvaluator
{
    private readonly ISolver _solver;

    public DifficultyEvaluator(ISolver solver, SolverLimits limits, EvaluationWeights weights)
    {
        _solver = solver;
        Limits = limits;
        Weights = weights;
    }

    public SolverLimits Limits { get; }
    public EvaluationWeights Weights { get; }

    public string Name => "zetten + duwen + zoekwerk";

    public Evaluation Evaluate(Candidate candidate, CancellationToken cancellationToken = default)
    {
        var world = candidate.ToWorld();
        var result = _solver.Solve(world, Limits, cancellationToken);

        // A generated world must be solvable: unsolved (or not solved within the limit) scores 0
        if (!result.IsSolved)
            return new Evaluation(0, result.Outcome, 0, 0, result.ExploredStates);

        // Replay the solution on the real game to count the pushes
        int pushes = 0;
        foreach (var move in result.Moves)
            if (world.TryMove(move) == MoveResult.PushedBox)
                pushes++;

        double score = Weights.Moves * result.Moves.Count
                     + Weights.Pushes * pushes
                     + Weights.Search * Math.Log10(Math.Max(1, result.ExploredStates));

        return new Evaluation(score, result.Outcome, result.Moves.Count, pushes, result.ExploredStates);
    }
}