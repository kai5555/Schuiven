using System.Windows.Media;
using System.Windows.Media.Media3D;
using Project1.Rendering;

namespace Project1.ViewModels;

public class MainViewModel : ViewModelBase
{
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
    }
}