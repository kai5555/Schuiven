using Schuiven.Game.Model;
using Schuiven.Solving;
using Schuiven.Solving.Heuristics;

namespace Schuiven.Generation;

// The result of judging one candidate; Score 0 for a world that is not (provably) solvable
public sealed record Evaluation(
    double Score,
    SolverOutcome Outcome,
    int Moves,
    int Pushes,
    int ExploredStates,
    int DistinctBoxes = 0,  // how many different boxes the solution pushes at least once
    int Detour = 0,         // moves beyond the shortest walk around the walls, ignoring boxes
    int UnusedBoxes = 0)    // boxes in the world that the solution never pushes: clutter
{
    public bool IsSolvable => Outcome == SolverOutcome.Solved;
}

// How much each measurement counts in the score.
// The defaults are the chosen evaluation function after experiments G1 to G11 (see the report).
public sealed record EvaluationWeights(
    double Moves = 1,
    double Pushes = 1,
    double Search = 10,
    double DistinctBoxes = 3,
    double Detour = 2,
    double UnusedBoxes = 3); // a penalty: subtracted from the score

public interface IEvaluator
{
    string Name { get; }
    Evaluation Evaluate(Candidate candidate, CancellationToken cancellationToken = default);
}

// Difficulty = a weighted sum of measurements from solving the world:
//   moves in the shortest solution, pushes in that solution, log10 of the states the solver needed,
//   the number of different boxes pushed, and the detour the boxes force compared to a walk without boxes.
public sealed class DifficultyEvaluator : IEvaluator
{
    private static readonly WallDistanceHeuristic WallDistance = new();

    private readonly ISolver _solver;

    public DifficultyEvaluator(ISolver solver, SolverLimits limits, EvaluationWeights weights)
    {
        _solver = solver;
        Limits = limits;
        Weights = weights;
    }

    public SolverLimits Limits { get; }
    public EvaluationWeights Weights { get; }

    // The formula with its weights, so every found world records how it was judged
    public string Name =>
        $"score = {Weights.Moves:0.#} × zetten + {Weights.Pushes:0.#} × duwen + " +
        $"{Weights.Search:0.#} × log10(toestanden) + {Weights.DistinctBoxes:0.#} × verschillende dozen + " +
        $"{Weights.Detour:0.#} × omweg − {Weights.UnusedBoxes:0.#} × ongebruikte dozen";

    public Evaluation Evaluate(Candidate candidate, CancellationToken cancellationToken = default)
    {
        var world = candidate.ToWorld();
        var result = _solver.Solve(world, Limits, cancellationToken);

        // A generated world must be solvable: unsolved (or not solved within the limit) scores 0
        if (!result.IsSolved)
            return new Evaluation(0, result.Outcome, 0, 0, result.ExploredStates);

        // The shortest walk to the goal column if there were no boxes; what the boxes add is the detour
        var grid = new SolverGrid(world);
        int walkWithoutBoxes = WallDistance.For(grid)(grid.Start);
        int detour = result.Moves.Count - walkWithoutBoxes;

        // Replay the solution on the real game: count the pushes and which boxes were pushed
        int pushes = 0;
        var pushedBoxes = new HashSet<int>(); // box numbers, as in World.Boxes
        foreach (var move in result.Moves)
        {
            int box = IndexOf(world.Boxes, world.Player.Step(move)); // the box in front of the player, or -1
            if (world.TryMove(move) == MoveResult.PushedBox)
            {
                pushes++;
                pushedBoxes.Add(box);
            }
        }

        int unusedBoxes = world.Boxes.Count - pushedBoxes.Count;

        double score = Weights.Moves * result.Moves.Count
                     + Weights.Pushes * pushes
                     + Weights.Search * Math.Log10(Math.Max(1, result.ExploredStates))
                     + Weights.DistinctBoxes * pushedBoxes.Count
                     + Weights.Detour * detour
                     - Weights.UnusedBoxes * unusedBoxes;

        // The penalty can push the score below 0, the score of an unsolvable world. A generator would then
        // prefer an unsolvable world, so a solvable world always keeps a small positive score.
        score = Math.Max(score, MinimumSolvableScore);

        return new Evaluation(score, result.Outcome, result.Moves.Count, pushes, result.ExploredStates,
                              pushedBoxes.Count, detour, unusedBoxes);
    }

    public const double MinimumSolvableScore = 0.1;

    private static int IndexOf(IReadOnlyList<Position> boxes, Position position)
    {
        for (int i = 0; i < boxes.Count; i++)
            if (boxes[i] == position)
                return i;
        return -1;
    }
}