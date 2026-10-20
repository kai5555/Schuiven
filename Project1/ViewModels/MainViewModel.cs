using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Project1.Rendering;
using Schuiven.Data;
using Schuiven.Game.Model;
using Schuiven.Game.Worlds;

namespace Project1.ViewModels;

public class MainViewModel : ViewModelBase
{
    // ---------- World data ----------

    private readonly WorldLoader _worldLoader;
    public ObservableCollection<WorldDefinition> Worlds { get; } = new();

    private string _statusMessage = "Werelden laden...";
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    // ---------- Game ----------

    private readonly WorldRenderer _renderer;
    public IReadOnlyList<WorldTheme> Themes { get; }
    private WorldTheme _selectedTheme;
    public WorldTheme SelectedTheme
    {
        get => _selectedTheme;
        set
        {
            if (value is null) return; 
            if (SetProperty(ref _selectedTheme, value))
                RefreshWorld(); 
        }
    }
    private GameSession? _session;

    private Model3D _staticScene = new Model3DGroup();
    public Model3D StaticScene
    {
        get => _staticScene;
        private set => SetProperty(ref _staticScene, value);
    }

    private Model3D _dynamicScene = new Model3DGroup();
    public Model3D DynamicScene
    {
        get => _dynamicScene;
        private set => SetProperty(ref _dynamicScene, value);
    }

    // Bound two-way to the world list: reading shows progress, setting chooses a world
    public int CurrentLevelIndex
    {
        get => _session?.LevelIndex ?? -1;
        set
        {
            if (_session is null || value < 0 || value == _session.LevelIndex) return;

            _session.GoToWorld(value);
            RefreshWorld();
        }
    }

    public string LevelText => _session is null
        ? ""
        : $"Wereld {_session.LevelIndex + 1} van {_session.LevelCount}: {_session.CurrentWorld.Name}";

    public string GameMessage => _session switch
    {
        null => "",
        { IsFinished: true } => "Proficiat, je hebt alle werelden uitgespeeld!",
        { CanGoToNextWorld: true } => "Gewonnen! Druk op Enter voor de volgende wereld.",
        _ => "Bereik de gele kolom rechts om te winnen."
    };

    public ICommand MoveUpCommand { get; }
    public ICommand MoveDownCommand { get; }
    public ICommand MoveLeftCommand { get; }
    public ICommand MoveRightCommand { get; }
    public ICommand RestartCommand { get; }
    public ICommand NextWorldCommand { get; }

    // ---------- Lights ----------

    private const double DefaultAmbient = 64;
    private const double DefaultDirectional = 255;

    private readonly AmbientLight _ambientLight = new(Color.FromRgb(64, 64, 64));
    private readonly DirectionalLight _directionalLight = new(Colors.White, new Vector3D(-1, -2, -3));

    public Model3DGroup Lights { get; } = new();

    private double _ambientIntensity = DefaultAmbient;
    public double AmbientIntensity
    {
        get => _ambientIntensity;
        set
        {
            if (SetProperty(ref _ambientIntensity, value))
                _ambientLight.Color = Gray(value);
        }
    }

    private double _directionalIntensity = DefaultDirectional;
    public double DirectionalIntensity
    {
        get => _directionalIntensity;
        set
        {
            if (SetProperty(ref _directionalIntensity, value))
                _directionalLight.Color = Gray(value);
        }
    }

    // The sun as two angles: around the level (0 = from the camera side, 90 = from the right)
    // and height above the horizon. The defaults match the original direction (-1, -2, -3).
    private const double DefaultSunAngle = 18;
    private const double DefaultSunHeight = 32;

    private double _sunAngle = DefaultSunAngle;
    public double SunAngle
    {
        get => _sunAngle;
        set
        {
            if (SetProperty(ref _sunAngle, value))
                UpdateSunDirection();
        }
    }

    private double _sunHeight = DefaultSunHeight;
    public double SunHeight
    {
        get => _sunHeight;
        set
        {
            if (SetProperty(ref _sunHeight, value))
                UpdateSunDirection();
        }
    }

    private void UpdateSunDirection()
    {
        double angle = _sunAngle * Math.PI / 180;
        double height = _sunHeight * Math.PI / 180;

        // Points from the level towards the sun; the light travels the opposite way
        var towardsSun = new Vector3D(
            Math.Cos(height) * Math.Sin(angle),
            Math.Sin(height),
            Math.Cos(height) * Math.Cos(angle));

        _directionalLight.Direction = -towardsSun;
    }

    public ICommand ResetLightsCommand { get; }

    // ---------- Constructor ----------

    public MainViewModel(WorldLoader worldLoader, WorldRenderer renderer, IReadOnlyList<WorldTheme> themes)
    {
        if (themes.Count == 0)
            throw new ArgumentException("At least one theme is needed.", nameof(themes));

        _worldLoader = worldLoader;
        _renderer = renderer;
        Themes = themes;
        _selectedTheme = themes[0];

        Lights.Children.Add(_ambientLight);
        Lights.Children.Add(_directionalLight);
        UpdateSunDirection();

        ResetLightsCommand = new RelayCommand(() =>
        {
            AmbientIntensity = DefaultAmbient;
            DirectionalIntensity = DefaultDirectional;
            SunAngle = DefaultSunAngle;
            SunHeight = DefaultSunHeight;
        });

        MoveUpCommand = new RelayCommand(() => Move(Direction.Up), () => _session is not null);
        MoveDownCommand = new RelayCommand(() => Move(Direction.Down), () => _session is not null);
        MoveLeftCommand = new RelayCommand(() => Move(Direction.Left), () => _session is not null);
        MoveRightCommand = new RelayCommand(() => Move(Direction.Right), () => _session is not null);
        RestartCommand = new RelayCommand(Restart, () => _session is not null);
        NextWorldCommand = new RelayCommand(GoToNextWorld, () => _session is { CanGoToNextWorld: true });
    }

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
            WorldSource.Local => "De online databank is niet bereikbaar. Je speelt met de lokale werelden.",
            _ => "Er konden geen werelden geladen worden."
        };

        if (result.Worlds.Count > 0)
        {
            _session = new GameSession(result.Worlds);
            RefreshWorld();
            CommandManager.InvalidateRequerySuggested(); // buttons re-check CanExecute now that a game exists
        }
    }

    // ---------- Game actions ----------

    private void Move(Direction direction)
    {
        if (_session is null) return;

        if (_session.Move(direction) != MoveResult.Blocked)
            RefreshPieces();
    }

    private void Restart()
    {
        if (_session is null) return;

        _session.Restart();
        RefreshPieces();
    }

    private void GoToNextWorld()
    {
        if (_session is not { CanGoToNextWorld: true }) return;

        _session.GoToNextWorld();
        RefreshWorld();
    }

    // New world: rebuild everything and update the level info
    private void RefreshWorld()
    {
        if (_session is null) return;

        StaticScene = _renderer.BuildStatic(_session.CurrentWorld, _selectedTheme);
        RefreshPieces();
        OnPropertyChanged(nameof(LevelText));
        OnPropertyChanged(nameof(CurrentLevelIndex));
    }

    // Same world, pieces moved: only rebuild boxes and player
    private void RefreshPieces()
    {
        if (_session is null) return;

        DynamicScene = _renderer.BuildDynamic(_session.CurrentWorld, _selectedTheme);
        OnPropertyChanged(nameof(GameMessage));
    }

    private static Color Gray(double value)
    {
        byte v = (byte)Math.Clamp(value, 0, 255);
        return Color.FromRgb(v, v, v);
    }
}