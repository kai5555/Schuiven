using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Schuiven.Wpf.Mvvm;
using Schuiven.Wpf.Rendering;
using Schuiven.Data;
using Schuiven.Game.Model;
using Schuiven.Game.Worlds;
using Schuiven.Wpf.Services;

namespace Project1.ViewModels;

public class MainViewModel : ViewModelBase
{
    // ---------- World data ----------

    private readonly IWorldLoader _worldLoader;
    public ObservableCollection<WorldDefinition> Worlds { get; } = new();

    private string _statusMessage = "Werelden laden...";
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    private WorldSource _worldSource = WorldSource.None;
    private bool _isLoading;

    // Shown while playing without the online database, and not while a load is busy
    public bool IsOffline => _worldSource != WorldSource.Online && !_isLoading;

    public ICommand ReconnectCommand { get; }
    private readonly IFileDialogService _dialogs;
    public ICommand LoadFromFileCommand { get; }

    // ---------- Game ----------

    private readonly IWorldRenderer _renderer;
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

    private readonly IAnimatedPieces _pieces;

    // Boxes and player: one long-lived group whose models are animated
    public Model3D Pieces => _pieces.Group;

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

    // For the banner over the 3D view: shown as soon as the current world is won
    public bool IsWon => _session?.CurrentWorld.IsWon == true;

    public string WinTitle => _session is { IsFinished: true }
        ? "Alle werelden uitgespeeld!"
        : "Gewonnen!";

    public string WinHint => _session is { IsFinished: true }
        ? "Klik op een wereld in de lijst om er nog een te spelen, of druk op R om opnieuw te beginnen."
        : "Druk op Enter voor de volgende wereld, of op R om deze opnieuw te spelen.";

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

    // ---------- Lamp above the player (point or spot light) ----------

    private const double DefaultLampIntensity = 255;
    private const double DefaultSpotAngle = 40;
    private const double PointLampHeight = 1.5;
    private const double SpotLampHeight = 3;

    // Light gets weaker with distance: intensity / (1 + 0.1 * distance²)
    private readonly PointLight _pointLight = new(Colors.White, new Point3D())
    {
        Range = 8,
        QuadraticAttenuation = 0.1
    };

    // A cone pointing straight down; outside the outer cone there is no light
    private readonly SpotLight _spotLight = new(Colors.White, new Point3D(), new Vector3D(0, -1, 0),
                                                DefaultSpotAngle, DefaultSpotAngle / 2)
    {
        Range = 10,
        QuadraticAttenuation = 0.05
    };

    public IReadOnlyList<LampOption> LampOptions { get; } = new[]
    {
        new LampOption("Uit", LampKind.Off),
        new LampOption("Puntlicht (straalt in alle richtingen)", LampKind.Point),
        new LampOption("Spotlicht (lichtkegel naar beneden)", LampKind.Spot),
    };

    private LampOption _selectedLamp;
    public LampOption SelectedLamp
    {
        get => _selectedLamp;
        set
        {
            if (value is null) return; // a ComboBox can briefly pass null
            if (SetProperty(ref _selectedLamp, value))
                UpdateLamp();
        }
    }

    private double _lampIntensity = DefaultLampIntensity;
    public double LampIntensity
    {
        get => _lampIntensity;
        set
        {
            if (SetProperty(ref _lampIntensity, value))
            {
                _pointLight.Color = Gray(value);
                _spotLight.Color = Gray(value);
            }
        }
    }

    private double _spotAngle = DefaultSpotAngle;
    public double SpotAngle
    {
        get => _spotAngle;
        set
        {
            if (SetProperty(ref _spotAngle, value))
            {
                _spotLight.OuterConeAngle = value;
                _spotLight.InnerConeAngle = value / 2; // full light inside, fading out towards the edge
            }
        }
    }

    // Puts the chosen lamp in the scene (or none) and places it above the player
    private void UpdateLamp()
    {
        Lights.Children.Remove(_pointLight);
        Lights.Children.Remove(_spotLight);

        if (_selectedLamp.Kind == LampKind.Point)
            Lights.Children.Add(_pointLight);
        else if (_selectedLamp.Kind == LampKind.Spot)
            Lights.Children.Add(_spotLight);

        MoveLampToPlayer();
    }

    private void MoveLampToPlayer()
    {
        if (_session is null) return;

        var player = _session.CurrentWorld.Player;
        _pointLight.Position = WorldRenderer.CellCentre(player, PointLampHeight);
        _spotLight.Position = WorldRenderer.CellCentre(player, SpotLampHeight);
    }

    public ICommand ResetLightsCommand { get; }

    // ---------- Camera ----------

