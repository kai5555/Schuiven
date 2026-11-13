using System.Windows.Media.Media3D;
using Schuiven.Game.Model;

namespace Schuiven.Wpf.Rendering;

// The player and the boxes: one long-lived 3D group whose pieces slide to their new place
public interface IAnimatedPieces
{
    Model3DGroup Group { get; }
    void Build(World world, WorldTheme theme);
    void MoveTo(World world);   // animated
    void SnapTo(World world);   // instantly, e.g. after a restart
}