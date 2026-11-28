using LayoutFix.Core.Layouts;

namespace LayoutFix.Core.Models;

/// <summary>User preferences persisted to %APPDATA%\LayoutFix\settings.json.</summary>
public sealed record AppSettings
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;
    public bool LaunchWithWindows { get; init; }
    public string FixHotkey { get; init; } = HotkeyPreset.DefaultFixId;
    public string CleanHotkey { get; init; } = HotkeyPreset.DefaultCleanId;
    public IReadOnlyList<KeyboardLayoutId> EnabledLayouts { get; init; } =
        [KeyboardLayoutId.English, KeyboardLayoutId.Hebrew, KeyboardLayoutId.Russian];

    /// <summary>After fixing, switch the active keyboard layout to the one the text was meant for.</summary>
    public bool SwitchLayoutAfterFix { get; init; } = true;

    /// <summary>With nothing selected, select and fix the word just before the cursor.</summary>
    public bool FixWordBeforeCursorWhenNothingSelected { get; init; } = true;

    /// <summary>Put the previous clipboard content back after pasting the result.</summary>
    public bool RestoreClipboard { get; init; } = true;

    public bool ShowNotifications { get; init; } = true;

    /// <summary>Keep the tray icon next to the clock instead of under the ^ overflow (Windows 11).</summary>
    public bool KeepTrayIconVisible { get; init; } = true;
    public bool HotkeysPaused { get; init; }

    public AppSettings Normalize()
    {
        var layouts = (EnabledLayouts ?? [])
            .Where(Enum.IsDefined)
            .Distinct()
            .OrderBy(l => l)
            .ToList();
        if (layouts.Count < 2)
        {
            layouts = [KeyboardLayoutId.English, KeyboardLayoutId.Hebrew, KeyboardLayoutId.Russian];
        }

        var fix = HotkeyPreset.Find(FixHotkey, HotkeyPreset.DefaultFixId).Id;
        var clean = HotkeyPreset.Find(CleanHotkey, HotkeyPreset.DefaultCleanId).Id;
        if (fix == clean)
        {
            clean = fix == HotkeyPreset.DefaultCleanId ? HotkeyPreset.DefaultFixId : HotkeyPreset.DefaultCleanId;
        }

        return this with
        {
            SchemaVersion = CurrentSchemaVersion,
            EnabledLayouts = layouts,
            FixHotkey = fix,
            CleanHotkey = clean,
        };
    }

    /// <summary>Value equality including the layout list (records compare lists by reference).</summary>
    public bool SameAs(AppSettings other) =>
        this with { EnabledLayouts = [] } == other with { EnabledLayouts = [] }
        && EnabledLayouts.SequenceEqual(other.EnabledLayouts);
}
