using System.Windows.Media.Media3D;

namespace Schuiven.Wpf.Rendering;

// The materials for each kind of object; switching theme = switching this object.
// Boxes can have several variants: box number N uses variant N modulo the count.
public sealed record WorldTheme(
    string Name,
    Material Wall,
    IReadOnlyList<Material> Boxes,
    Material Player,
    Material Floor,
    Material Goal);