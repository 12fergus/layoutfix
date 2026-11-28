namespace LayoutFix.Core.Models;

[Flags]
public enum HotkeyModifiers : uint
{
    None = 0,
    Alt = 0x0001,
    Control = 0x0002,
    Shift = 0x0004,
}

/// <summary>A global shortcut. <see cref="VirtualKey"/> is a Windows virtual-key code.</summary>
public sealed record HotkeyPreset(string Id, string Display, HotkeyModifiers Modifiers, uint VirtualKey)
{
    private const uint VkPause = 0x13;
    private const uint VkF9 = 0x78;
    private const uint VkF10 = 0x79;
    private const uint VkF11 = 0x7A;
    private const uint VkF12 = 0x7B;

    public const string DefaultFixId = "CtrlShiftF12";
    public const string DefaultCleanId = "CtrlShiftF11";

    public static IReadOnlyList<HotkeyPreset> All { get; } =
    [
        new("CtrlShiftF12", "Ctrl+Shift+F12", HotkeyModifiers.Control | HotkeyModifiers.Shift, VkF12),
        new("CtrlShiftF11", "Ctrl+Shift+F11", HotkeyModifiers.Control | HotkeyModifiers.Shift, VkF11),
        new("CtrlShiftF10", "Ctrl+Shift+F10", HotkeyModifiers.Control | HotkeyModifiers.Shift, VkF10),
        new("CtrlShiftF9", "Ctrl+Shift+F9", HotkeyModifiers.Control | HotkeyModifiers.Shift, VkF9),
        new("Pause", "Pause/Break", HotkeyModifiers.None, VkPause),
        new("ShiftPause", "Shift+Pause/Break", HotkeyModifiers.Shift, VkPause),
        new("CtrlPause", "Ctrl+Pause/Break", HotkeyModifiers.Control, VkPause),
    ];

    public static HotkeyPreset Find(string? id, string fallbackId) =>
        All.FirstOrDefault(p => p.Id == id) ?? All.First(p => p.Id == fallbackId);
}
