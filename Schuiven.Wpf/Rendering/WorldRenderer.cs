using System.Windows.Media.Media3D;
using Schuiven.Game.Model;

namespace Schuiven.Wpf.Rendering;

// Places a copy of the shared cube mesh on each cell of a world.
// Coordinates: column -> X (to the right), row -> Z (towards the camera), Y is up.
public sealed class WorldRenderer : IWorldRenderer
{
    private const double FloorThickness = 0.1;
    private readonly MeshGeometry3D _cubeMesh;

    public WorldRenderer(MeshGeometry3D cubeMesh) => _cubeMesh = cubeMesh;

    // Floor, goal and walls never move: built once per world (and on a theme change)
    public Model3DGroup BuildStatic(World world, WorldTheme theme)
    {
        var group = new Model3DGroup();

        for (int row = 0; row < world.Rows; row++)
        {
            for (int column = 0; column < world.Columns; column++)
            {
                // One floor tile per cell, its top at Y = 0. WPF computes lighting only at the
                // vertices of a mesh and blends in between, so a floor that is one big slab
                // (4 top corners) barely shows a point or spot light. Tiles put a vertex on
                // every cell corner. The rightmost column uses the goal material.
                var floorMaterial = column == world.Columns - 1 ? theme.Goal : theme.Floor;
                group.Children.Add(Cube(floorMaterial, column, -FloorThickness / 2, row,
                                        1, FloorThickness, 1));

                if (world.IsWall(new Position(row, column)))
                    group.Children.Add(Cube(theme.Wall, column, 0.5, row));
            }
        }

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