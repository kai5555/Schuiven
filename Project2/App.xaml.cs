using DotNetEnv;
using Project2.ViewModels;
using Schuiven.Data;
using Schuiven.Solving;
using Schuiven.Solving.Heuristics;
using Schuiven.Wpf.Rendering;
using System.IO;
using System.Windows;
using System.Windows.Media.Media3D;

namespace Project2;

public partial class App : Application
{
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

        var viewModel = new SolverViewModel(loader, solvers,
            new WorldRenderer(cubeMesh), new AnimatedPieces(cubeMesh), themes[0]);
        new MainWindow { DataContext = viewModel }.Show();

        await viewModel.LoadWorldsAsync();
    }
}