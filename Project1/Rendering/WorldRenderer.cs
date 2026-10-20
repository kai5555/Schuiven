using System.Windows.Media.Media3D;
using Schuiven.Game.Model;

namespace Project1.Rendering;

// Places a copy of the shared cube mesh on each cell of a world.
// Coordinates: column -> X (to the right), row -> Z (towards the camera), Y is up.
public sealed class WorldRenderer
{
    private const double FloorThickness = 0.1;
    private const double BoxSize = 0.9;
    private const double PlayerSize = 0.6;

    private readonly MeshGeometry3D _cubeMesh;

    public WorldRenderer(MeshGeometry3D cubeMesh) => _cubeMesh = cubeMesh;

    // Floor, goal column and walls never move: built once per world (and on a theme change)
    public Model3DGroup BuildStatic(World world, WorldTheme theme)
    {
        var group = new Model3DGroup();
        double centreX = (world.Columns - 1) / 2.0;
        double centreZ = (world.Rows - 1) / 2.0;

        // One flat slab under the whole grid, its top at Y = 0
        group.Children.Add(Cube(theme.Floor, centreX, -FloorThickness / 2, centreZ,
                                world.Columns, FloorThickness, world.Rows));

        // The goal: a thin strip on top of the floor in the rightmost column
        group.Children.Add(Cube(theme.Goal, world.Columns - 1, 0.005, centreZ,
                                1, 0.01, world.Rows));

        for (int row = 0; row < world.Rows; row++)
            for (int column = 0; column < world.Columns; column++)
                if (world.IsWall(new Position(row, column)))
                    group.Children.Add(Cube(theme.Wall, column, 0.5, row));

        return Frozen(group);
    }

    // Boxes and player move: rebuilt after every move
    public Model3DGroup BuildDynamic(World world, WorldTheme theme)
    {
        var group = new Model3DGroup();

        for (int number = 0; number < world.Boxes.Count; number++)
        {
            var box = world.Boxes[number];
            var material = theme.Boxes[number % theme.Boxes.Count];
            group.Children.Add(Cube(material, box.Column, BoxSize / 2, box.Row,
                                    BoxSize, BoxSize, BoxSize));
        }

        group.Children.Add(Cube(theme.Player, world.Player.Column, PlayerSize / 2, world.Player.Row,
                                PlayerSize, PlayerSize, PlayerSize));

        return Frozen(group);
    }

    // Reuses the one shared mesh; only the transform and material differ per object
    private GeometryModel3D Cube(Material material, double x, double y, double z,
                                 double scaleX = 1, double scaleY = 1, double scaleZ = 1)
    {
        var transform = new Transform3DGroup();
        transform.Children.Add(new ScaleTransform3D(scaleX, scaleY, scaleZ));
        transform.Children.Add(new TranslateTransform3D(x, y, z));

        return new GeometryModel3D(_cubeMesh, material) { Transform = transform };
    }

    private static Model3DGroup Frozen(Model3DGroup group)
    {
        if (group.CanFreeze)
            group.Freeze();
        return group;
    }

    // The 3D point above the centre of a cell (column -> X, row -> Z), at the given height
    public static Point3D CellCentre(Position cell, double height) => new(cell.Column, height, cell.Row);
}