using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using LayoutFix.App.Native;
using LayoutFix.Core.Models;

namespace LayoutFix.App.Services;

/// <summary>Global hotkeys via RegisterHotKey on a message-only window. Use from the UI thread.</summary>
public sealed class HotkeyService : IDisposable
{
    private static readonly IntPtr HwndMessage = new(-3);

    private readonly HwndSource _source;
    private readonly Dictionary<int, Action> _handlers = new();
    private int _nextId = 1;

    public HotkeyService()
    {
        var parameters = new HwndSourceParameters("LayoutFix.Hotkeys")
        {
            Width = 0,
            Height = 0,
            WindowStyle = 0,
            ParentWindow = HwndMessage,
        };
        _source = new HwndSource(parameters);
        _source.AddHook(WndProc);
    }

    /// <returns>Null on success, otherwise a message explaining why the shortcut is unavailable.</returns>
    public string? Register(HotkeyPreset preset, Action handler)
    {
        var id = _nextId++;
        if (!Win32.RegisterHotKey(_source.Handle, id, (uint)preset.Modifiers | Win32.MOD_NOREPEAT, preset.VirtualKey))
        {
            var error = Marshal.GetLastWin32Error();
            return $"{preset.Display} is already used by another program ({new Win32Exception(error).Message}). Pick another shortcut in Settings.";
        }

        _handlers[id] = handler;
        return null;
    }

    public void UnregisterAll()
    {
        foreach (var id in _handlers.Keys)
        {
            Win32.UnregisterHotKey(_source.Handle, id);
        }

        _handlers.Clear();
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Win32.WM_HOTKEY && _handlers.TryGetValue(wParam.ToInt32(), out var handler))
        {
            handled = true;
            handler();
        }

        return IntPtr.Zero;
    }

    public void Dispose()
    {
        UnregisterAll();
        _source.RemoveHook(WndProc);
        _source.Dispose();
    }
}
