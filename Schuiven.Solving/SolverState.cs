namespace Schuiven.Solving;

// One node of the state graph: where the player is and which cells hold a box.
// Cells are numbered row * columns + column. The boxes are a bitmask of 3 x 64 = 192 bits,
// enough for a 16 x 9 grid (144 cells). A record struct compares and hashes all fields itself.
public readonly record struct SolverState(int Player, ulong Boxes0, ulong Boxes1, ulong Boxes2)
{
    public const int MaxCells = 192;

    public bool HasBox(int cell) => (Part(cell) & Bit(cell)) != 0;

    public SolverState WithPlayer(int cell) => this with { Player = cell };

    public SolverState WithBox(int cell) => HasBox(cell) ? this : Toggle(cell);

    // The box moves from 'from' to 'to', and the player steps into the cell where the box was
    public SolverState WithPush(int from, int to)
    {
        var moved = Toggle(from).Toggle(to);
        return moved with { Player = from };
    }

    private SolverState Toggle(int cell) => (cell / 64) switch
    {
        0 => this with { Boxes0 = Boxes0 ^ Bit(cell) },
        1 => this with { Boxes1 = Boxes1 ^ Bit(cell) },
        _ => this with { Boxes2 = Boxes2 ^ Bit(cell) }
    };

    private ulong Part(int cell) => (cell / 64) switch
    {
        0 => Boxes0,
        1 => Boxes1,
        _ => Boxes2
    };

    private static ulong Bit(int cell) => 1UL << (cell % 64);
}