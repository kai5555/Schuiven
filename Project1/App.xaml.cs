using System.IO;
using System.Windows;
using System.Windows.Media.Media3D;
using DotNetEnv;
using Project1.Rendering;
using Project1.ViewModels;
using Schuiven.Data;

namespace Project1;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        Env.TraversePath().Load(); // searches upward from bin/ until it finds a .env file
        var connectionString = Environment.GetEnvironmentVariable("MONGODB_CONNECTION_STRING") ?? "";

        var online = new MongoWorldRepository(connectionString);
        var local = new FileWorldRepository(Path.Combine(AppContext.BaseDirectory, "Levels", "worlds.json"));

        // The 3D resources are defined once in XAML; a theme is a set of materials picked by key prefix
        var renderer = new WorldRenderer((MeshGeometry3D)FindResource("CubeMesh"));

        WorldTheme Theme(string name, string keyPrefix) => new(
            Name: name,
            Wall: (Material)FindResource(keyPrefix + "WallMaterial"),
            Box: (Material)FindResource(keyPrefix + "BoxMaterial"),
            Player: (Material)FindResource(keyPrefix + "PlayerMaterial"),
            Floor: (Material)FindResource(keyPrefix + "FloorMaterial"),
            Goal: (Material)FindResource(keyPrefix + "GoalMaterial"));

        var themes = new[]
        {
            Theme("Kleuren", ""),
            Theme("Verhuisdag", "MovingDay."),
        };

        var viewModel = new MainViewModel(new WorldLoader(online, local), renderer, themes);
        new MainWindow { DataContext = viewModel }.Show();

        await viewModel.LoadWorldsAsync();
    }
}