using Schuiven.Game.Model;

namespace Schuiven.Solving;

public interface ISolver
{
    string Name { get; }
    SolverResult Solve(World world, SolverLimits limits, CancellationToken cancellationToken = default);
}