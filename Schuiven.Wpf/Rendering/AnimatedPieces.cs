using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;
using Schuiven.Game.Model;

namespace Schuiven.Wpf.Rendering;

// Boxes and player as long-lived models whose positions are animated after a move,
// instead of being rebuilt. Box number N keeps the same model, so a pushed box slides.
public sealed class AnimatedPieces : IAnimatedPieces
{
    private const double BoxSize = 0.9;
    private const double PlayerRadius = 0.35;
    private const double HopHeight = 0.4;
    private static readonly Duration SlideTime = TimeSpan.FromMilliseconds(150);
    private static readonly Duration HopTime = TimeSpan.FromMilliseconds(75); // up; the same again down

    private readonly MeshGeometry3D _cubeMesh;
    private readonly MeshGeometry3D _sphereMesh = SphereBuilder.Create(PlayerRadius);

    private readonly List<TranslateTransform3D> _boxMoves = new();
    private readonly List<Position> _boxCells = new();
    private TranslateTransform3D _playerMove = new();
    private TranslateTransform3D _playerHop = new();
    private Position _playerCell;

    public AnimatedPieces(MeshGeometry3D cubeMesh) => _cubeMesh = cubeMesh;

    // Not frozen: its children are replaced per world, and their transforms are animated
    public Model3DGroup Group { get; } = new();

    // New world or new theme: one model per box and one for the player, at their current cells
    public void Build(World world, WorldTheme theme)
    {
        Group.Children.Clear();
        _boxMoves.Clear();
        _boxCells.Clear();

        for (int number = 0; number < world.Boxes.Count; number++)
        {
            var cell = world.Boxes[number];
            var move = new TranslateTransform3D(cell.Column, BoxSize / 2, cell.Row);

            var transform = new Transform3DGroup();
            transform.Children.Add(new ScaleTransform3D(BoxSize, BoxSize, BoxSize));
            transform.Children.Add(move);

            var material = theme.Boxes[number % theme.Boxes.Count];
            Group.Children.Add(new GeometryModel3D(_cubeMesh, material) { Transform = transform });

            _boxMoves.Add(move);
            _boxCells.Add(cell);
        }

        _playerCell = world.Player;
        _playerHop = new TranslateTransform3D();
        _playerMove = new TranslateTransform3D(_playerCell.Column, PlayerRadius, _playerCell.Row);

        var playerTransform = new Transform3DGroup();
        playerTransform.Children.Add(_playerHop);  // the bounce, up and down
        playerTransform.Children.Add(_playerMove); // the position on the grid
        Group.Children.Add(new GeometryModel3D(_sphereMesh, theme.Player) { Transform = playerTransform });
    }

    // After a move: slide every piece whose cell changed; the player also hops
    public void MoveTo(World world)
    {
        for (int number = 0; number < _boxMoves.Count; number++)
        {
            if (world.Boxes[number] != _boxCells[number])
            {
                _boxCells[number] = world.Boxes[number];
                Slide(_boxMoves[number], _boxCells[number]);
            }
        }

        if (world.Player != _playerCell)
        {
            _playerCell = world.Player;
            Slide(_playerMove, _playerCell);
            Hop();
        }
    }

    // Restart: jump straight back to the start, without animation
    public void SnapTo(World world)
    {
        for (int number = 0; number < _boxMoves.Count; number++)
        {
            _boxCells[number] = world.Boxes[number];
            Snap(_boxMoves[number], _boxCells[number]);
        }

        _playerCell = world.Player;
        Snap(_playerMove, _playerCell);
        _playerHop.BeginAnimation(TranslateTransform3D.OffsetYProperty, null);
        _playerHop.OffsetY = 0;
    }

    private static void Slide(TranslateTransform3D move, Position cell)
    {
        var ease = new QuadraticEase { EasingMode = EasingMode.EaseOut };
        move.BeginAnimation(TranslateTransform3D.OffsetXProperty,
                            new DoubleAnimation(cell.Column, SlideTime) { EasingFunction = ease });
        move.BeginAnimation(TranslateTransform3D.OffsetZProperty,
                            new DoubleAnimation(cell.Row, SlideTime) { EasingFunction = ease });
    }

    private void Hop()
    {
        var hop = new DoubleAnimation(0, HopHeight, HopTime)
        {
            AutoReverse = true, // up, then the same way back down
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        _playerHop.BeginAnimation(TranslateTransform3D.OffsetYProperty, hop);
    }

    private static void Snap(TranslateTransform3D move, Position cell)
    {
        // Passing null stops a running animation, so the value set below is shown at once
        move.BeginAnimation(TranslateTransform3D.OffsetXProperty, null);
        move.BeginAnimation(TranslateTransform3D.OffsetZProperty, null);
        move.OffsetX = cell.Column;
        move.OffsetZ = cell.Row;
    }
}