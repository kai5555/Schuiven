using System.Windows;
using System.Windows.Media.Media3D;

namespace Schuiven.Wpf.Rendering;

// The themes, built from the XAML resources; shared by the game and the solver app
public static class WorldThemes
{
    public static IReadOnlyList<WorldTheme> FromResources(Application application)
    {
        Material Res(string key) => (Material)application.FindResource(key);

        return new[]
        {
            new WorldTheme(
                Name: "Kleuren",
                Wall: Res("WallMaterial"),
                Boxes: new[] { Res("BoxMaterial") },
                Player: Res("PlayerMaterial"),
                Floor: Res("FloorMaterial"),
                Goal: Res("GoalMaterial")),
            new WorldTheme(
                Name: "Verhuisdag",
                Wall: Res("MovingDay.WallMaterial"),
                Boxes: new[] { Res("MovingDay.BoxMaterial"), Res("MovingDay.TornBoxMaterial") },
                Player: Res("MovingDay.PlayerMaterial"),
                Floor: Res("MovingDay.FloorMaterial"),
                Goal: Res("MovingDay.GoalMaterial")),
        };
    }
}