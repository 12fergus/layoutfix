using LayoutFix.Core.Layouts;
using LayoutFix.Core.Models;
using LayoutFix.Core.Services;

namespace LayoutFix.Core.Tests;

public sealed class SettingsTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "layoutfix-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_dir))
        {
            Directory.Delete(_dir, recursive: true);
        }
    }

    [Fact]
    public void Defaults_AreSensible()
    {
        var s = new SettingsService(_dir).Load();

        Assert.Equal(HotkeyPreset.DefaultFixId, s.FixHotkey);
        Assert.Equal(HotkeyPreset.DefaultCleanId, s.CleanHotkey);
        Assert.Equal(3, s.EnabledLayouts.Count);
        Assert.True(s.SwitchLayoutAfterFix);
        Assert.True(s.RestoreClipboard);
        Assert.False(s.LaunchWithWindows);
    }

    [Fact]
    public void SaveThenLoad_RoundTrips()
    {
        var expected = new AppSettings
        {
            LaunchWithWindows = true,
            FixHotkey = "Pause",
            CleanHotkey = "ShiftPause",
            EnabledLayouts = [KeyboardLayoutId.English, KeyboardLayoutId.Hebrew],
            SwitchLayoutAfterFix = false,
            FixWordBeforeCursorWhenNothingSelected = false,
            RestoreClipboard = false,
            ShowNotifications = false,
            HotkeysPaused = true,
        };

        new SettingsService(_dir).Save(expected);
        var actual = new SettingsService(_dir).Load();

        Assert.True(expected.SameAs(actual));
    }

    [Fact]
    public void Normalize_FixesInvalidValues()
    {
        var s = new AppSettings
        {
            FixHotkey = "Nope",
            CleanHotkey = HotkeyPreset.DefaultFixId,
            EnabledLayouts = [KeyboardLayoutId.Russian],
        }.Normalize();

        Assert.Equal(HotkeyPreset.DefaultFixId, s.FixHotkey);
        Assert.Equal(HotkeyPreset.DefaultCleanId, s.CleanHotkey);
        Assert.Equal(3, s.EnabledLayouts.Count);
    }

    [Fact]
    public void CorruptFile_FallsBackToDefaults()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, SettingsService.FileName), "{ broken");
        var service = new SettingsService(_dir);

        var s = service.Load();

        Assert.True(new AppSettings().SameAs(s));
        Assert.Equal(SettingsLoadOutcome.RecoveredFromCorruption, service.LastLoadOutcome);
    }

    [Fact]
    public void HotkeyPresets_HaveUniqueIds() =>
        Assert.Equal(HotkeyPreset.All.Count, HotkeyPreset.All.Select(p => p.Id).Distinct().Count());
}
