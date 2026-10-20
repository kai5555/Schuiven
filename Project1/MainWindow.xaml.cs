using System.Windows;
using System.Windows.Input;
using Project1.ViewModels;
using System.ComponentModel;
using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;

namespace Project1;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        // Listen to the ViewModel so the camera can follow it
        DataContextChanged += (_, e) =>
        {
            if (e.OldValue is MainViewModel oldViewModel)
                oldViewModel.PropertyChanged -= ViewModel_PropertyChanged;
            if (e.NewValue is MainViewModel newViewModel)
                newViewModel.PropertyChanged += ViewModel_PropertyChanged;
        };
    }

    // View-only: moves the camera to where the ViewModel says, with a short animation.
    // CameraLookDirection is always set before CameraPosition, so reacting to the position is enough.
    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(MainViewModel.CameraPosition)) return;
        if (sender is not MainViewModel viewModel || viewport.Camera is not ProjectionCamera camera) return;

        var time = new Duration(TimeSpan.FromMilliseconds(250));
        Animate(camera, ProjectionCamera.PositionProperty, camera.Position, viewModel.CameraPosition, time);
        Animate(camera, ProjectionCamera.LookDirectionProperty, camera.LookDirection, viewModel.CameraLookDirection, time);
    }

    // Sets the final value first, then animates towards it and lets the animation go when it ends,
    // so Helix can still move the camera freely afterwards in the overview
    private static void Animate(ProjectionCamera camera, DependencyProperty property, object from, object to, Duration time)
    {
        camera.SetValue(property, to);
        AnimationTimeline animation = to is Point3D point
            ? new Point3DAnimation((Point3D)from, point, time) { FillBehavior = FillBehavior.Stop }
            : new Vector3DAnimation((Vector3D)from, (Vector3D)to, time) { FillBehavior = FillBehavior.Stop };
        camera.BeginAnimation(property, animation);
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