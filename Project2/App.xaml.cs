using System.IO;
using System.Windows;
using System.Windows.Media.Media3D;
using DotNetEnv;
using Microsoft.Extensions.DependencyInjection;
using Project2.ViewModels;
using Schuiven.Data;
using Schuiven.Generation;
using Schuiven.Solving;
using Schuiven.Solving.Heuristics;
using Schuiven.Wpf.Globalization;
using Schuiven.Wpf.Rendering;
using Schuiven.Wpf.Services;

namespace Project2;

public partial class App : Application
{
    private ServiceProvider? _services;

    public App()
    {
        UiCulture.Apply(); // not in OnStartup: a culture set inside an async method is undone when it returns
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // ValidateOnBuild: a missing or wrong registration fails here at startup, not later in the middle of the app
        _services = ConfigureServices().BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });

        _services.GetRequiredService<MainWindow>().Show();
        await _services.GetRequiredService<SolverViewModel>().LoadWorldsAsync();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }

    // The composition root: every class of the app is registered here, and only here
    private ServiceCollection ConfigureServices()
    {
        Env.TraversePath().Load(); // finds the .env in the repository root
        var connectionString = Environment.GetEnvironmentVariable("MONGODB_CONNECTION_STRING") ?? "";

        var services = new ServiceCollection();

        // ---------- Worlds ----------
        // Two repositories of the same interface, each with its own setting: built by hand in a factory
        services.AddSingleton<IWorldLoader>(_ => new WorldLoader(
            new MongoWorldRepository(connectionString),
            new FileWorldRepository(Path.Combine(AppContext.BaseDirectory, "Levels", "worlds.json"))));
        services.AddSingleton<IFileDialogService, FileDialogService>();

        // ---------- Solvers ----------
        // Every ISolver registered here appears in the solver tab, in this order
        services.AddSingleton<ISolver, BfsSolver>();
        services.AddSingleton<ISolver>(_ => new AStarSolver(new ColumnDistanceHeuristic()));
        services.AddSingleton<ISolver>(_ => new AStarSolver(new WallDistanceHeuristic()));

        // ---------- Generators ----------
        // Every generator judges candidates with A* (wall distance): fast enough for thousands of worlds
        var evaluationSolver = new AStarSolver(new WallDistanceHeuristic());
        var evaluationLimits = new SolverLimits(200_000, TimeSpan.FromSeconds(2));
        services.AddSingleton<INeighbourhood, ChangeOneCellNeighbourhood>();

        // Every IGeneratorFactory registered here appears in the dashboard
        services.AddSingleton<IGeneratorFactory>(sp =>
            new HillClimbingFactory(sp.GetRequiredService<INeighbourhood>(), evaluationSolver, evaluationLimits));
        services.AddSingleton<IGeneratorFactory>(sp =>
            new SimulatedAnnealingFactory(sp.GetRequiredService<INeighbourhood>(), evaluationSolver, evaluationLimits));

        // ---------- 3D ----------
        // The cube mesh and the themes are defined in XAML resources, so the app hands them over
        services.AddSingleton(_ => (MeshGeometry3D)FindResource("CubeMesh"));
        services.AddSingleton(_ => WorldThemes.FromResources(this));
        services.AddSingleton(sp => sp.GetRequiredService<IReadOnlyList<WorldTheme>>()[0]);
        services.AddSingleton<IWorldRenderer, WorldRenderer>();
        services.AddTransient<IAnimatedPieces, AnimatedPieces>(); // every user gets its own moving pieces

        // ---------- View models and window ----------
        // Their constructors only ask for registered services, so the container builds them by itself
        services.AddSingleton<SolverViewModel>();
        services.AddSingleton<GeneratorViewModel>();
        services.AddSingleton<MainViewModel>();
        services.AddSingleton(sp => new MainWindow { DataContext = sp.GetRequiredService<MainViewModel>() });

        return services;
    }
}