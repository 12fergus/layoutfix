using System;
using System.Runtime.Versioning;
using LayoutFix.Core.Services;
using Microsoft.Win32;

namespace LayoutFix.App.Services;

/// <summary>
/// Per-user "launch at sign-in" via HKCU\...\Run. No administrator rights needed. The launch only opens the
/// app in the tray (with --startup).
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class StartupService : IStartupService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "LayoutFix";

    private readonly string _executablePath;

    public StartupService(string? executablePath = null)
    {
        _executablePath = executablePath ?? Environment.ProcessPath
            ?? throw new InvalidOperationException("Cannot determine the executable path.");
    }

    public string CommandLine => $"\"{_executablePath}\" {IStartupService.StartupArgument}";

    public bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
        return key?.GetValue(ValueName) is string value
            && string.Equals(value.Trim(), CommandLine, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>True if any LayoutFix entry exists, even one pointing at an old location.</summary>
    public bool HasAnyEntry()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
        return key?.GetValue(ValueName) is string;
    }

    public void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true)
            ?? throw new UnauthorizedAccessException("Cannot open the Windows startup registry key.");

        if (enabled)
        {
            key.SetValue(ValueName, CommandLine, RegistryValueKind.String);
        }
        else
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }
}
