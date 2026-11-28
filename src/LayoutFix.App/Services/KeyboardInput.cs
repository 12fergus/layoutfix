using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using LayoutFix.App.Native;
using LayoutFix.Core.Layouts;

namespace LayoutFix.App.Services;

/// <summary>Synthesised key presses and keyboard-layout switching for the foreground app.</summary>
internal static class KeyboardInput
{
    private static readonly ushort[] Modifiers = [Win32.VK_SHIFT, Win32.VK_CONTROL, Win32.VK_MENU, Win32.VK_LWIN, Win32.VK_RWIN];

    /// <summary>
    /// Waits until the user lets go of the hotkey's modifiers; otherwise our Ctrl+C would arrive as e.g. Ctrl+Shift+C.
    /// </summary>
    public static async Task WaitForModifiersReleasedAsync(TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (Modifiers.Any(IsDown) && DateTime.UtcNow < deadline)
        {
            await Task.Delay(15);
        }
    }

    public static void Ctrl(ushort key) => Chord(Win32.VK_CONTROL, key);

    public static void CtrlShiftLeft() => Chord(Win32.VK_CONTROL, Win32.VK_SHIFT, Win32.VK_LEFT);

    /// <summary>Asks the window to switch to an installed layout of the given language. Returns false if none is installed.</summary>
    public static bool SwitchLayout(IntPtr window, KeyboardLayoutId layoutId)
    {
        if (window == IntPtr.Zero)
        {
            return false;
        }

        var primaryLanguage = KeyboardLayout.Get(layoutId).PrimaryLanguageId;
        var count = Win32.GetKeyboardLayoutList(0, null);
        if (count <= 0)
        {
            return false;
        }

        var layouts = new IntPtr[count];
        Win32.GetKeyboardLayoutList(count, layouts);
        var match = layouts.FirstOrDefault(hkl => (hkl.ToInt64() & 0x3FF) == primaryLanguage);
        return match != IntPtr.Zero && Win32.PostMessage(window, Win32.WM_INPUTLANGCHANGEREQUEST, IntPtr.Zero, match);
    }

    private static bool IsDown(ushort vk) => (Win32.GetAsyncKeyState(vk) & 0x8000) != 0;

    private static void Chord(params ushort[] keys)
    {
        var inputs = keys.Select(k => Key(k, up: false))
            .Concat(keys.Reverse().Select(k => Key(k, up: true)))
            .ToArray();
        Win32.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Win32.INPUT>());
    }

    private static Win32.INPUT Key(ushort vk, bool up)
    {
        var flags = up ? Win32.KEYEVENTF_KEYUP : 0;
        if (vk == Win32.VK_LEFT)
        {
            flags |= Win32.KEYEVENTF_EXTENDEDKEY;
        }

        return new Win32.INPUT
        {
            type = Win32.INPUT_KEYBOARD,
            U = new Win32.InputUnion { ki = new Win32.KEYBDINPUT { wVk = vk, dwFlags = flags } },
        };
    }
}
