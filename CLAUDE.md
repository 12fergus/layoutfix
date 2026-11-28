# LayoutFix: notes for agents and contributors

Tray app (WPF, .NET 8). Two global hotkeys: fix text typed in the wrong keyboard layout (EN/HE/RU), and clean bidirectional text. Offline, no admin rights, no NuGet dependencies in the app.

## Layout
- `src/LayoutFix.Core` (net8.0, tested): `Layouts/` (47-key tables in US key order, converter, source detection), `Text/` (LanguageScorer, LayoutFixer, FixCycle, BidiCleaner), `Models/` (AppSettings, HotkeyPreset), `Services/` (SettingsService JSON in %APPDATA%\LayoutFix).
- `src/LayoutFix.App` (net8.0-windows): `App.xaml.cs` composition root; `Services/` HotkeyService (RegisterHotKey on HWND_MESSAGE window), TextActionService (Ctrl+C → transform → Ctrl+V, clipboard snapshot/restore), KeyboardInput (SendInput, layout switch via WM_INPUTLANGCHANGEREQUEST), TrayIconService, StartupService; `Native/Win32.cs`.
- `tests/LayoutFix.Core.Tests` xUnit.

## Invariants
1. Conversion is purely by physical key position: find the key and Shift state in the source layout, emit the same key in the target. Unknown characters pass through unchanged.
2. Hebrew Shift = US Shift (Latin capitals and symbols), so those characters map to themselves. Brackets are kept as on the US layout.
3. Scoring is offline and deterministic: letter log-odds, common bigrams, script rules, common words (Hebrew single-letter prefixes are stripped). Keep it explainable. Add vocabulary rather than opaque weights.
4. Repeated hotkey on the produced text within 20 s cycles best → next → original (FixCycle).
5. Wait for the modifier keys to be released before sending Ctrl+C. Detect a successful copy via GetClipboardSequenceNumber, never by comparing text.
6. Software rendering by default (some Intel Iris Xe drivers draw WPF windows black). `--hardware-rendering` opts out.
7. Tray app: the UI thread must never block for long. Use awaits with short delays, never Thread.Sleep beyond clipboard retries.

## Commands
`dotnet test LayoutFix.sln -c Release`, `.\build.ps1 [-SkipTests] [-SkipInstaller]`, or `build-and-run.cmd`.
