namespace Project1.ViewModels;

public enum CameraKind
{
    Overview,
    ThirdPerson
}

public sealed record CameraOption(string Name, CameraKind Kind);