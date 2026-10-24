using System.IO;
using System.Windows;
using System.Windows.Media.Media3D;
using DotNetEnv;
using Schuiven.Wpf.Rendering;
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

        // The 3D resources are defined once in XAML; each theme lists its materials by resource key
        var cubeMesh = (MeshGeometry3D)FindResource("CubeMesh");
        var renderer = new WorldRenderer(cubeMesh);
        var pieces = new AnimatedPieces(cubeMesh);

        Material Res(string key) => (Material)FindResource(key);

        var themes = new[]
        {
            new WorldTheme(
                Name: "Kleuren",
                Wall: Res("WallMaterial"),
                Boxes: new[] { Res("BoxMaterial") },
                Player: Res("PlayerMaterial"),
                Floor: Res("FloorMaterial"),
                Goal: Res("GoalMaterial")),
            new WorldTheme(
                Name: "Verhuisdag",
                Wall: Res("MovingDay.WallMaterial"),
                Boxes: new[] { Res("MovingDay.BoxMaterial"), Res("MovingDay.TornBoxMaterial") },
                Player: Res("MovingDay.PlayerMaterial"),
                Floor: Res("MovingDay.FloorMaterial"),
                Goal: Res("MovingDay.GoalMaterial")),
        };

        var viewModel = new MainViewModel(new WorldLoader(online, local), renderer, pieces, themes);
        new MainWindow { DataContext = viewModel }.Show();

        await viewModel.LoadWorldsAsync();
    }
}