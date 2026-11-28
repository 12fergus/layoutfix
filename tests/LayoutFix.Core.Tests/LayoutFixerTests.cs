using LayoutFix.Core.Layouts;
using LayoutFix.Core.Text;

namespace LayoutFix.Core.Tests;

public class LayoutFixerTests
{
    private static readonly KeyboardLayoutId[] All = [KeyboardLayoutId.English, KeyboardLayoutId.Hebrew, KeyboardLayoutId.Russian];

    [Theory]
    // Meant Russian, typed with English layout
    [InlineData("ghbdtn", "привет")]
    [InlineData("ckjdj", "слово")]
    [InlineData("ytn", "нет")]
    [InlineData("cgfcb,j", "спасибо")]
    [InlineData("rfr ltkf", "как дела")]
    [InlineData("ghtlkj;tybt", "предложение")]
    [InlineData("vjcrdf", "москва")]
    // Meant Hebrew, typed with English layout
    [InlineData("akuo", "שלום")]
    [InlineData("akuo kfuko", "שלום לכולם")]
    [InlineData("nv bang", "מה נשמע")]
    [InlineData("enphhi", "קמפיין")]
    [InlineData(",usv", "תודה")]
    [InlineData("kbvkho", "לנהלים")]
    [InlineData("vhuo", "היום")]
    // Meant English, typed with Russian layout
    [InlineData("руддщ", "hello")]
    [InlineData("ерфтл нщг", "thank you")]
    // Meant English, typed with Hebrew layout
    [InlineData("יקךךם", "hello")]
    [InlineData("איק בשא", "the cat")]
    [InlineData("ןמכםרצשאןםמ", "information")]
    // Meant Russian, typed with Hebrew layout
    [InlineData("עינגאמ", "привет")]
    public void BestGuess_IsTheIntendedText(string typed, string expected)
    {
        var analysis = LayoutFixer.Analyze(typed, All);

        Assert.NotNull(analysis);
        Assert.Equal(expected, analysis!.Best.Text);
    }

    [Fact]
    public void TwoLayoutsEnabled_OnlyConvertsBetweenThem()
    {
        var analysis = LayoutFixer.Analyze("ghbdtn", [KeyboardLayoutId.English, KeyboardLayoutId.Hebrew]);

        var single = Assert.Single(analysis!.Candidates);
        Assert.Equal(KeyboardLayoutId.Hebrew, single.Target);
    }

    [Fact]
    public void NothingToConvert_ReturnsNull()
    {
        Assert.Null(LayoutFixer.Analyze("12345", All));
        Assert.Null(LayoutFixer.Analyze("ghbdtn", [KeyboardLayoutId.English]));
    }

    [Fact]
    public void Analysis_ReportsSourceAndAllCandidates()
    {
        var analysis = LayoutFixer.Analyze("akuo", All)!;

        Assert.Equal(KeyboardLayoutId.English, analysis.Source);
        Assert.Equal(2, analysis.Candidates.Count);
        Assert.True(analysis.Candidates[0].Score >= analysis.Candidates[1].Score);
    }
}
