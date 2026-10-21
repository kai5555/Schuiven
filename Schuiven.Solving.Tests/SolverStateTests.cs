namespace Schuiven.Solving.Tests;

public class SolverStateTests
{
    [Fact]
    public void Boxes_OrderOfAddingDoesNotMatter()
    {
        var a = new SolverState(0, 0, 0, 0).WithBox(5).WithBox(70);
        var b = new SolverState(0, 0, 0, 0).WithBox(70).WithBox(5);

        // Same boxes = same state, so the visited set recognises it
        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void HasBox_UsesTheRightPartOfTheBitmask()
    {
        var state = new SolverState(0, 0, 0, 0).WithBox(70);

        Assert.True(state.HasBox(70));
        Assert.False(state.HasBox(6)); // same bit number (70 % 64 = 6), but in the first part
        Assert.Equal(0UL, state.Boxes0);
        Assert.NotEqual(0UL, state.Boxes1);
    }

    [Fact]
    public void WithBox_Twice_KeepsTheBox()
    {
        var state = new SolverState(0, 0, 0, 0).WithBox(5).WithBox(5);

        Assert.True(state.HasBox(5));
    }

    [Fact]
    public void WithPush_MovesBoxAndPlayer()
    {
        var state = new SolverState(0, 0, 0, 0).WithBox(1);

        var pushed = state.WithPush(1, 2);

        Assert.False(pushed.HasBox(1));
        Assert.True(pushed.HasBox(2));
        Assert.Equal(1, pushed.Player); // the player steps into the box's old cell
    }
}