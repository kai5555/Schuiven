using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Media.Imaging;


namespace Project1.Rendering;

public static class CubeMaterials
{
    public static Material[] Colored() => new Material[]
    {
        new DiffuseMaterial(Brushes.Red),   new DiffuseMaterial(Brushes.Orange),
        new DiffuseMaterial(Brushes.Blue),  new DiffuseMaterial(Brushes.Green),
        new DiffuseMaterial(Brushes.White), new DiffuseMaterial(Brushes.Yellow),
    };

    public static Material[] Textured() => new[]
    {
        Texture("front.png"), Texture("back.png"),
        Texture("right.png"), Texture("left.png"),
        Texture("top.png"),   Texture("bottom.png"),
    };

    private static Material Texture(string fileName)
    {
        var image = new BitmapImage(new Uri($"pack://application:,,,/Assets/{fileName}"));
        var brush = new ImageBrush(image);
        brush.Freeze();
        return new DiffuseMaterial(brush);
    }
}