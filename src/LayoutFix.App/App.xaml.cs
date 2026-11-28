using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using LayoutFix.App.Helpers;
using LayoutFix.App.Services;
using LayoutFix.App.ViewModels;
using LayoutFix.App.Views;
using LayoutFix.Core.Models;
using LayoutFix.Core.Services;

namespace LayoutFix.App;

/// <summary>Composition root: tray app with global hotkeys; the only window is Settings.</summary>
public partial class App : Application
{
    public const string HardwareRenderingArgument = "--hardware-rendering";

    private SingleInstanceGuard? _guard;
    private SettingsService? _settings;
    private TrayIconService? _tray;
    private HotkeyService? _hotkeys;
    private TextActionService? _actions;
    private StartupService? _startup;
    private SettingsWindow? _settingsWindow;
    private bool _exiting;

    protected override void OnStartup(StartupEventArgs e)
    {
        // Software rendering: avoids black windows with some GPU drivers (seen with Intel Iris Xe).
        if (!e.Args.Any(a => string.Equals(a, HardwareRenderingArgument, StringComparison.OrdinalIgnoreCase)))
        {
            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
        }

        base.OnStartup(e);

        _guard = new SingleInstanceGuard();
        if (!_guard.TryAcquire())
        {
            _guard.SignalExistingInstance();
            _guard.Dispose();
            _guard = null;
            Shutdown(0);
            return;
        }

        RegisterGlobalExceptionHandlers();

        var settingsService = new SettingsService(SettingsService.DefaultDirectory);
        _settings = settingsService;
        settingsService.Load();
        var firstRun = settingsService.LastLoadOutcome == SettingsLoadOutcome.CreatedDefaults;

        var ui = new WpfUiDispatcher(Dispatcher);
        var tray = new TrayIconService(ui);
        _tray = tray;
        _actions = new TextActionService(settingsService, tray);
        _hotkeys = new HotkeyService();
        _startup = new StartupService();

        tray.SettingsRequested += (_, _) => ShowSettings();
        tray.FixClipboardRequested += (_, _) => _actions?.RunOnClipboard(TextAction.FixLayout);
        tray.CleanClipboardRequested += (_, _) => _actions?.RunOnClipboard(TextAction.CleanBidi);
        tray.PauseToggled += (_, _) => settingsService.Update(s => s with { HotkeysPaused = !s.HotkeysPaused });
        tray.ExitRequested += (_, _) => Dispatcher.InvokeAsync(ExitApplication);
        settingsService.Changed += (_, s) => ui.Post(() =>
        {
            ApplyHotkeys();
            if (s.KeepTrayIconVisible)
            {
                TrayIconPromoter.TryPromote(Environment.ProcessPath);
            }
        });

        _guard.ListenForActivation(() => ui.Post(ShowSettings));
        SyncStartupRegistration(settingsService.Current);
        ApplyHotkeys();
        PromoteTrayIconSoon();

        if (firstRun)
        {
            // Persist defaults so the next start is not treated as a first run.
            settingsService.Save(settingsService.Current);
            ShowSettings();
        }
        else if (settingsService.LastLoadOutcome == SettingsLoadOutcome.RecoveredFromCorruption)
        {
            tray.Warn("Settings were reset", "The settings file was damaged and has been replaced with defaults.");
        }
    }

    private void ApplyHotkeys()
    {
        if (_hotkeys is null || _settings is null || _tray is null || _actions is null)
        {
            return;
        }

        var settings = _settings.Current;
        var fix = HotkeyPreset.Find(settings.FixHotkey, HotkeyPreset.DefaultFixId);
        var clean = HotkeyPreset.Find(settings.CleanHotkey, HotkeyPreset.DefaultCleanId);
        _hotkeys.UnregisterAll();
        _tray.Update(fix, clean, settings.HotkeysPaused);

        if (settings.HotkeysPaused)
        {
            return;
        }

        var actions = _actions;
        var errors = new[]
        {
            _hotkeys.Register(fix, () => _ = actions.RunOnSelectionAsync(TextAction.FixLayout)),
            _hotkeys.Register(clean, () => _ = actions.RunOnSelectionAsync(TextAction.CleanBidi)),
        }.Where(error => error is not null).ToList();

        if (errors.Count > 0)
        {
            _tray.Warn("Shortcut unavailable", string.Join(" ", errors));
        }
    }

    private void ShowSettings()
    {
        if (_settings is null || _startup is null || _exiting)
        {
            return;
        }

        if (_settingsWindow is not null)
        {
            _settingsWindow.Activate();
            return;
        }

        var window = new SettingsWindow(new SettingsViewModel(_settings, _startup));
        _settingsWindow = window;
        window.Closed += (_, _) => _settingsWindow = null;
        window.Show();
        window.Activate();
    }

    /// <summary>Pins the tray icon next to the clock (Windows 11). Windows creates its entry a few seconds after the icon first appears.</summary>
    private async void PromoteTrayIconSoon()
    {
        foreach (var seconds in new[] { 3, 15 })
        {
            await Task.Delay(TimeSpan.FromSeconds(seconds));
            if (_exiting || _settings?.Current.KeepTrayIconVisible != true)
            {
                return;
            }

            if (TrayIconPromoter.TryPromote(Environment.ProcessPath))
            {
                return;
            }
        }
    }

    private void SyncStartupRegistration(AppSettings settings)
    {
        if (_startup is null)
        {
            return;
        }

        try
        {
            if (settings.LaunchWithWindows && !_startup.IsEnabled())
            {
                _startup.SetEnabled(true);
            }
            else if (!settings.LaunchWithWindows && _startup.HasAnyEntry())
            {
                _startup.SetEnabled(false);
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            ErrorLog.Write("Startup registration sync failed", ex);
        }
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        base.OnSessionEnding(e);
        ExitApplication();
    }

    private void ExitApplication()
    {
        if (_exiting)
        {
            return;
        }

        _exiting = true;
        _settingsWindow?.Close();
        _hotkeys?.Dispose();
        _tray?.Dispose();
        _guard?.Dispose();
        _guard = null;
        Shutdown(0);
    }

    private void RegisterGlobalExceptionHandlers()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            ErrorLog.Write("Unhandled exception", args.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            ErrorLog.Write("Unobserved task exception", args.Exception);
            args.SetObserved();
        };
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        // A failed text action must not take the tray app down; log it and keep running.
        e.Handled = true;
        ErrorLog.Write("Unhandled UI exception", e.Exception);
        _tray?.Warn("LayoutFix error", $"{e.Exception.Message} (details in {ErrorLog.FilePath})");
    }
}
