using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Project1.Rendering;
using Schuiven.Game.Worlds;

namespace Project1.ViewModels;

public class MainViewModel : ViewModelBase
{
    // ---------- World data ----------

    private readonly IWorldRepository _worldRepository;

    public ObservableCollection<WorldDefinition> Worlds { get; } = new();

    private string _statusMessage = "Werelden laden...";
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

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

    public ICommand ResetLightsCommand { get; }

    // ---------- Cube ----------

    private Model3D _cube = CubeBuilder.Create(2, CubeMaterials.Colored());
    public Model3D Cube
    {
        get => _cube;
        private set => SetProperty(ref _cube, value);
    }

    private bool _useTextures;
    public bool UseTextures
    {
        get => _useTextures;
        set
        {
            if (SetProperty(ref _useTextures, value))
                Cube = CubeBuilder.Create(2, value ? CubeMaterials.Textured() : CubeMaterials.Colored());
        }
    }

    // ---------- Constructor & methods ----------

    public MainViewModel(IWorldRepository worldRepository)
    {
        _worldRepository = worldRepository;

        Lights.Children.Add(_ambientLight);
        Lights.Children.Add(_directionalLight);

        ResetLightsCommand = new RelayCommand(() =>
        {
            AmbientIntensity = DefaultAmbient;
            DirectionalIntensity = DefaultDirectional;
        });
    }

    public async Task LoadWorldsAsync()
    {
        var worlds = await _worldRepository.GetWorldsAsync();

        Worlds.Clear();
        foreach (var world in worlds)
            Worlds.Add(world);

        StatusMessage = $"{worlds.Count} werelden geladen.";
    }

    private static Color Gray(double value)
    {
        byte v = (byte)Math.Clamp(value, 0, 255);
        return Color.FromRgb(v, v, v);
    }
}