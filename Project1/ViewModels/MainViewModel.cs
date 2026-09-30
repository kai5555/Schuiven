using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Project1.ViewModels;

public class MainViewModel : ViewModelBase
{
    private readonly AmbientLight _ambientLight = new(Color.FromRgb(64, 64, 64));
    private readonly DirectionalLight _directionalLight = new(Colors.White, new Vector3D(-1, -2, -3));

    public Model3DGroup Lights { get; } = new();

    public MainViewModel()
    {
        Lights.Children.Add(_ambientLight);
        Lights.Children.Add(_directionalLight);
    }
}