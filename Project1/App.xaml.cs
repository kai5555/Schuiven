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

        // The 3D resources are defined once in Rendering/WorldResources.xaml
        var renderer = new WorldRenderer((MeshGeometry3D)FindResource("CubeMesh"));
        var colourTheme = new WorldTheme(
            Name: "Kleuren",
            Wall: (Material)FindResource("WallMaterial"),
            Box: (Material)FindResource("BoxMaterial"),
            Player: (Material)FindResource("PlayerMaterial"),
            Floor: (Material)FindResource("FloorMaterial"),
            Goal: (Material)FindResource("GoalMaterial"));

        var viewModel = new MainViewModel(new WorldLoader(online, local), renderer, colourTheme);
        new MainWindow { DataContext = viewModel }.Show();

        await viewModel.LoadWorldsAsync();
    }
}