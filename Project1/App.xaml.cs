using System.IO;
using System.Windows;
using DotNetEnv;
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

        var viewModel = new MainViewModel(new WorldLoader(online, local));
        new MainWindow { DataContext = viewModel }.Show();

        await viewModel.LoadWorldsAsync();
    }
}