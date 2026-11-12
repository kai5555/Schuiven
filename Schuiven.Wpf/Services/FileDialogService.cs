using Microsoft.Win32;

namespace Schuiven.Wpf.Services;

public sealed class FileDialogService : IFileDialogService
{
    private const string Filter = "Werelden (*.json)|*.json";

    public string? AskSavePath(string suggestedName)
    {
        var dialog = new SaveFileDialog { Filter = Filter, FileName = suggestedName, Title = "Werelden bewaren" };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? AskOpenPath()
    {
        var dialog = new OpenFileDialog { Filter = Filter, Title = "Werelden laden" };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}