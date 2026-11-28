namespace LayoutFix.Core.Services;

/// <summary>Registers LayoutFix to start when the user signs in to Windows.</summary>
public interface IStartupService
{
    /// <summary>Command-line switch passed when launched at sign-in. Starts in the tray.</summary>
    const string StartupArgument = "--startup";

    bool IsEnabled();

    void SetEnabled(bool enabled);
}
