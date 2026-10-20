using Schuiven.Game.Worlds;

namespace Schuiven.Game.Model;

// Plays a list of worlds in order: current world, restart, next world
public sealed class GameSession
{
    private readonly IReadOnlyList<WorldDefinition> _worlds;

    public GameSession(IReadOnlyList<WorldDefinition> worlds)
    {
        ArgumentNullException.ThrowIfNull(worlds);
        if (worlds.Count == 0)
            throw new ArgumentException("A session needs at least one world.", nameof(worlds));

        _worlds = worlds;
        CurrentWorld = WorldParser.Parse(_worlds[0]);
    }

    public World CurrentWorld { get; private set; }
    public int LevelIndex { get; private set; }
    public int LevelCount => _worlds.Count;

    public bool HasNextWorld => LevelIndex < LevelCount - 1;
    public bool CanGoToNextWorld => CurrentWorld.IsWon && HasNextWorld;
    public bool IsFinished => CurrentWorld.IsWon && !HasNextWorld;

    public MoveResult Move(Direction direction) => CurrentWorld.TryMove(direction);

    public void Restart() => CurrentWorld.Restart();
    public void GoToWorld(int index)
    {
        if (index < 0 || index >= LevelCount)
            throw new ArgumentOutOfRangeException(nameof(index));

        LevelIndex = index;
        CurrentWorld = WorldParser.Parse(_worlds[index]);
    }

    public void GoToNextWorld()
    {
        if (!CanGoToNextWorld)
            throw new InvalidOperationException("The current world must be won before going to the next one.");

        GoToWorld(LevelIndex + 1);
    }
}