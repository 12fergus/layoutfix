using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;

namespace LayoutFix.App.Services;

/// <summary>Clipboard access with retries (another program may hold the clipboard open for a moment). UI thread only.</summary>
internal static class ClipboardHelper
{
    public static string? TryGetText() =>
        Retry(() => Clipboard.ContainsText(TextDataFormat.UnicodeText) ? Clipboard.GetText(TextDataFormat.UnicodeText) : null);

    public static bool TrySetText(string text) => Retry(() =>
    {
        Clipboard.SetDataObject(new DataObject(DataFormats.UnicodeText, text), copy: true);
        return true;
    });

    /// <summary>Copies every format the clipboard can hand over, so it can be put back afterwards.</summary>
    public static DataObject? TryCapture() => Retry(() =>
    {
        var source = Clipboard.GetDataObject();
        if (source is null)
        {
            return null;
        }

        var copy = new DataObject();
        var any = false;
        foreach (var format in source.GetFormats(autoConvert: false))
        {
            try
            {
                var data = source.GetData(format, autoConvert: false);
                if (data is not null)
                {
                    copy.SetData(format, data);
                    any = true;
                }
            }
            catch (Exception ex) when (ex is COMException or ExternalException or OutOfMemoryException or InvalidOperationException)
            {
                // Some formats are only available through delayed rendering; skip them.
            }
        }

        return any ? copy : null;
    });

    public static void TryRestore(DataObject? snapshot)
    {
        if (snapshot is not null)
        {
            Retry(() =>
            {
                Clipboard.SetDataObject(snapshot, copy: true);
                return true;
            });
        }
    }

    private static T? Retry<T>(Func<T?> action)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            try
            {
                return action();
            }
            catch (Exception ex) when (ex is COMException or ExternalException)
            {
                Thread.Sleep(30);
            }
        }

        return default;
    }
}
