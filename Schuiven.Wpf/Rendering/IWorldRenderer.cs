using System.Windows.Media.Media3D;
using Schuiven.Game.Model;

namespace Schuiven.Wpf.Rendering;

// Builds the parts of a world that never move: floor, walls and the goal column
public interface IWorldRenderer
{
    Model3DGroup BuildStatic(World world, WorldTheme theme);
}