using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Project1.Rendering;

public static class CubeBuilder
{
    // Order of materials: front, back, right, left, top, bottom
    public static Model3DGroup Create(double size, IReadOnlyList<Material> faceMaterials)
    {
        if (faceMaterials.Count != 6)
            throw new ArgumentException("A cube needs exactly 6 materials.", nameof(faceMaterials));

        double h = size / 2;

        // Each face: bottom-left, bottom-right, top-right, top-left, seen from outside
        // (counter-clockwise, so the front side faces outward)
        Point3D[][] faces =
        {
            new[] { new Point3D(-h,-h, h), new Point3D( h,-h, h), new Point3D( h, h, h), new Point3D(-h, h, h) }, // front  (+Z)
            new[] { new Point3D( h,-h,-h), new Point3D(-h,-h,-h), new Point3D(-h, h,-h), new Point3D( h, h,-h) }, // back   (-Z)
            new[] { new Point3D( h,-h, h), new Point3D( h,-h,-h), new Point3D( h, h,-h), new Point3D( h, h, h) }, // right  (+X)
            new[] { new Point3D(-h,-h,-h), new Point3D(-h,-h, h), new Point3D(-h, h, h), new Point3D(-h, h,-h) }, // left   (-X)
            new[] { new Point3D(-h, h, h), new Point3D( h, h, h), new Point3D( h, h,-h), new Point3D(-h, h,-h) }, // top    (+Y)
            new[] { new Point3D(-h,-h,-h), new Point3D( h,-h,-h), new Point3D( h,-h, h), new Point3D(-h,-h, h) }, // bottom (-Y)
        };

        var group = new Model3DGroup();
        for (int i = 0; i < faces.Length; i++)
            group.Children.Add(new GeometryModel3D(CreateQuad(faces[i]), faceMaterials[i]));
        return group;
    }

    private static MeshGeometry3D CreateQuad(Point3D[] corners)
    {
        var mesh = new MeshGeometry3D();
        foreach (var corner in corners)
            mesh.Positions.Add(corner);

        // (0,0) is the top-left corner of an image
        mesh.TextureCoordinates.Add(new Point(0, 1)); // bottom-left
        mesh.TextureCoordinates.Add(new Point(1, 1)); // bottom-right
        mesh.TextureCoordinates.Add(new Point(1, 0)); // top-right
        mesh.TextureCoordinates.Add(new Point(0, 0)); // top-left

        mesh.TriangleIndices = new Int32Collection { 0, 1, 2, 0, 2, 3 };
        return mesh;
    }
}