# LayoutFix

A small Windows 10/11 tray app for people who type in **English, Hebrew and Russian**.

- **Fix keyboard layout.** You typed a sentence with the wrong layout active: `ghbdtn` instead of `привет`, `akuo` instead of `שלום`, `руддщ` instead of `hello`. Select it (or just place the cursor after the word), press **Ctrl+Shift+F12**, and it is replaced with what you meant. LayoutFix detects which layout you meant. If the guess is wrong, press the shortcut again to get the next option, and a third time to get the original back. It can also switch the active keyboard layout for you.
- **Clean RTL/LTR text.** Select mixed Hebrew/English text and press **Ctrl+Shift+F11**. This removes invisible direction marks (LRM, RLM, embeddings, isolates), zero-width spaces and BOMs, repairs brackets that arrive mirrored (`)50%(` → `(50%)`), and tidies non-breaking and duplicate spaces. It helps before pasting into Ads Manager, Google Ads or CRM forms.

It works offline: no internet, no account, no data leaves your PC. No administrator rights are needed.

## Install

| Option | How |
| --- | --- |
| Installer | `LayoutFix-1.0.0-win-x64-setup.exe`. Per-user install, no admin prompt. Built when Inno Setup 6 is installed. |
| Portable | Unzip `LayoutFix-1.0.0-win-x64-portable.zip` and run `LayoutFix.exe`. |

You don't need to install .NET. The exe is not code-signed, so SmartScreen may ask you to confirm: **More info → Run anyway**.

## Use

LayoutFix lives in the system tray (the blue **A א** key icon). Left-click it, or launch it a second time, to open Settings.

| Action | Default shortcut |
| --- | --- |
| Fix layout of the selection, or of the word before the cursor | Ctrl+Shift+F12 |
| Clean RTL/LTR in the selection | Ctrl+Shift+F11 |

Shortcuts can be changed in Settings: Ctrl+Shift+F9–F12, Pause, Shift+Pause, Ctrl+Pause. On laptops where F-keys control brightness and volume, you may need to add **Fn**, or switch the F-key mode in your BIOS or keyboard settings.

The tray menu also has **Fix layout of clipboard text** and **Clean clipboard text**. These work on what you copied, without touching any app, which is handy where the shortcuts can't reach.

On Windows 11 the tray icon is kept next to the clock rather than under the ^ arrow. You can turn this off in Settings ("Always show the tray icon next to the clock").

The Settings window has a **Try it** box: type or paste anything and see what each action would do.

### How it works and its limits

- The selection is read with a simulated **Ctrl+C** and the result is pasted with **Ctrl+V**. Your previous clipboard content is restored afterwards (this can be turned off). Apps that don't use standard Ctrl+C/Ctrl+V won't work.
- Windows blocks these simulated keys for apps running **as administrator** unless LayoutFix is elevated too. You'll see a "Nothing selected" warning.
- In some editors (VS Code, for example), Ctrl+C with nothing selected copies the whole line. In those apps, select the text first.
- Detection uses letter statistics, common two-letter sequences, Hebrew final-letter rules and a list of common words, including marketing vocabulary. Phrases are almost always right. Very short words (2–4 letters) can be ambiguous between Hebrew and Russian: press the shortcut again to get the other one.
- Mirrored brackets are fixed only when the result is unambiguous. Digit sequences that arrive reversed cannot be detected reliably, so they are not touched.

Settings live in `%APPDATA%\LayoutFix\settings.json`, errors in `%APPDATA%\LayoutFix\error.log`.

## Build from source

Requirements: Windows 10/11 x64 and the [.NET 8 SDK](https://dotnet.microsoft.com/download) or newer. [Inno Setup 6](https://jrsoftware.org/isinfo.php) is optional, for the installer.

```powershell
.\build.ps1                 # restore, build, test, publish exe, portable zip, installer
.\build.ps1 -SkipInstaller
```

Or double-click `build-and-run.cmd`. It closes a running LayoutFix, builds, logs to `build.log` and starts the new build.

Output: `artifacts\publish\win-x64\LayoutFix.exe` (self-contained single file), `artifacts\portable\…zip`, `artifacts\installer\…setup.exe`.

## Project layout

```
src/LayoutFix.Core/       net8.0, platform-neutral: layout tables, detection, bidi cleaner, settings (unit-tested)
src/LayoutFix.App/        WPF tray app: hotkeys, clipboard/keyboard simulation, settings window
tests/LayoutFix.Core.Tests/  xUnit
installer/LayoutFix.iss   Inno Setup script
```