    // The overview: the whole 16 x 9 grid from the front and above
    private static readonly Point3D OverviewPosition = new(7.5, 16, 22);
    private static readonly Vector3D OverviewLookDirection = new(0, -16, -18);

    // Third person: behind the player on the left, looking right towards the goal column,
    // a little ahead of the player
    private static readonly Vector3D ThirdPersonOffset = new(-4.5, 3.5, 0);
    private static readonly Vector3D ThirdPersonLookDirection = new(6, -3.5, 0);

    public IReadOnlyList<CameraOption> CameraOptions { get; } = new[]
    {
        new CameraOption("Overzicht (vrij draaien, zoomen en verplaatsen)", CameraKind.Overview),
        new CameraOption("Derde persoon (volgt de speler, vast)", CameraKind.ThirdPerson),
    };

    private CameraOption _selectedCamera;
    public CameraOption SelectedCamera
    {
        get => _selectedCamera;
        set
        {
            if (value is null) return; // a ComboBox can briefly pass null
            if (SetProperty(ref _selectedCamera, value))
            {
                OnPropertyChanged(nameof(IsFreeCamera));
                UpdateCamera();
            }
        }
    }

    // Bound to the Helix mouse controls: only the overview can be rotated, zoomed and panned
    public bool IsFreeCamera => _selectedCamera.Kind == CameraKind.Overview;

    // Where the camera should be; the view applies it. LookDirection is always set first,
    // so the view can react to CameraPosition and read both.
    private Vector3D _cameraLookDirection = OverviewLookDirection;
    public Vector3D CameraLookDirection
    {
        get => _cameraLookDirection;
        private set => SetProperty(ref _cameraLookDirection, value);
    }

    private Point3D _cameraPosition = OverviewPosition;
    public Point3D CameraPosition
    {
        get => _cameraPosition;
        private set => SetProperty(ref _cameraPosition, value);
    }

    private void UpdateCamera()
    {
        if (IsFreeCamera)
        {
            CameraLookDirection = OverviewLookDirection;
            CameraPosition = OverviewPosition;
        }
        else if (_session is not null)
        {
            var player = WorldRenderer.CellCentre(_session.CurrentWorld.Player, 0);
            CameraLookDirection = ThirdPersonLookDirection;
            CameraPosition = player + ThirdPersonOffset;
        }
    }

    // In third person the camera looks right (towards the goal), so the arrows follow that view:
    // up = forward (one column right), down = back, left and right = sideways (one row up or down)
    private Direction FromCameraView(Direction pressed) => IsFreeCamera ? pressed : pressed switch
    {
        Direction.Up => Direction.Right,
        Direction.Down => Direction.Left,
        Direction.Left => Direction.Up,
        Direction.Right => Direction.Down,
        _ => pressed
    };

    // ---------- Constructor ----------

    public MainViewModel(IWorldLoader worldLoader, IWorldRenderer renderer, IAnimatedPieces pieces,
                         IReadOnlyList<WorldTheme> themes, IFileDialogService dialogs)
    {
        if (themes.Count == 0)
            throw new ArgumentException("At least one theme is needed.", nameof(themes));

        _worldLoader = worldLoader;
        _renderer = renderer;
        _pieces = pieces;
        Themes = themes;
        _selectedTheme = themes[0];
        _dialogs = dialogs;

        Lights.Children.Add(_ambientLight);
        Lights.Children.Add(_directionalLight);
        UpdateSunDirection();
        _selectedLamp = LampOptions[0];

        _selectedCamera = CameraOptions[0];

        ResetLightsCommand = new RelayCommand(() =>
        {
            AmbientIntensity = DefaultAmbient;
            DirectionalIntensity = DefaultDirectional;
            SunAngle = DefaultSunAngle;
            SunHeight = DefaultSunHeight;
            LampIntensity = DefaultLampIntensity;
            SpotAngle = DefaultSpotAngle;
            SelectedLamp = LampOptions[0];
        });

        MoveUpCommand = new RelayCommand(() => Move(Direction.Up), () => _session is not null);
        MoveDownCommand = new RelayCommand(() => Move(Direction.Down), () => _session is not null);
        MoveLeftCommand = new RelayCommand(() => Move(Direction.Left), () => _session is not null);
        MoveRightCommand = new RelayCommand(() => Move(Direction.Right), () => _session is not null);
        RestartCommand = new RelayCommand(Restart, () => _session is not null);
        NextWorldCommand = new RelayCommand(GoToNextWorld, () => _session is { CanGoToNextWorld: true });
        ReconnectCommand = new RelayCommand(async () => await ReconnectAsync(), () => IsOffline);
        LoadFromFileCommand = new RelayCommand(async () => await LoadFromFileAsync());
    }

