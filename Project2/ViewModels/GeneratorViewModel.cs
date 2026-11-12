using System.Collections.ObjectModel;
using System.Windows.Input;
using Schuiven.Game.Worlds;
using Schuiven.Generation;
using Schuiven.Wpf.Mvvm;

namespace Project2.ViewModels;

// Dashboard, first version: pick a generator, adjust its settings, start and stop it,
// follow its progress and see the worlds it found
public class GeneratorViewModel : ViewModelBase
{
    private CancellationTokenSource? _cancellation;

    public GeneratorViewModel(IReadOnlyList<IGeneratorFactory> factories)
    {
        if (factories.Count == 0)
            throw new ArgumentException("At least one generator is needed.", nameof(factories));

        Factories = factories;
        _selectedFactory = factories[0];
        _parameters = _selectedFactory.CreateParameters();

        StartCommand = new RelayCommand(async () => await StartAsync(), () => !IsRunning);
        StopCommand = new RelayCommand(() => _cancellation?.Cancel(), () => IsRunning);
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

    private IReadOnlyList<GeneratorParameter> _parameters;
    public IReadOnlyList<GeneratorParameter> Parameters
    {
        get => _parameters;
        private set => SetProperty(ref _parameters, value);
    }

    // ---------- Running ----------

    private bool _isRunning;
    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (SetProperty(ref _isRunning, value))
            {
                OnPropertyChanged(nameof(IsIdle));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    // While running, the generator and its settings cannot change
    public bool IsIdle => !IsRunning;

    public ICommand StartCommand { get; }
    public ICommand StopCommand { get; }

    // ---------- Progress ----------

    private string _statusText = "Kies een generator en klik op Start.";
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    private string _iterationText = "";
    public string IterationText
    {
        get => _iterationText;
        private set => SetProperty(ref _iterationText, value);
    }

    private string _restartText = "";
    public string RestartText
    {
        get => _restartText;
        private set => SetProperty(ref _restartText, value);
    }

    private string _currentScoreText = "";
    public string CurrentScoreText
    {
        get => _currentScoreText;
        private set => SetProperty(ref _currentScoreText, value);
    }

    private string _bestScoreText = "";
    public string BestScoreText
    {
        get => _bestScoreText;
        private set => SetProperty(ref _bestScoreText, value);
    }

    private string _elapsedText = "";
    public string ElapsedText
    {
        get => _elapsedText;
        private set => SetProperty(ref _elapsedText, value);
    }
    private string _detailText = "";
    public string DetailText
    {
        get => _detailText;
        private set => SetProperty(ref _detailText, value);
    }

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
        // The settings are read here, on the UI thread, before the work moves to the background
        var generator = _selectedFactory.Create(Parameters);

        _cancellation = new CancellationTokenSource();
        var token = _cancellation.Token;
        IsRunning = true;
        StatusText = $"{generator.Name} is aan het zoeken...";

        // Progress<T> is created on the UI thread, so its reports arrive there too
        var progress = new Progress<GeneratorProgress>(ShowProgress);

        try
        {
            var result = await Task.Run(() => generator.Generate(progress, token));
            bool stopped = token.IsCancellationRequested;

            if (result is null)
            {
                StatusText = stopped
                    ? "Gestopt voor er een oplosbare wereld gevonden werd."
                    : "Geen oplosbare wereld gevonden. Probeer minder muren of dozen in de startwereld.";
            }
            else
            {
                FoundWorlds.Insert(0, result);
                SelectedWorld = result;
                StatusText = $"{(stopped ? "Gestopt" : "Klaar")}: beste wereld met score " +
                             $"{result.Evaluation.Score:0.0} staat bovenaan in het overzicht.";
            }
        }
        catch (Exception ex)
        {
            StatusText = $"Het genereren liep fout: {ex.Message}";
        }
        finally
        {
            _cancellation.Dispose();
            _cancellation = null;
            IsRunning = false;
        }
    }

    private void ShowProgress(GeneratorProgress report)
    {
        IterationText = $"Beoordeelde werelden: {report.Iteration:N0}";
        RestartText = report.Restart > 0 ? $"Herstart: {report.Restart}" : "";
        DetailText = report.Detail ?? "";
        CurrentScoreText = $"Huidige score: {report.CurrentScore:0.0}";
        BestScoreText = $"Beste score: {report.BestScore:0.0}";
        ElapsedText = $"Verstreken tijd: {report.Elapsed:mm\\:ss}";
    }

    private void OpenInSolver()
    {
        if (SelectedWorld is null) return;

        var name = $"Gegenereerd {SelectedWorld.FoundAt:HH:mm:ss} (score {SelectedWorld.Evaluation.Score:0})";
        OpenRequested?.Invoke(SelectedWorld.Candidate.ToDefinition(name));
    }
}