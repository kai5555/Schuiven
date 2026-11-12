using System.Collections.ObjectModel;
using System.Windows.Input;
using Schuiven.Game.Worlds;
using Schuiven.Generation;
using Schuiven.Wpf.Mvvm;

namespace Project2.ViewModels;

// Dashboard: choose a generator and its settings, start as many runs as you like (they run in parallel),
// follow and stop each one, and see every world they found
public class GeneratorViewModel : ViewModelBase
{
    private int _runCount;

    public GeneratorViewModel(IReadOnlyList<IGeneratorFactory> factories)
    {
        if (factories.Count == 0)
            throw new ArgumentException("At least one generator is needed.", nameof(factories));

        Factories = factories;
        _selectedFactory = factories[0];
        _parameters = _selectedFactory.CreateParameters();

        StartCommand = new RelayCommand(async () => await StartAsync());
        StopAllCommand = new RelayCommand(StopAll, () => Runs.Any(r => r.IsRunning));
        OpenInSolverCommand = new RelayCommand(OpenInSolver, () => SelectedWorld is not null);
    }

    // Raised when the user wants to see and replay a found world in the solver tab
    public event Action<WorldDefinition>? OpenRequested;

    // ---------- Generator and settings ----------

    public IReadOnlyList<IGeneratorFactory> Factories { get; }

    private IGeneratorFactory _selectedFactory;
    public IGeneratorFactory SelectedFactory
    {
        get => _selectedFactory;
        set
        {
            if (value is null) return; // a ComboBox can briefly pass null
            if (SetProperty(ref _selectedFactory, value))
                Parameters = value.CreateParameters();
        }
    }

    // Read when Start is clicked: changing them afterwards does not affect runs already started
    private IReadOnlyList<GeneratorParameter> _parameters;
    public IReadOnlyList<GeneratorParameter> Parameters
    {
        get => _parameters;
        private set => SetProperty(ref _parameters, value);
    }

    // ---------- Runs ----------

    public ObservableCollection<GeneratorRunViewModel> Runs { get; } = new();

    public ICommand StartCommand { get; }
    public ICommand StopAllCommand { get; }

    // ---------- Found worlds ----------

    public ObservableCollection<GeneratedWorld> FoundWorlds { get; } = new();

    private GeneratedWorld? _selectedWorld;
    public GeneratedWorld? SelectedWorld
    {
        get => _selectedWorld;
        set
        {
            if (SetProperty(ref _selectedWorld, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }

    public ICommand OpenInSolverCommand { get; }

    // ---------- Actions ----------

    private async Task StartAsync()
    {
        // The settings are copied into the generator here, on the UI thread
        var run = new GeneratorRunViewModel(++_runCount, _selectedFactory.Create(Parameters));
        Runs.Insert(0, run);

        var result = await run.RunAsync();
        if (result is not null)
        {
            FoundWorlds.Insert(0, result);
            SelectedWorld = result;
        }
    }

    private void StopAll()
    {
        foreach (var run in Runs)
            run.Stop();
    }

    private void OpenInSolver()
    {
        if (SelectedWorld is null) return;

        var name = $"Gegenereerd {SelectedWorld.FoundAt:HH:mm:ss} (score {SelectedWorld.Evaluation.Score:0})";
        OpenRequested?.Invoke(SelectedWorld.Candidate.ToDefinition(name));
    }
}