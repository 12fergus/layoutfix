using LayoutFix.Core.Text;

namespace LayoutFix.Core.Tests;

public class BidiCleanerTests
{
    [Fact]
    public void RemovesDirectionMarksAndIsolates()
    {
        var dirty = "‏מחיר:‎ 50‪₪‬ ⁧טקסט⁩؜";

        var result = BidiCleaner.Clean(dirty);

        Assert.Equal("מחיר: 50₪ טקסט", result.Text);
        Assert.Equal(7, result.MarksRemoved);
    }

    [Fact]
    public void RemovesZeroWidthSpaceAndBom_ButKeepsJoiners()
    {
        var text = "﻿a​b⁠c 👩‍💻 ‌";

        var result = BidiCleaner.Clean(text, new BidiCleanOptions { NormalizeSpaces = false });

        Assert.Equal("abc 👩‍💻 ‌", result.Text);
    }

    [Theory]
    [InlineData(")50%(", "(50%)")]
    [InlineData("מבצע )עד 31.12( בלבד", "מבצע (עד 31.12) בלבד")]
    [InlineData("]חדש[ דירה", "[חדש] דירה")]
    [InlineData("}a{ )b(", "{a} (b)")]
    public void FixesInvertedBrackets(string input, string expected)
    {
        var result = BidiCleaner.Clean(input);

        Assert.Equal(expected, result.Text);
        Assert.True(result.BracketPairsFixed > 0);
    }

    [Theory]
    [InlineData("f(x) = (a + b)")]
    [InlineData(":)")]
    [InlineData("(")]
    [InlineData("a) first b) second")]
    [InlineData("שלום (עולם)")]
    public void LeavesCorrectOrAmbiguousBracketsAlone(string input) =>
        Assert.Equal(input, BidiCleaner.Clean(input).Text);

    [Fact]
    public void BracketsAreFixedPerLine()
    {
        var input = ")a(\n(b)";
        Assert.Equal("(a)\n(b)", BidiCleaner.Clean(input).Text);
    }

    [Fact]
    public void NormalizesSpaces()
    {
        var input = "a  b  c d   \r\n  e  ";

        var result = BidiCleaner.Clean(input);

        Assert.Equal("a b c d\r\n e", result.Text);
        Assert.True(result.SpacesChanged);
    }

    [Fact]
    public void CleanText_IsUnchanged()
    {
        var result = BidiCleaner.Clean("Clean text, טקסט נקי.");

        Assert.False(result.Changed);
        Assert.Equal("Clean text, טקסט נקי.", result.Text);
    }

    [Fact]
    public void OptionsCanDisableEachStep()
    {
        var input = "‏)x(  y";
        var none = new BidiCleanOptions
        {
            RemoveDirectionMarks = false,
            RemoveZeroWidthCharacters = false,
            NormalizeSpaces = false,
            FixInvertedBrackets = false,
        };

        Assert.Equal(input, BidiCleaner.Clean(input, none).Text);
    }
}
