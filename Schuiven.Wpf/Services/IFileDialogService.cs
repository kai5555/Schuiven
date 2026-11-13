namespace Schuiven.Wpf.Services;

// Asks the user for a file. Behind an interface, so the ViewModels never open windows themselves
public interface IFileDialogService
{
    // The chosen path, or null when the user cancelled
    string? AskSavePath(string suggestedName);
    string? AskOpenPath();
}