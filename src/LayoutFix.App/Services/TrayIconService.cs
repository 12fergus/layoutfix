using System;
using System.Drawing;
using System.IO;
using System.Windows;
using LayoutFix.App.Helpers;
using LayoutFix.Core.Models;
using Forms = System.Windows.Forms;

namespace LayoutFix.App.Services;

/// <summary>Tray icon, menu and balloon notifications. All NotifyIcon access happens on the UI thread.</summary>
public sealed class TrayIconService : INotifier, IDisposable
{
    private readonly IUiDispatcher _ui;
    private readonly Forms.NotifyIcon _notifyIcon;
    private readonly Icon _activeIcon;
    private readonly Icon _pausedIcon;
    private readonly Forms.ToolStripMenuItem _fixInfo;
    private readonly Forms.ToolStripMenuItem _cleanInfo;
    private readonly Forms.ToolStripMenuItem _pauseItem;
    private bool _disposed;

    public TrayIconService(IUiDispatcher ui)
    {
        _ui = ui ?? throw new ArgumentNullException(nameof(ui));
        _activeIcon = LoadIcon("tray.ico");
        _pausedIcon = LoadIcon("tray-paused.ico");

        var menu = new Forms.ContextMenuStrip();
        _fixInfo = new Forms.ToolStripMenuItem("Fix layout of selection") { Enabled = false };
        _cleanInfo = new Forms.ToolStripMenuItem("Clean RTL/LTR in selection") { Enabled = false };
        menu.Items.Add(_fixInfo);
        menu.Items.Add(_cleanInfo);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(new Forms.ToolStripMenuItem("Fix layout of clipboard text", null, (_, _) => FixClipboardRequested?.Invoke(this, EventArgs.Empty)));
        menu.Items.Add(new Forms.ToolStripMenuItem("Clean clipboard text", null, (_, _) => CleanClipboardRequested?.Invoke(this, EventArgs.Empty)));
        menu.Items.Add(new Forms.ToolStripSeparator());
        _pauseItem = new Forms.ToolStripMenuItem("Pause hotkeys", null, (_, _) => PauseToggled?.Invoke(this, EventArgs.Empty));
        menu.Items.Add(_pauseItem);
        menu.Items.Add(new Forms.ToolStripMenuItem("Settings…", null, (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty))
        {
            Font = new Font(Forms.SystemInformation.MenuFont, System.Drawing.FontStyle.Bold),
        });
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(new Forms.ToolStripMenuItem("Exit", null, (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty)));

        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = _activeIcon,
            Text = "LayoutFix",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _notifyIcon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
            {
                SettingsRequested?.Invoke(this, EventArgs.Empty);
            }
        };
    }

    public event EventHandler? SettingsRequested;
    public event EventHandler? FixClipboardRequested;
    public event EventHandler? CleanClipboardRequested;
    public event EventHandler? PauseToggled;
    public event EventHandler? ExitRequested;

    public void Update(HotkeyPreset fix, HotkeyPreset clean, bool paused)
    {
        if (_disposed)
        {
            return;
        }

        _fixInfo.Text = $"Fix layout of selection: {fix.Display}";
        _cleanInfo.Text = $"Clean RTL/LTR in selection: {clean.Display}";
        _pauseItem.Checked = paused;
        _notifyIcon.Icon = paused ? _pausedIcon : _activeIcon;
        var text = paused ? "LayoutFix — paused" : $"LayoutFix — {fix.Display} fixes layout";
        _notifyIcon.Text = text.Length > 127 ? text[..127] : text;
    }

    public void Info(string title, string message) => Show(title, message, Forms.ToolTipIcon.Info);

    public void Warn(string title, string message) => Show(title, message, Forms.ToolTipIcon.Warning);

    private void Show(string title, string message, Forms.ToolTipIcon icon) =>
        _ui.Post(() =>
        {
            if (!_disposed)
            {
                _notifyIcon.ShowBalloonTip(4000, title, message, icon);
            }
        });

    private static Icon LoadIcon(string fileName)
    {
        var info = Application.GetResourceStream(new Uri($"pack://application:,,,/Resources/{fileName}"))
            ?? throw new FileNotFoundException($"Embedded icon '{fileName}' was not found.");
        using var stream = info.Stream;
        return new Icon(stream, Forms.SystemInformation.SmallIconSize);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _notifyIcon.Visible = false;
        _notifyIcon.ContextMenuStrip?.Dispose();
        _notifyIcon.Dispose();
        _activeIcon.Dispose();
        _pausedIcon.Dispose();
    }
}
