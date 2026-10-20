namespace Project1.ViewModels;

public enum LampKind
{
    Off,
    Point,
    Spot
}

public sealed record LampOption(string Name, LampKind Kind);