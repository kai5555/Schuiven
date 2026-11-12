using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using Schuiven.Data;
using Schuiven.Game.Model;
using Schuiven.Game.Worlds;
using Schuiven.Solving;
using Schuiven.Wpf.Mvvm;
using Schuiven.Wpf.Rendering;
using Project2.Services;

namespace Project2.ViewModels;

// Solver demo: pick a world and a solver, search in the background, then replay the solution
public class SolverViewModel : ViewModelBase
{
    private const int DefaultMaxStates = 1_000_000;
    private const int MaxStatesCeiling = 10_000_000; // roughly 800 MB of states; more risks running out of memory

    private readonly WorldLoader _worldLoader;
    private readonly WorldRenderer _renderer;
    private readonly AnimatedPieces _pieces;
    private readonly WorldTheme _theme;
    private readonly DispatcherTimer _playTimer = new();
    private readonly IFileDialogService _dialogs;

    private World? _world;                        // the world on screen, used to replay the moves
    private IReadOnlyList<Direction> _moves = []; // the solution found last
    private CancellationTokenSource? _cancellation;

    public SolverViewModel(WorldLoader worldLoader, IReadOnlyList<ISolver> solvers,
                           WorldRenderer renderer, AnimatedPieces pieces, WorldTheme theme,
                           IFileDialogService dialogs)
    {
        if (solvers.Count == 0)
            throw new ArgumentException("At least one solver is needed.", nameof(solvers));

        _worldLoader = worldLoader;
        Solvers = solvers;
        _selectedSolver = solvers[0];
        _renderer = renderer;
        _pieces = pieces;
        _theme = theme;
        _dialogs = dialogs;

        SolveCommand = new RelayCommand(async () => await SolveAsync(), () => _world is not null && !IsSolving);
        StopCommand = new RelayCommand(() => _cancellation?.Cancel(), () => IsSolving);
        PlayCommand = new RelayCommand(TogglePlay, () => _moves.Count > 0 && !IsSolving);
        StepForwardCommand = new RelayCommand(() => { StopPlaying(); StepForward(); },
                                              () => StepIndex < _moves.Count && !IsSolving);
        StepBackCommand = new RelayCommand(() => { StopPlaying(); ShowStep(StepIndex - 1); },
                                           () => StepIndex > 0 && !IsSolving);
        ToStartCommand = new RelayCommand(() => { StopPlaying(); ShowStep(0); },
                                          () => StepIndex > 0 && !IsSolving);
        LoadFromFileCommand = new RelayCommand(async () => await LoadFromFileAsync(), () => !IsSolving);

        _playTimer.Interval = TimeSpan.FromMilliseconds(_playDelay);
        _playTimer.Tick += (_, _) =>
        {
            StepForward();
            if (StepIndex >= _moves.Count)
                StopPlaying();
        };
    }

    // ---------- Worlds ----------

    public ObservableCollection<WorldDefinition> Worlds { get; } = new();

    private WorldDefinition? _selectedWorld;
    public WorldDefinition? SelectedWorld
    {
        get => _selectedWorld;
        set
        {
            if (SetProperty(ref _selectedWorld, value))
                ShowWorld();
        }
    }

    private string _statusMessage = "Werelden laden...";
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    // ---------- Solver and limit ----------

    public IReadOnlyList<ISolver> Solvers { get; }

    private ISolver _selectedSolver;
    public ISolver SelectedSolver
    {
        get => _selectedSolver;
        set
        {
            if (value is not null) // a ComboBox can briefly pass null
                SetProperty(ref _selectedSolver, value);
        }
    }

    private int _maxStates = DefaultMaxStates;
    public int MaxStates
    {
        get => _maxStates;
        set => SetProperty(ref _maxStates, Math.Clamp(value, 1, MaxStatesCeiling));
    }

    private double _maxSeconds = 10;
    public double MaxSeconds
    {
        get => _maxSeconds;
        set => SetProperty(ref _maxSeconds, value);
    }

