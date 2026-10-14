using System.Windows;
using System.Windows.Input;
using Project1.ViewModels;

namespace Project1;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    // View-only input mapping: a key becomes a ViewModel command, no game logic here.
    // PreviewKeyDown runs before sliders, buttons or the viewport can use the arrow keys.
    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel) return;

        ICommand? command = e.Key switch
        {
            Key.Up => viewModel.MoveUpCommand,
            Key.Down => viewModel.MoveDownCommand,
            Key.Left => viewModel.MoveLeftCommand,
            Key.Right => viewModel.MoveRightCommand,
            Key.R => viewModel.RestartCommand,
            Key.Enter => viewModel.NextWorldCommand,
            _ => null
        };

        if (command is not null && command.CanExecute(null))
        {
            command.Execute(null);
            e.Handled = true;
        }
    }
}