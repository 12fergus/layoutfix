namespace LayoutFix.Core.Layouts;

/// <summary>
/// Characters produced by each physical key of a standard 47-key typing block, in US-QWERTY key order,
/// without and with Shift. Converting between layouts means: find the key (and Shift state) that produced
/// a character in the source layout, and emit what the same key produces in the target layout.
/// </summary>
public sealed class KeyboardLayout
{
    private readonly Dictionary<char, (int Key, bool Shift)> _positions = new();

    private KeyboardLayout(KeyboardLayoutId id, string name, ushort primaryLanguageId, string unshifted, string shifted,
        Func<char, bool> isLetter)
    {
        if (unshifted.Length != KeyCount || shifted.Length != KeyCount)
        {
            throw new ArgumentException($"Layout {name} must define exactly {KeyCount} keys.");
        }

        Id = id;
        Name = name;
        PrimaryLanguageId = primaryLanguageId;
        Unshifted = unshifted;
        Shifted = shifted;
        _isLetter = isLetter;

        for (var i = 0; i < KeyCount; i++)
        {
            _positions.TryAdd(unshifted[i], (i, false));
        }

        for (var i = 0; i < KeyCount; i++)
        {
            _positions.TryAdd(shifted[i], (i, true));
        }
    }

    private readonly Func<char, bool> _isLetter;

    public const int KeyCount = 47;

    public KeyboardLayoutId Id { get; }

    public string Name { get; }

    /// <summary>Windows primary language id (LANG_ENGLISH 0x09, LANG_HEBREW 0x0D, LANG_RUSSIAN 0x19).</summary>
    public ushort PrimaryLanguageId { get; }

    public string Unshifted { get; }

    public string Shifted { get; }

    /// <summary>True for letters of this layout's own script (used to detect which layout text was typed in).</summary>
    public bool IsOwnLetter(char c) => _isLetter(c);

    public bool TryGetPosition(char c, out int key, out bool shift)
    {
        if (_positions.TryGetValue(c, out var position))
        {
            key = position.Key;
            shift = position.Shift;
            return true;
        }

        key = -1;
        shift = false;
        return false;
    }

    public char CharAt(int key, bool shift) => shift ? Shifted[key] : Unshifted[key];

    // Key order: ` 1-0 - = | q..p [ ] \ | a..l ; ' | z..m , . /
    public static KeyboardLayout English { get; } = new(
        KeyboardLayoutId.English, "English", 0x09,
        "`1234567890-=qwertyuiop[]\\asdfghjkl;'zxcvbnm,./",
        "~!@#$%^&*()_+QWERTYUIOP{}|ASDFGHJKL:\"ZXCVBNM<>?",
        c => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z');

    /// <summary>
    /// Windows "Hebrew (Standard)". Shift produces the same characters as the US layout (Latin capitals and
    /// symbols), so those map to themselves. Brackets are kept as on the US layout.
    /// </summary>
    public static KeyboardLayout Hebrew { get; } = new(
        KeyboardLayoutId.Hebrew, "Hebrew", 0x0D,
        ";1234567890-=/'קראטוןםפ[]\\שדגכעיחלךף,זסבהנמצתץ.",
        "~!@#$%^&*()_+QWERTYUIOP{}|ASDFGHJKL:\"ZXCVBNM<>?",
        c => c is >= 'א' and <= 'ת');

    /// <summary>Windows "Russian" (ЙЦУКЕН).</summary>
    public static KeyboardLayout Russian { get; } = new(
        KeyboardLayoutId.Russian, "Russian", 0x19,
        "ё1234567890-=йцукенгшщзхъ\\фывапролджэячсмитьбю.",
        "Ё!\"№;%:?*()_+ЙЦУКЕНГШЩЗХЪ/ФЫВАПРОЛДЖЭЯЧСМИТЬБЮ,",
        c => c is >= 'А' and <= 'я' or 'ё' or 'Ё');

    public static IReadOnlyList<KeyboardLayout> All { get; } = [English, Hebrew, Russian];

    public static KeyboardLayout Get(KeyboardLayoutId id) => id switch
    {
        KeyboardLayoutId.English => English,
        KeyboardLayoutId.Hebrew => Hebrew,
        KeyboardLayoutId.Russian => Russian,
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null),
    };
}
