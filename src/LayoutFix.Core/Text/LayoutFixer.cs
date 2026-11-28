using LayoutFix.Core.Layouts;

namespace LayoutFix.Core.Text;

public sealed record ConversionCandidate(KeyboardLayoutId Target, string Text, double Score);

public sealed record FixAnalysis(KeyboardLayoutId Source, IReadOnlyList<ConversionCandidate> Candidates)
{
    public ConversionCandidate Best => Candidates[0];
}

/// <summary>Detects which layout text was typed with and ranks the conversions into the other enabled layouts.</summary>
public static class LayoutFixer
{
    /// <returns>Null when the text has nothing to convert (no letters of any enabled layout, or one layout only).</returns>
    public static FixAnalysis? Analyze(string text, IReadOnlyCollection<KeyboardLayoutId> enabledLayouts)
    {
        ArgumentNullException.ThrowIfNull(text);
        var layouts = enabledLayouts.Distinct().Select(KeyboardLayout.Get).ToList();
        if (layouts.Count < 2)
        {
            return null;
        }

        var source = LayoutConverter.DetectSource(text, layouts);
        if (source is null)
        {
            return null;
        }

        var candidates = layouts
            .Where(l => l != source)
            .Select(target =>
            {
                var converted = LayoutConverter.Convert(text, source, target);
                return new ConversionCandidate(target.Id, converted, LanguageScorer.Score(converted, target.Id));
            })
            .OrderByDescending(c => c.Score)
            .ToList();

        return new FixAnalysis(source.Id, candidates);
    }
}