    // ---------- Loading ----------

    public async Task LoadWorldsAsync()
    {
        _isLoading = true;
        OnPropertyChanged(nameof(IsOffline)); // no reconnect button while the first load is busy
        StatusMessage = "Werelden laden...";

        var result = await _worldLoader.LoadAsync();

        _isLoading = false;
        ApplyWorlds(result);
    }

    // Tries the online database again. Only when it answers are its worlds loaded
    // (starting from the first one); otherwise the current game simply goes on.
    private async Task ReconnectAsync()
    {
        _isLoading = true;
        OnPropertyChanged(nameof(IsOffline)); // hide the button while trying
        StatusMessage = "Opnieuw verbinden met de databank...";

        var result = await _worldLoader.LoadAsync();

        _isLoading = false;

        if (result.Source == WorldSource.Online || _session is null)
        {
            ApplyWorlds(result);
            if (result.Source == WorldSource.Online)
                StatusMessage = $"Verbonden: {result.Worlds.Count} werelden geladen uit de databank. Je begint bij de eerste wereld.";
        }
        else
        {
            StatusMessage = "De online databank is nog steeds niet bereikbaar. Je speelt verder met de lokale werelden.";
            OnPropertyChanged(nameof(IsOffline));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    private void ApplyWorlds(WorldLoadResult result)
    {
        _worldSource = result.Source;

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
        }

        OnPropertyChanged(nameof(IsOffline));
        CommandManager.InvalidateRequerySuggested(); // buttons re-check CanExecute
    }

    // Adds worlds from a file (e.g. generated in Project2) after the current ones and starts the first of them
    private async Task LoadFromFileAsync()
    {
        var path = _dialogs.AskOpenPath();
        if (path is null)
            return; // cancelled

        var fileName = System.IO.Path.GetFileName(path);
        try
        {
            var loaded = await new FileWorldRepository(path).GetWorldsAsync();
            if (loaded.Count == 0 || loaded.Any(w => !w.IsValid()))
            {
                StatusMessage = $"{fileName} bevat geen geldige werelden. " +
                                "Kies een bestand dat je in Project2 (tabblad Generator) bewaard hebt.";
                return;
            }

            int firstNew = Worlds.Count;
            foreach (var world in loaded)
                Worlds.Add(world);

            // A session plays a fixed list, so start a new one over all worlds and jump to the first new one
            _session = new GameSession(Worlds.ToList());
            _session.GoToWorld(firstNew);
            RefreshWorld();

            StatusMessage = $"{loaded.Count} wereld(en) geladen uit {fileName}. Je speelt nu \"{loaded[0].Name}\".";
            CommandManager.InvalidateRequerySuggested(); // the move buttons may have been disabled without worlds
        }
        catch (System.Text.Json.JsonException)
        {
            StatusMessage = $"{fileName} is geen geldig wereldenbestand.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Laden mislukt: {ex.Message}";
        }
    }

    // ---------- Game actions ----------

    private void Move(Direction direction)
    {
        if (_session is null) return;

        if (_session.Move(FromCameraView(direction)) != MoveResult.Blocked)
        {
            _pieces.MoveTo(_session.CurrentWorld); // slide and hop
            AfterPiecesMoved();
        }
    }

    private void Restart()
    {
        if (_session is null) return;

        _session.Restart();
        _pieces.SnapTo(_session.CurrentWorld); // straight back, no animation
        AfterPiecesMoved();
    }

    private void GoToNextWorld()
    {
        if (_session is not { CanGoToNextWorld: true }) return;

        _session.GoToNextWorld();
        RefreshWorld();
    }

    // New world or new theme: rebuild the floor, walls and pieces, and update the level info
    private void RefreshWorld()
    {
        if (_session is null) return;

        StaticScene = _renderer.BuildStatic(_session.CurrentWorld, _selectedTheme);
        _pieces.Build(_session.CurrentWorld, _selectedTheme);
        AfterPiecesMoved();
        OnPropertyChanged(nameof(LevelText));
        OnPropertyChanged(nameof(CurrentLevelIndex));
    }

    private void AfterPiecesMoved()
    {
        MoveLampToPlayer(); // the lamp follows the player
        if (!IsFreeCamera)
            UpdateCamera(); // the third-person camera follows the player
        OnPropertyChanged(nameof(GameMessage));
        OnPropertyChanged(nameof(IsWon));
        OnPropertyChanged(nameof(WinTitle));
        OnPropertyChanged(nameof(WinHint));
    }

    private static Color Gray(double value)
    {
        byte v = (byte)Math.Clamp(value, 0, 255);
        return Color.FromRgb(v, v, v);
    }
}