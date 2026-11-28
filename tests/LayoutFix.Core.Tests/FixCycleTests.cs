using LayoutFix.Core.Layouts;
using LayoutFix.Core.Text;

namespace LayoutFix.Core.Tests;

public class FixCycleTests
{
    private static readonly KeyboardLayoutId[] All = [KeyboardLayoutId.English, KeyboardLayoutId.Hebrew, KeyboardLayoutId.Russian];
    private readonly DateTimeOffset _t0 = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void RepeatedPresses_CycleBestThenSecondThenOriginal()
    {
        var cycle = new FixCycle();

        var first = cycle.Next("ghbdtn", All, _t0);
        var second = cycle.Next(first!, All, _t0.AddSeconds(2));
        var third = cycle.Next(second!, All, _t0.AddSeconds(4));
        var fourth = cycle.Next(third!, All, _t0.AddSeconds(6));

        Assert.Equal("привет", first);
        Assert.Equal("עינגאמ", second);
        Assert.Equal("ghbdtn", third);
        Assert.Equal("привет", fourth);
    }

    [Fact]
    public void DifferentSelection_StartsFresh()
    {
        var cycle = new FixCycle();
        cycle.Next("ghbdtn", All, _t0);

        Assert.Equal("שלום", cycle.Next("akuo", All, _t0.AddSeconds(1)));
    }

    [Fact]
    public void AfterTimeout_StartsFresh()
    {
        var cycle = new FixCycle();
        var first = cycle.Next("ghbdtn", All, _t0)!;
        var expectedFresh = LayoutFixer.Analyze(first, All)!.Best.Text;

        var afterTimeout = cycle.Next(first, All, _t0 + FixCycle.CycleWindow + TimeSpan.FromSeconds(1));

        // Analysed as new text: the next press within the window cycles from this fresh result.
        Assert.Equal(expectedFresh, afterTimeout);
        Assert.NotEqual(afterTimeout, cycle.Next(afterTimeout!, All, _t0 + FixCycle.CycleWindow + TimeSpan.FromSeconds(2)));
    }

    [Fact]
    public void NothingConvertible_ReturnsNull() =>
        Assert.Null(new FixCycle().Next("2026", All, _t0));
}
