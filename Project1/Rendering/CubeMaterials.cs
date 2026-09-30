using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Project1.Rendering;

public static class CubeMaterials
{
    public static Material[] Colored() => new Material[]
    {
        new DiffuseMaterial(Brushes.Red),   new DiffuseMaterial(Brushes.Orange),
        new DiffuseMaterial(Brushes.Blue),  new DiffuseMaterial(Brushes.Green),
        new DiffuseMaterial(Brushes.White), new DiffuseMaterial(Brushes.Yellow),
    };
}