    private bool _isSolving;
    public bool IsSolving
    {
        get => _isSolving;
        private set
        {
            if (SetProperty(ref _isSolving, value))
            {
                OnPropertyChanged(nameof(IsIdle));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    // While searching, the world and the settings cannot change
    public bool IsIdle => !IsSolving;

    public ICommand SolveCommand { get; }
    public ICommand StopCommand { get; }

    // ---------- Result ----------

    private string _resultMessage = "";
    public string ResultMessage
    {
        get => _resultMessage;
        private set => SetProperty(ref _resultMessage, value);
    }

    private string _elapsedText = "";
    public string ElapsedText
    {
        get => _elapsedText;
        private set => SetProperty(ref _elapsedText, value);
    }

    private string _exploredText = "";
    public string ExploredText
    {
        get => _exploredText;
        private set => SetProperty(ref _exploredText, value);
    }

    private string _movesText = "";
    public string MovesText
    {
        get => _movesText;
        private set => SetProperty(ref _movesText, value);
    }

    // ---------- Playback ----------

    private int _stepIndex;
    public int StepIndex
    {
        get => _stepIndex;
        private set => SetProperty(ref _stepIndex, value);
    }

    private string _stepText = "";
    public string StepText
    {
        get => _stepText;
        private set => SetProperty(ref _stepText, value);
    }

    private bool _isPlaying;
    public bool IsPlaying
    {
        get => _isPlaying;
        private set
        {
            if (SetProperty(ref _isPlaying, value))
                OnPropertyChanged(nameof(PlayButtonText));
        }
    }

    public string PlayButtonText => IsPlaying ? "Pauze" : "Automatisch afspelen";

    private double _playDelay = 400;
    public double PlayDelay
    {
        get => _playDelay;
        set
        {
            if (SetProperty(ref _playDelay, value))
                _playTimer.Interval = TimeSpan.FromMilliseconds(value);
        }
    }

    public ICommand PlayCommand { get; }
    public ICommand StepForwardCommand { get; }
    public ICommand StepBackCommand { get; }
    public ICommand ToStartCommand { get; }

    // ---------- 3D scene ----------

    private Model3D _staticScene = new Model3DGroup();
    public Model3D StaticScene
    {
        get => _staticScene;
        private set => SetProperty(ref _staticScene, value);
    }

    public Model3D Pieces => _pieces.Group;

    // ---------- Loading ----------

    public async Task LoadWorldsAsync()
    {
        StatusMessage = "Werelden laden...";
        var result = await _worldLoader.LoadAsync();

        Worlds.Clear();
        foreach (var world in result.Worlds)
            Worlds.Add(world);

        StatusMessage = result.Source switch
        {
            WorldSource.Online => $"{result.Worlds.Count} werelden geladen uit de databank.",
            WorldSource.Local => "De databank is niet bereikbaar: de lokale werelden zijn geladen.",
            _ => "Er konden geen werelden geladen worden."
        };

        SelectedWorld = Worlds.FirstOrDefault();
    }

    // A world from the generator: added to the list and shown, unless a search is running
    public void ShowGeneratedWorld(WorldDefinition definition)
    {
        Worlds.Add(definition);
        if (!IsSolving)
            SelectedWorld = definition;
    }

    public ICommand LoadFromFileCommand { get; }

    // Adds the worlds from a saved file (same format as worlds.json) to the list
    private async Task LoadFromFileAsync()
    {
        var path = _dialogs.AskOpenPath();
        if (path is null)
            return; // cancelled

        try
        {
            var worlds = await new FileWorldRepository(path).GetWorldsAsync();

            // Valid JSON is not enough: every world needs a map that fits its size
            if (worlds.Count == 0 || worlds.Any(w => !IsValid(w)))
            {
                StatusMessage = $"{System.IO.Path.GetFileName(path)} bevat geen geldige werelden. " +
                                "Kies een bestand dat je in het tabblad Generator bewaard hebt.";
                return;
            }

            foreach (var world in worlds)
                Worlds.Add(world);

            StatusMessage = $"{worlds.Count} wereld(en) geladen uit {System.IO.Path.GetFileName(path)}.";
            if (!IsSolving)
                SelectedWorld = worlds[0];
        }
        catch (System.Text.Json.JsonException)
        {
            StatusMessage = $"{System.IO.Path.GetFileName(path)} is geen geldig wereldenbestand.";
        }
        catch (Exception ex)
        {
            // Anything else (file locked, no access, ...) must never crash the app either
            StatusMessage = $"Laden mislukt: {ex.Message}";
        }
    }

    // A map has one line per row (Width lines), each exactly Length cells long
    private static bool IsValid(WorldDefinition world)
    {
        if (string.IsNullOrWhiteSpace(world.Name) || world.Length <= 0 || world.Width <= 0
            || string.IsNullOrEmpty(world.Map))
            return false;

        var rows = world.Map.Replace("\r", "").Split('\n');
        return rows.Length == world.Width && rows.All(row => row.Length == world.Length);
    }

    // New world chosen: show it at its start, forget the previous solution
    private void ShowWorld()
    {
        StopPlaying();
        _moves = [];
        StepIndex = 0;
        ElapsedText = ExploredText = MovesText = "";

        if (_selectedWorld is null)
        {
            _world = null;
            ResultMessage = "";
        }
        else
        {
            _world = WorldParser.Parse(_selectedWorld);
            StaticScene = _renderer.BuildStatic(_world, _theme);
            _pieces.Build(_world, _theme);
            ResultMessage = "Klik op Oplossen om een oplossing te zoeken.";
        }

        RefreshStepInfo();
    }

    // ---------- Solving ----------

    private async Task SolveAsync()
    {
        if (_selectedWorld is null) return;

        StopPlaying();
        _moves = [];
        ShowStep(0);

        var solver = _selectedSolver;
        var limits = new SolverLimits(MaxStates, TimeSpan.FromSeconds(MaxSeconds));
        var world = WorldParser.Parse(_selectedWorld); // its own copy: the search never touches the world on screen

        _cancellation = new CancellationTokenSource();
        var token = _cancellation.Token;
        IsSolving = true;
        ResultMessage = $"{solver.Name} is aan het zoeken...";
        ElapsedText = ExploredText = MovesText = "";

        try
        {
            // The search runs on a background thread, so the window keeps responding
            var result = await Task.Run(() => solver.Solve(world, limits, token));
            ShowResult(result, limits);
        }
        catch (Exception ex)
        {
            ResultMessage = $"Het zoeken liep fout: {ex.Message}";
        }
        finally
        {
            _cancellation.Dispose();
            _cancellation = null;
            IsSolving = false;
        }
    }

    private void ShowResult(SolverResult result, SolverLimits limits)
    {
        _moves = result.Moves;
        ElapsedText = $"Rekentijd: {result.Elapsed.TotalMilliseconds:N0} ms";
        ExploredText = $"Bekeken toestanden: {result.ExploredStates:N0}";
        MovesText = result.IsSolved ? $"Lengte van de oplossing: {_moves.Count} zetten" : "";

        ResultMessage = result.Outcome switch
        {
            SolverOutcome.Solved when _moves.Count == 0 => "De speler staat al in de doelkolom.",
            SolverOutcome.Solved => "Oplossing gevonden. Speel ze af met de knoppen hieronder.",
            SolverOutcome.NoSolution => "Deze wereld is niet oplosbaar: alle bereikbare toestanden zijn geprobeerd.",
            SolverOutcome.LimitReached =>
                $"Geen oplossing gevonden binnen de grens van {limits.MaxStates:N0} toestanden of " +
                $"{limits.MaxTime.TotalSeconds:N0} seconden. Er kan wel een oplossing bestaan: verhoog de grens om verder te zoeken.",
            SolverOutcome.Cancelled => "Het zoeken is gestopt.",
            _ => ""
        };

        RefreshStepInfo();
    }

    // ---------- Playback ----------

    // One move further, animated like in the game
    private void StepForward()
    {
        if (_world is null || StepIndex >= _moves.Count) return;

        _world.TryMove(_moves[StepIndex]);
        _pieces.MoveTo(_world);
        StepIndex++;
        RefreshStepInfo();
    }

    // Jumps to the position after 'step' moves: replays them from the start, without animation
    private void ShowStep(int step)
    {
        if (_world is null) return;

        _world.Restart();
        for (int i = 0; i < step; i++)
            _world.TryMove(_moves[i]);

        _pieces.SnapTo(_world);
        StepIndex = step;
        RefreshStepInfo();
    }

    private void TogglePlay()
    {
        if (IsPlaying)
        {
            StopPlaying();
            return;
        }

        if (StepIndex >= _moves.Count)
            ShowStep(0); // at the end: play again from the start

        IsPlaying = true;
        _playTimer.Start();
    }

    private void StopPlaying()
    {
        _playTimer.Stop();
        IsPlaying = false;
    }

    private void RefreshStepInfo()
    {
        StepText = _moves.Count == 0
            ? ""
            : StepIndex == 0
                ? $"Start (0 van {_moves.Count} zetten)"
                : $"Zet {StepIndex} van {_moves.Count}: {Describe(_moves[StepIndex - 1])}";

        CommandManager.InvalidateRequerySuggested(); // the playback buttons re-check CanExecute
    }

    private static string Describe(Direction direction) => direction switch
    {
        Direction.Up => "omhoog",
        Direction.Down => "omlaag",
        Direction.Left => "links",
        _ => "rechts"
    };
}