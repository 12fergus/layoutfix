using System.Text;

namespace LayoutFix.Core.Text;

public sealed record BidiCleanOptions
{
    /// <summary>LRM, RLM, ALM, embeddings/overrides (U+202A–U+202E) and isolates (U+2066–U+2069).</summary>
    public bool RemoveDirectionMarks { get; init; } = true;

    /// <summary>Zero-width space, word joiner, BOM. ZWJ/ZWNJ are kept: emoji and some scripts need them.</summary>
    public bool RemoveZeroWidthCharacters { get; init; } = true;

    /// <summary>Non-breaking and narrow spaces become normal spaces, runs of spaces collapse, line ends are trimmed.</summary>
    public bool NormalizeSpaces { get; init; } = true;

    /// <summary>Repairs bracket pairs that arrive mirrored, e.g. ")50%(" → "(50%)".</summary>
    public bool FixInvertedBrackets { get; init; } = true;
}

public sealed record BidiCleanResult(string Text, int MarksRemoved, int BracketPairsFixed, bool SpacesChanged)
{
    public bool Changed => MarksRemoved > 0 || BracketPairsFixed > 0 || SpacesChanged;
}

/// <summary>Cleans mixed right-to-left / left-to-right text so it pastes predictably into ad platforms and forms.</summary>
public static class BidiCleaner
{
    private static readonly (char Open, char Close)[] BracketPairs = [('(', ')'), ('[', ']'), ('{', '}')];

    public static BidiCleanResult Clean(string text, BidiCleanOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        options ??= new BidiCleanOptions();

        var marks = 0;
        var builder = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            if ((options.RemoveDirectionMarks && IsDirectionMark(c)) ||
                (options.RemoveZeroWidthCharacters && IsZeroWidth(c)))
            {
                marks++;
                continue;
            }

            builder.Append(c);
        }

        var result = builder.ToString();

        var bracketsFixed = 0;
        if (options.FixInvertedBrackets)
        {
            var lines = SplitKeepingNewlines(result);
            for (var i = 0; i < lines.Count; i++)
            {
                lines[i] = FixLineBrackets(lines[i], ref bracketsFixed);
            }

            result = string.Concat(lines);
        }

        var spacesChanged = false;
        if (options.NormalizeSpaces)
        {
            var normalized = NormalizeSpaces(result);
            spacesChanged = normalized != result;
            result = normalized;
        }

        return new BidiCleanResult(result, marks, bracketsFixed, spacesChanged);
    }

    public static bool IsDirectionMark(char c) =>
        c is '‎' or '‏' or '؜' or (>= '‪' and <= '‮') or (>= '⁦' and <= '⁩');

    public static bool IsZeroWidth(char c) => c is '​' or '⁠' or '﻿';

    private static string FixLineBrackets(string line, ref int fixedPairs)
    {
        var chars = line.ToCharArray();
        foreach (var (open, close) in BracketPairs)
        {
            if (!IsBalanced(chars, open, close) && IsBalanced(chars, close, open))
            {
                for (var i = 0; i < chars.Length; i++)
                {
                    if (chars[i] == open)
                    {
                        chars[i] = close;
                    }
                    else if (chars[i] == close)
                    {
                        chars[i] = open;
                        fixedPairs++;
                    }
                }
            }
        }

        return new string(chars);
    }

    private static bool IsBalanced(char[] chars, char open, char close)
    {
        var depth = 0;
        var any = false;
        foreach (var c in chars)
        {
            if (c == open)
            {
                depth++;
                any = true;
            }
            else if (c == close)
            {
                depth--;
                any = true;
                if (depth < 0)
                {
                    return false;
                }
            }
        }

        return any && depth == 0;
    }

    private static string NormalizeSpaces(string text)
    {
        var builder = new StringBuilder(text.Length);
        var previousSpace = false;
        foreach (var raw in text)
        {
            var c = raw is ' ' or ' ' or ' ' ? ' ' : raw;
            if (c == ' ')
            {
                if (previousSpace)
                {
                    continue;
                }

                previousSpace = true;
            }
            else
            {
                previousSpace = false;
            }

            builder.Append(c);
        }

        // Trim spaces at line ends (but keep leading indentation and the line breaks themselves).
        var lines = builder.ToString().Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var hasCr = lines[i].EndsWith('\r');
            var body = hasCr ? lines[i][..^1] : lines[i];
            lines[i] = body.TrimEnd(' ') + (hasCr ? "\r" : string.Empty);
        }

        return string.Join('\n', lines);
    }

    private static List<string> SplitKeepingNewlines(string text)
    {
        var parts = new List<string>();
        var start = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '\n')
            {
                parts.Add(text[start..(i + 1)]);
                start = i + 1;
            }
        }

        parts.Add(text[start..]);
        return parts;
    }
}
