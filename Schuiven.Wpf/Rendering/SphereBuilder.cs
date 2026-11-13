using System.Windows;
using System.Windows.Media.Media3D;

namespace Schuiven.Wpf.Rendering;

// Builds a sphere once. Unlike the cube it has hundreds of vertices, too many to write
// by hand in XAML, so it is generated here; it is frozen and shared just like the XAML resources.
public static class SphereBuilder
{
    public static MeshGeometry3D Create(double radius, int slices = 32, int stacks = 16)
    {
        var mesh = new MeshGeometry3D();

        // A grid of rings from the top (stack 0) to the bottom (stack = stacks)
        for (int stack = 0; stack <= stacks; stack++)
        {
            double phi = Math.PI * stack / stacks; // angle from the top: 0 .. PI
            double y = Math.Cos(phi);
            double ring = Math.Sin(phi);

            for (int slice = 0; slice <= slices; slice++)
            {
                // Start at the back of the sphere, so the middle of the image (u = 0.5) faces the camera (+Z)
                double theta = 2 * Math.PI * slice / slices + Math.PI;
                var normal = new Vector3D(ring * Math.Sin(theta), y, ring * Math.Cos(theta));

                mesh.Positions.Add(new Point3D(normal.X * radius, normal.Y * radius, normal.Z * radius));

                // On a sphere the normal is simply the direction from the centre:
                // given explicitly, WPF shades the sphere smoothly instead of in facets
                mesh.Normals.Add(normal);

                // Wrap the image once around the sphere, like a globe: u goes around (0 .. 1 = 360°),
                // v from the top (0) to the bottom (1). The seam where u jumps from 1 to 0 is at the back.
                mesh.TextureCoordinates.Add(new Point((double)slice / slices, (double)stack / stacks));
            }
        }

        // Two triangles per grid square, counter-clockwise seen from outside
        for (int stack = 0; stack < stacks; stack++)
        {
            for (int slice = 0; slice < slices; slice++)
            {
                int topLeft = stack * (slices + 1) + slice;
                int bottomLeft = topLeft + slices + 1;

                mesh.TriangleIndices.Add(topLeft);
                mesh.TriangleIndices.Add(bottomLeft);
                mesh.TriangleIndices.Add(topLeft + 1);

                mesh.TriangleIndices.Add(topLeft + 1);
                mesh.TriangleIndices.Add(bottomLeft);
                mesh.TriangleIndices.Add(bottomLeft + 1);
            }
        }

        mesh.Freeze();
        return mesh;
    }
}