using System.Windows.Media.Media3D;

namespace Project1.Rendering;

public sealed record WorldTheme(
    string Name,
    Material Wall,
    Material Box,
    Material Player,
    Material Floor,
    Material Goal);