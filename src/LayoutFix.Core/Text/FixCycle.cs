namespace LayoutFix.Core.Text;

/// <summary>
/// Pressing the hotkey again on the text it just produced cycles: best guess → next guess → original.
/// </summary>
public sealed class FixCycle
{
    public static readonly TimeSpan CycleWindow = TimeSpan.FromSeconds(20);

    private List<string> _variants = [];
    private int _index;
    private string? _lastOutput;
    private DateTimeOffset _lastAt;

    /// <returns>The text to paste, or null when there is nothing to convert.</returns>
    public string? Next(string selection, IReadOnlyCollection<Layouts.KeyboardLayoutId> enabledLayouts, DateTimeOffset now)
    {
        if (_lastOutput is not null && selection == _lastOutput && now - _lastAt <= CycleWindow && _variants.Count > 1)
        {
            _index = (_index + 1) % _variants.Count;
        }
        else
        {
            var analysis = LayoutFixer.Analyze(selection, enabledLayouts);
            if (analysis is null)
            {
                Reset();
                return null;
            }

            _variants = analysis.Candidates.Select(c => c.Text).Append(selection).Distinct().ToList();
            _index = 0;
        }

        _lastOutput = _variants[_index];
        _lastAt = now;
        return _lastOutput;
    }

    public void Reset()
    {
        _variants = [];
        _index = 0;
        _lastOutput = null;
    }
}
