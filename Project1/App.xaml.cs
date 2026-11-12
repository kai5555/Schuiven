using DotNetEnv;
using Project1.ViewModels;
using Schuiven.Data;
using Schuiven.Wpf.Rendering;
using Schuiven.Wpf.Services;
using System.IO;
using System.Windows;
using System.Windows.Media.Media3D;
using Schuiven.Wpf.Globalization;

namespace Project1;

public partial class App : Application
{
    public App()
    {
        UiCulture.Apply();
    }
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        Env.TraversePath().Load(); // searches upward from bin/ until it finds a .env file
        var connectionString = Environment.GetEnvironmentVariable("MONGODB_CONNECTION_STRING") ?? "";

        var online = new MongoWorldRepository(connectionString);
        var local = new FileWorldRepository(Path.Combine(AppContext.BaseDirectory, "Levels", "worlds.json"));

        // The 3D resources are defined once in XAML; each theme lists its materials by resource key
        var cubeMesh = (MeshGeometry3D)FindResource("CubeMesh");
        var renderer = new WorldRenderer(cubeMesh);
        var pieces = new AnimatedPieces(cubeMesh);

        var themes = WorldThemes.FromResources(this);

        var viewModel = new MainViewModel(new WorldLoader(online, local), renderer, pieces, themes,
                                          new FileDialogService());
        new MainWindow { DataContext = viewModel }.Show();

        await viewModel.LoadWorldsAsync();
    }
}