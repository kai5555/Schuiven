using System.Windows.Media;
using System.Windows.Media.Media3D;
using Project1.Rendering;
using System.Windows.Input;

namespace Project1.ViewModels;

public class MainViewModel : ViewModelBase
{
    private const double DefaultAmbient = 64;
    private const double DefaultDirectional = 255;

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

    private static Color Gray(double value)
    {
        byte v = (byte)Math.Clamp(value, 0, 255);
        return Color.FromRgb(v, v, v);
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
    private readonly AmbientLight _ambientLight = new(Color.FromRgb(64, 64, 64));
    private readonly DirectionalLight _directionalLight = new(Colors.White, new Vector3D(-1, -2, -3));

    public Model3DGroup Lights { get; } = new();

    private Model3D _cube = CubeBuilder.Create(2, CubeMaterials.Colored());
    public Model3D Cube
    {
        get => _cube;
        private set => SetProperty(ref _cube, value);
    }

    public MainViewModel()
    {
        Lights.Children.Add(_ambientLight);
        Lights.Children.Add(_directionalLight);
        ResetLightsCommand = new RelayCommand(() =>
        {
            AmbientIntensity = DefaultAmbient;
            DirectionalIntensity = DefaultDirectional;
        });
    }
}