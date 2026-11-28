using LayoutFix.Core.Layouts;

namespace LayoutFix.Core.Tests;

public class LayoutConverterTests
{
    [Theory]
    [InlineData("ghbdtn", "привет")]
    [InlineData("Ghbdtn? rfr ltkf", "Привет, как дела")]
    [InlineData("ghtlkj;tybt", "предложение")]
    [InlineData("`krf", "ёлка")]
    public void EnglishToRussian(string typed, string expected) =>
        Assert.Equal(expected, LayoutConverter.Convert(typed, KeyboardLayout.English, KeyboardLayout.Russian));

    [Theory]
    [InlineData("akuo", "שלום")]
    [InlineData("akuo kfuko", "שלום לכולם")]
    [InlineData("nv bang?", "מה נשמע?")]
    [InlineData("vbjv 20%", "הנחה 20%")]
    public void EnglishToHebrew(string typed, string expected) =>
        Assert.Equal(expected, LayoutConverter.Convert(typed, KeyboardLayout.English, KeyboardLayout.Hebrew));

    [Theory]
    [InlineData("руддщ", "hello")]
    [InlineData("Руддщ цщкдв", "Hello world")]
    public void RussianToEnglish(string typed, string expected) =>
        Assert.Equal(expected, LayoutConverter.Convert(typed, KeyboardLayout.Russian, KeyboardLayout.English));

    [Theory]
    [InlineData("יקךךם", "hello")]
    [InlineData("איק בשא", "the cat")]
    public void HebrewToEnglish(string typed, string expected) =>
        Assert.Equal(expected, LayoutConverter.Convert(typed, KeyboardLayout.Hebrew, KeyboardLayout.English));

    [Fact]
    public void HebrewToRussian_ViaSameKeys() =>
        Assert.Equal("привет", LayoutConverter.Convert("עינגאמ", KeyboardLayout.Hebrew, KeyboardLayout.Russian));

    [Fact]
    public void RoundTrip_IsLossless_ForAllLetterKeys()
    {
        foreach (var from in KeyboardLayout.All)
        foreach (var to in KeyboardLayout.All)
        {
            var original = from.Unshifted;
            var back = LayoutConverter.Convert(LayoutConverter.Convert(original, from, to), to, from);
            Assert.Equal(original, back);
        }
    }

    [Fact]
    public void Layouts_HaveUniqueUnshiftedCharacters()
    {
        foreach (var layout in KeyboardLayout.All)
        {
            Assert.Equal(KeyboardLayout.KeyCount, layout.Unshifted.Distinct().Count());
            Assert.Equal(KeyboardLayout.KeyCount, layout.Shifted.Distinct().Count());
        }
    }

    [Fact]
    public void UnknownCharacters_AreKeptAsIs()
    {
        var text = "123 🙂 ₪ é";
        Assert.Equal(text, LayoutConverter.Convert(text, KeyboardLayout.English, KeyboardLayout.Hebrew));
    }

    [Theory]
    [InlineData("akuo", KeyboardLayoutId.English)]
    [InlineData("שלום", KeyboardLayoutId.Hebrew)]
    [InlineData("привет", KeyboardLayoutId.Russian)]
    [InlineData("ok שלום עולם", KeyboardLayoutId.Hebrew)]
    public void DetectSource_UsesMajorityScript(string text, KeyboardLayoutId expected) =>
        Assert.Equal(expected, LayoutConverter.DetectSource(text)!.Id);

    [Fact]
    public void DetectSource_NoLetters_ReturnsNull() =>
        Assert.Null(LayoutConverter.DetectSource("123 - 456 !"));
}
