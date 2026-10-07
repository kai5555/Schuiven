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

        var viewModel = new MainViewModel(new MongoWorldRepository(connectionString));
        new MainWindow { DataContext = viewModel }.Show();

        await viewModel.LoadWorldsAsync();
    }
}