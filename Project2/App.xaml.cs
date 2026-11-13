using DotNetEnv;
using Project2.ViewModels;
using Schuiven.Data;
using Schuiven.Solving;
using Schuiven.Solving.Heuristics;
using Schuiven.Wpf.Rendering;
using System.IO;
using System.Windows;
using System.Windows.Media.Media3D;
using Schuiven.Generation;
using Schuiven.Wpf.Services;
using Schuiven.Wpf.Globalization;

namespace Project2;

public partial class App : Application
{
    public App()
    {
        UiCulture.Apply();
    }
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        Env.TraversePath().Load(); // finds the .env in the repository root
        var connectionString = Environment.GetEnvironmentVariable("MONGODB_CONNECTION_STRING") ?? "";
        var loader = new WorldLoader(
            new MongoWorldRepository(connectionString),
            new FileWorldRepository(Path.Combine(AppContext.BaseDirectory, "Levels", "worlds.json")));

        // Every solver in this list appears in the window; a new solver only needs adding here
        var solvers = new ISolver[]
        {
            new BfsSolver(),
            new AStarSolver(new ColumnDistanceHeuristic()),
            new AStarSolver(new WallDistanceHeuristic())
        };

        var cubeMesh = (MeshGeometry3D)FindResource("CubeMesh");
        var themes = WorldThemes.FromResources(this);
        var dialogs = new FileDialogService();

        var solverViewModel = new SolverViewModel(loader, solvers,
            new WorldRenderer(cubeMesh), new AnimatedPieces(cubeMesh), themes[0], dialogs);

        // Every generator judges candidates with this solver and limit:
        // A* with the wall distance is fast enough for thousands of worlds
        var evaluationSolver = new AStarSolver(new WallDistanceHeuristic());
        var evaluationLimits = new SolverLimits(200_000, TimeSpan.FromSeconds(2));

        // Every generator in this list appears in the dashboard; a new generator only needs adding here
        var generators = new IGeneratorFactory[]
        {
            new HillClimbingFactory(new ChangeOneCellNeighbourhood(), evaluationSolver, evaluationLimits),
            new SimulatedAnnealingFactory(new ChangeOneCellNeighbourhood(), evaluationSolver, evaluationLimits)
        };

        var mainViewModel = new MainViewModel(solverViewModel, new GeneratorViewModel(generators, dialogs));
        new MainWindow { DataContext = mainViewModel }.Show();

        await solverViewModel.LoadWorldsAsync();
    }
}