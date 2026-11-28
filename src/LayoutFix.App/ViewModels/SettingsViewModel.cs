using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using LayoutFix.Core.Layouts;
using LayoutFix.Core.Models;
using LayoutFix.Core.Services;
using LayoutFix.Core.Text;

namespace LayoutFix.App.ViewModels;

public sealed class SettingsViewModel : ViewModelBase
{
    private readonly ISettingsService _settings;
    private readonly IStartupService _startup;
    private HotkeyPreset _fixHotkey;
    private HotkeyPreset _cleanHotkey;
    private bool _english;
    private bool _hebrew;
    private bool _russian;
    private bool _switchLayoutAfterFix;
    private bool _fixWordBeforeCursor;
    private bool _restoreClipboard;
    private bool _showNotifications;
    private bool _launchWithWindows;
    private bool _keepTrayIconVisible;
    private string _tryText = "ghbdtn akuo руддщ";
    private string _tryResult = string.Empty;
    private string? _error;

    public SettingsViewModel(ISettingsService settings, IStartupService startup)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _startup = startup ?? throw new ArgumentNullException(nameof(startup));

        var s = settings.Current;
        _fixHotkey = HotkeyPreset.Find(s.FixHotkey, HotkeyPreset.DefaultFixId);
        _cleanHotkey = HotkeyPreset.Find(s.CleanHotkey, HotkeyPreset.DefaultCleanId);
        _english = s.EnabledLayouts.Contains(KeyboardLayoutId.English);
        _hebrew = s.EnabledLayouts.Contains(KeyboardLayoutId.Hebrew);
        _russian = s.EnabledLayouts.Contains(KeyboardLayoutId.Russian);
        _switchLayoutAfterFix = s.SwitchLayoutAfterFix;
        _fixWordBeforeCursor = s.FixWordBeforeCursorWhenNothingSelected;
        _restoreClipboard = s.RestoreClipboard;
        _showNotifications = s.ShowNotifications;
        _launchWithWindows = s.LaunchWithWindows;
        _keepTrayIconVisible = s.KeepTrayIconVisible;
        UpdateTryResult();
    }

    public IReadOnlyList<HotkeyPreset> HotkeyPresets => HotkeyPreset.All;

    public HotkeyPreset FixHotkey { get => _fixHotkey; set => SetProperty(ref _fixHotkey, value); }
    public HotkeyPreset CleanHotkey { get => _cleanHotkey; set => SetProperty(ref _cleanHotkey, value); }

    public bool English { get => _english; set { if (SetProperty(ref _english, value)) UpdateTryResult(); } }
    public bool Hebrew { get => _hebrew; set { if (SetProperty(ref _hebrew, value)) UpdateTryResult(); } }
    public bool Russian { get => _russian; set { if (SetProperty(ref _russian, value)) UpdateTryResult(); } }

    public bool SwitchLayoutAfterFix { get => _switchLayoutAfterFix; set => SetProperty(ref _switchLayoutAfterFix, value); }
    public bool FixWordBeforeCursor { get => _fixWordBeforeCursor; set => SetProperty(ref _fixWordBeforeCursor, value); }
    public bool RestoreClipboard { get => _restoreClipboard; set => SetProperty(ref _restoreClipboard, value); }
    public bool ShowNotifications { get => _showNotifications; set => SetProperty(ref _showNotifications, value); }
    public bool LaunchWithWindows { get => _launchWithWindows; set => SetProperty(ref _launchWithWindows, value); }
    public bool KeepTrayIconVisible { get => _keepTrayIconVisible; set => SetProperty(ref _keepTrayIconVisible, value); }

    public string TryText
    {
        get => _tryText;
        set
        {
            if (SetProperty(ref _tryText, value))
            {
                UpdateTryResult();
            }
        }
    }

    public string TryResult { get => _tryResult; private set => SetProperty(ref _tryResult, value); }

    public string? Error
    {
        get => _error;
        private set
        {
            if (SetProperty(ref _error, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool HasError => Error is not null;

    public bool Save()
    {
        Error = null;
        var layouts = SelectedLayouts();
        if (layouts.Count < 2)
        {
            Error = "Turn on at least two keyboard layouts.";
            return false;
        }

        if (FixHotkey.Id == CleanHotkey.Id)
        {
            Error = "The two actions need different shortcuts.";
            return false;
        }

        var launch = LaunchWithWindows;
        try
        {
            if (_startup.IsEnabled() != launch)
            {
                _startup.SetEnabled(launch);
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or System.IO.IOException)
        {
            Error = $"Could not update Windows startup registration: {ex.Message}";
            return false;
        }

        try
        {
            _settings.Update(s => s with
            {
                FixHotkey = FixHotkey.Id,
                CleanHotkey = CleanHotkey.Id,
                EnabledLayouts = layouts,
                SwitchLayoutAfterFix = SwitchLayoutAfterFix,
                FixWordBeforeCursorWhenNothingSelected = FixWordBeforeCursor,
                RestoreClipboard = RestoreClipboard,
                ShowNotifications = ShowNotifications,
                LaunchWithWindows = launch,
                KeepTrayIconVisible = KeepTrayIconVisible,
            });
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.IO.IOException)
        {
            Error = $"Could not save settings: {ex.Message}";
            return false;
        }

        return true;
    }

    private List<KeyboardLayoutId> SelectedLayouts()
    {
        var layouts = new List<KeyboardLayoutId>();
        if (English) layouts.Add(KeyboardLayoutId.English);
        if (Hebrew) layouts.Add(KeyboardLayoutId.Hebrew);
        if (Russian) layouts.Add(KeyboardLayoutId.Russian);
        return layouts;
    }

    private void UpdateTryResult()
    {
        var text = TryText ?? string.Empty;
        var builder = new StringBuilder();
        var analysis = LayoutFixer.Analyze(text, SelectedLayouts());
        if (analysis is null)
        {
            builder.AppendLine("Layout fix: nothing to convert.");
        }
        else
        {
            builder.AppendLine($"Typed with the {analysis.Source} layout.");
            var rank = 1;
            foreach (var candidate in analysis.Candidates)
            {
                builder.AppendLine($"{(rank == 1 ? "Best guess" : $"Press again ({rank})")} → {candidate.Target}: {candidate.Text}");
                rank++;
            }
        }

        var cleaned = BidiCleaner.Clean(text);
        builder.Append(cleaned.Changed
            ? $"RTL/LTR clean: removed {cleaned.MarksRemoved} hidden marks, fixed {cleaned.BracketPairsFixed} bracket pairs{(cleaned.SpacesChanged ? ", tidied spaces" : string.Empty)}."
            : "RTL/LTR clean: nothing to clean.");
        TryResult = builder.ToString();
    }
}
