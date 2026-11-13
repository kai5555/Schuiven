using System.IO;
using System.Windows;
using System.Windows.Media.Media3D;
using DotNetEnv;
using Microsoft.Extensions.DependencyInjection;
using Project1.ViewModels;
using Schuiven.Data;
using Schuiven.Wpf.Globalization;
using Schuiven.Wpf.Rendering;
using Schuiven.Wpf.Services;

namespace Project1;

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

        // ValidateOnBuild: a missing or wrong registration fails here at startup, not later in the game
        _services = ConfigureServices().BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });

        _services.GetRequiredService<MainWindow>().Show();
        await _services.GetRequiredService<MainViewModel>().LoadWorldsAsync();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }

    // The composition root: every class of the game is registered here, and only here
    private ServiceCollection ConfigureServices()
    {
        Env.TraversePath().Load(); // searches upward from bin/ until it finds a .env file
        var connectionString = Environment.GetEnvironmentVariable("MONGODB_CONNECTION_STRING") ?? "";

        var services = new ServiceCollection();

        // Worlds: the online database first, the local file when it cannot be reached.
        // Two repositories of the same interface, each with its own setting: built by hand in a factory
        services.AddSingleton<IWorldLoader>(_ => new WorldLoader(
            new MongoWorldRepository(connectionString),
            new FileWorldRepository(Path.Combine(AppContext.BaseDirectory, "Levels", "worlds.json"))));
        services.AddSingleton<IFileDialogService, FileDialogService>();

        // 3D: the cube mesh and the themes are defined once in XAML resources, so the app hands them over
        services.AddSingleton(_ => (MeshGeometry3D)FindResource("CubeMesh"));
        services.AddSingleton(_ => WorldThemes.FromResources(this));
        services.AddSingleton<IWorldRenderer, WorldRenderer>();
        services.AddSingleton<IAnimatedPieces, AnimatedPieces>();

        // View model and window: their constructors only ask for registered services
        services.AddSingleton<MainViewModel>();
        services.AddSingleton(sp => new MainWindow { DataContext = sp.GetRequiredService<MainViewModel>() });

        return services;
    }
}