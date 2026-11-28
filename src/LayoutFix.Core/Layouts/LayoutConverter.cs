using System.Text;

namespace LayoutFix.Core.Layouts;

public static class LayoutConverter
{
    /// <summary>
    /// Re-types <paramref name="text"/> as if the same keys had been pressed with <paramref name="to"/> active.
    /// Characters the source layout cannot produce (digits stay identical anyway, spaces, emoji, other
    /// scripts) are kept unchanged.
    /// </summary>
    public static string Convert(string text, KeyboardLayout from, KeyboardLayout to)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (ReferenceEquals(from, to))
        {
            return text;
        }

        var builder = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            builder.Append(from.TryGetPosition(c, out var key, out var shift) ? to.CharAt(key, shift) : c);
        }

        return builder.ToString();
    }

    /// <summary>
    /// Guesses which layout the text was typed with, by counting letters of each script.
    /// Returns null when the text contains no letters of any supported layout.
    /// </summary>
    public static KeyboardLayout? DetectSource(string text, IEnumerable<KeyboardLayout>? candidates = null)
    {
        var layouts = (candidates ?? KeyboardLayout.All).ToList();
        KeyboardLayout? best = null;
        var bestCount = 0;
        foreach (var layout in layouts)
        {
            var count = text.Count(layout.IsOwnLetter);
            if (count > bestCount)
            {
                best = layout;
                bestCount = count;
            }
        }

        return best;
    }
}
