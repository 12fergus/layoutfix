using System;
using System.Threading.Tasks;
using LayoutFix.App.Helpers;
using LayoutFix.App.Native;
using LayoutFix.Core.Layouts;
using LayoutFix.Core.Services;
using LayoutFix.Core.Text;

namespace LayoutFix.App.Services;

public enum TextAction
{
    FixLayout,
    CleanBidi,
}

public interface INotifier
{
    void Info(string title, string message);

    void Warn(string title, string message);
}

/// <summary>
/// Reads the selection in the foreground app (Ctrl+C), transforms it, and pastes the result back (Ctrl+V).
/// Runs on the UI thread; awaits keep the UI responsive while other apps process the keystrokes.
/// </summary>
public sealed class TextActionService
{
    private static readonly TimeSpan CopyTimeout = TimeSpan.FromMilliseconds(700);

    private readonly ISettingsService _settings;
    private readonly INotifier _notifier;
    private readonly FixCycle _cycle = new();
    private bool _busy;

    public TextActionService(ISettingsService settings, INotifier notifier)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _notifier = notifier ?? throw new ArgumentNullException(nameof(notifier));
    }

    public async Task RunOnSelectionAsync(TextAction action)
    {
        if (_busy)
        {
            return;
        }

        _busy = true;
        try
        {
            var settings = _settings.Current;
            await KeyboardInput.WaitForModifiersReleasedAsync(TimeSpan.FromSeconds(1.5));
            var window = Win32.GetForegroundWindow();
            var snapshot = settings.RestoreClipboard ? ClipboardHelper.TryCapture() : null;

            var text = await CopySelectionAsync();
            if (text is null && action == TextAction.FixLayout && settings.FixWordBeforeCursorWhenNothingSelected)
            {
                KeyboardInput.CtrlShiftLeft();
                await Task.Delay(60);
                text = await CopySelectionAsync();
            }

            if (string.IsNullOrEmpty(text))
            {
                ClipboardHelper.TryRestore(snapshot);
                Notify(warn: true, "Nothing selected",
                    "Select the text first. If the app runs as administrator, LayoutFix cannot read it.");
                return;
            }

            var result = Transform(action, text, out var targetLayout);
            if (result is null)
            {
                ClipboardHelper.TryRestore(snapshot);
                Notify(warn: false, "Nothing to fix",
                    action == TextAction.FixLayout ? "No English, Hebrew or Russian letters in the selection." : "The text is already clean.");
                return;
            }

            if (!ClipboardHelper.TrySetText(result))
            {
                ClipboardHelper.TryRestore(snapshot);
                Notify(warn: true, "Clipboard busy", "Another program is holding the clipboard. Try again.");
                return;
            }

            await Task.Delay(40);
            KeyboardInput.Ctrl(Win32.VK_V);
            await Task.Delay(250);

            if (targetLayout is { } layout && settings.SwitchLayoutAfterFix)
            {
                KeyboardInput.SwitchLayout(window, layout);
            }

            if (snapshot is not null)
            {
                await Task.Delay(250);
                ClipboardHelper.TryRestore(snapshot);
            }
        }
        catch (Exception ex)
        {
            ErrorLog.Write($"{action} on selection failed", ex);
            Notify(warn: true, "LayoutFix error", ex.Message);
        }
        finally
        {
            _busy = false;
        }
    }

    /// <summary>Transforms the clipboard text in place, without touching any app (tray menu commands).</summary>
    public void RunOnClipboard(TextAction action)
    {
        var text = ClipboardHelper.TryGetText();
        if (string.IsNullOrEmpty(text))
        {
            Notify(warn: true, "Clipboard is empty", "Copy some text first.");
            return;
        }

        var result = Transform(action, text, out _);
        if (result is null)
        {
            Notify(warn: false, "Nothing to fix", "The clipboard text needs no changes.");
            return;
        }

        if (ClipboardHelper.TrySetText(result))
        {
            Notify(warn: false, "Clipboard updated", Preview(result));
        }
    }

    private string? Transform(TextAction action, string text, out KeyboardLayoutId? targetLayout)
    {
        targetLayout = null;
        if (action == TextAction.FixLayout)
        {
            var result = _cycle.Next(text, _settings.Current.EnabledLayouts, DateTimeOffset.Now);
            if (result is not null)
            {
                targetLayout = LayoutConverter.DetectSource(result)?.Id;
            }

            return result;
        }

        var cleaned = BidiCleaner.Clean(text);
        return cleaned.Changed ? cleaned.Text : null;
    }

    private static async Task<string?> CopySelectionAsync()
    {
        var before = Win32.GetClipboardSequenceNumber();
        KeyboardInput.Ctrl(Win32.VK_C);

        var deadline = DateTime.UtcNow + CopyTimeout;
        while (DateTime.UtcNow < deadline)
        {
            await Task.Delay(25);
            if (Win32.GetClipboardSequenceNumber() != before)
            {
                await Task.Delay(20); // let the source app finish writing all formats
                return ClipboardHelper.TryGetText();
            }
        }

        return null;
    }

    private void Notify(bool warn, string title, string message)
    {
        if (!_settings.Current.ShowNotifications && !warn)
        {
            return;
        }

        if (warn)
        {
            _notifier.Warn(title, message);
        }
        else
        {
            _notifier.Info(title, message);
        }
    }

    private static string Preview(string text) => text.Length <= 120 ? text : text[..117] + "…";
}
