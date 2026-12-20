# TurboKey — developer guide

How TurboKey works inside, for anyone changing or reviewing the code. User documentation is in the [README](../README.md) and the in-app Help page.

## Stack

- C# / WPF on .NET 8 (`net8.0-windows`), with Windows Forms used only for the tray icon.
- One NuGet dependency: `Nefarius.ViGEm.Client` (virtual Xbox 360 pad via the ViGEmBus driver).
- Everything else is Win32 P/Invoke (`Native.cs`): low-level hooks, `SendInput`, XInput, WinMM joystick, SetupAPI/HID, DWM.

## Project layout

| File | Responsibility |
|---|---|
| `App.xaml(.cs)` | Startup, single instance, tray icon, elevated-helper mode, restart as admin, clean-up on exit (HidHide). All shared styles live in `App.xaml`. |
| `MainWindow.xaml(.cs)` | Main window: profiles, turbo-key cards, Settings and Help pages, input capture, right-click menus, help rendering. |
| `AppPickerWindow.xaml(.cs)` | "Add application / game" dialog (running windows + browse for .exe). |
| `MainViewModel.cs` | UI state, change tracking → engine snapshots and auto-save, status bar, context-sensitive tooltips for window-level controls. |
| `Models.cs` | `InputRef`, `TurboBinding`, `AppProfile`, `AppSettings`, input display names. Per-card tooltips are computed here. |
| `TurboEngine.cs` | The engine: hooks, scope (foreground app → active profile), controller polling, pulse generation, output. |
| `VirtualPad.cs` | Thin wrapper over the ViGEm client. |
| `HidHide.cs` | Turns HidHide cloaking on/off through `HidHideCLI.exe`. |
| `UninstallWindow.xaml(.cs)` | The uninstaller: start-up entries, HidHide, optional driver removal, settings and exe. |
| `Drivers.cs` | Detects the optional drivers and installs them through winget after the user confirms. |
| `Autostart.cs` | Start with Windows via the HKCU Run key (+ Task Manager "disabled" detection). |
| `AdminAutostart.cs` | Start elevated via a Task Scheduler task (created by an elevated copy of TurboKey). |
| `HelpContent.cs` | All in-app help topics (light markup). Keep in sync with the README. |
| `Support.cs` | Settings load/save, theme palettes, icons, value converters. |
| `Native.cs` | P/Invoke declarations and small helpers. |

## Threads

| Thread | Does |
|---|---|
| UI | WPF. Never touched by the hooks, so a busy UI can't stall input. |
| Hook thread (`Highest` priority) | Owns `WH_KEYBOARD_LL` / `WH_MOUSE_LL` and a bare `GetMessage` loop. Decides in microseconds whether to swallow an event. |
| Engine thread (`AboveNormal`) | 1 ms loop (`timeBeginPeriod(1)`): foreground check every 100 ms, controller poll every 2 ms, pulse generation every tick, virtual pad updates, status publication. |

Shared state is kept lock-free: the UI hands the engine an immutable `ProfileSnapshot[]`; the engine publishes the in-scope runtimes as an array (`_active`) that the hook thread reads; per-binding flags (`Held`, `Toggled`, …) are `volatile`. The `_runtimes` dictionary is touched only by the engine thread.

## Input path

1. **Hook** (`HandleInput`): events carrying TurboKey's own `dwExtraInfo` signature (`0x54524B59`) are ignored, so injected presses never loop. Capture mode and the master hotkey are handled first. Otherwise, if an in-scope binding uses this input, its `Held`/`Toggled` state is updated and the event is swallowed.
2. **Controllers** (engine thread): XInput slots 0–3 (empty slots re-probed every second) and WinMM joysticks 0–15 (re-probed every 3 s). WinMM devices that are also XInput (Microsoft VIDs, or any HID interface whose path contains `&IG_`, matched by `HidD_GetAttributes` VID/PID) are skipped so a pad is never read twice. Triggers become digital past 40/255.
3. **Scope**: the foreground window's process name is matched (case-insensitive, without `.exe`) against enabled app profiles; else Global if enabled. Nothing is in scope while TurboKey itself is focused.

## Pulse generation

For each binding: `active = engineOn && inScope && enabled && (Hold ? Held : Toggled)`. When it becomes active, its phase starts at `now`, so the first press is immediate. With `period = 1 / rate`, the output is down while `(now − phaseStart) mod period < period × duty`. Transitions are emitted with `SendInput`:

- Keys: scan code from `MapVirtualKey(vk, MAPVK_VK_TO_VSC_EX)` with `KEYEVENTF_SCANCODE` (+ `EXTENDEDKEY` for E0/E1 prefixes); Pause falls back to the VK.
- Mouse: button down/up flags (X buttons via `mouseData`).
- Xbox outputs are not sent directly; they set bits in the virtual-pad mask.

Leaving scope, disabling, deleting or changing the output of a binding always releases whatever it was holding.

## Virtual pad

When enabled, the engine creates a ViGEm Xbox 360 target, waits until Windows assigns its user index (so it is never mirrored into itself), then each tick copies the first real XInput pad's report, overrides the turbo-controlled buttons/triggers, and submits only when the report changed. If ViGEmBus is missing it retries every 5 s.

## HidHide integration

`HidHide.SetCloak(on)` runs `HidHideCLI.exe --app-reg "<TurboKey path>" --cloak-on` or `--cloak-off` (no elevation needed). Hiding is wanted only when *TurboKey is running* ∧ *virtual pad on* ∧ *setting on*. It is switched off on normal exit, `ProcessExit`, unhandled exceptions and `SessionEnding`. A forced kill can't be handled; the docs give the manual command.

## Optional drivers

`Drivers.cs` lists ViGEmBus, HidHide and DsHidMini as `DriverItem`s, shown in Settings → Optional drivers.

- **Detection:** ViGEmBus = `HKLM\SYSTEM\CurrentControlSet\Services\ViGEmBus` exists; HidHide = `HidHideCLI.exe` exists; DsHidMini = `%SystemRoot%\System32\drivers\UMDF\dshidmini.dll` exists. Re-checked whenever Settings opens.
- **Install:** only after a Yes/No confirmation that names the package, publisher and license. Runs `winget install --id <id> --exact --source winget --silent --accept-package-agreements --accept-source-agreements --disable-interactivity` hidden, with a 15-minute limit; winget raises its own UAC prompt for the installer. Success is judged by re-detecting, not by the exit code alone; `0x8A15002B` means winget thinks it is already installed.
- If `winget` can't be started, the user is pointed to the project page instead.
- TurboKey itself still opens no network connections; winget does the download.
- Every successful Install adds the winget id to `AppSettings.InstalledDrivers`. Only those (and only if still detected) are offered by the uninstaller.

## Uninstall

`UninstallWindow` (Settings → Uninstall…): removes the Run value, the admin task (elevated helper, so a UAC prompt), turns HidHide cloaking off and runs `HidHideCLI --app-unreg "<exe>"`, runs `winget uninstall --id <id> --exact --source winget --silent` for each ticked driver, deletes `%APPDATA%\TurboKey` (after setting `SettingsStore.Frozen` so exit doesn't recreate it), and starts a hidden PowerShell that waits for TurboKey's PID to exit and deletes the exe.
## Start with Windows

- Normal: `HKCU\…\Run\TurboKey = "<exe>" --autostart`. `StartupApproved\Run` (Task Manager) is honoured. `--autostart` starts in the tray and quietly exits if another instance runs.
- Admin: task `TurboKey (admin autostart)` (logon trigger for the current user, `HighestAvailable`, no time limit, ignore new instances). A non-elevated TurboKey launches itself with `runas` and `--set-admin-autostart on|off "<DOMAIN\user>"`; that helper instance does the `schtasks /Create /XML` or `/Delete` and exits with 0/1 before any UI or single-instance check. Enabling the task removes the Run entry.

## Settings

`%APPDATA%\TurboKey\settings.json`, System.Text.Json with string enums, written atomically (temp file + move) 400 ms after the last change. The Global profile is always present and first. Autostart state is read from Windows itself, not from the file.

## Tooltips & help

- Card tooltips (`TurboBinding.SourceTip`, `OutputTip`, `RateTip`, …) and the profile tooltip are computed properties; `Observable.OnChanged` re-raises them whenever a property they depend on changes.
- Window-level tooltips (`EngineTip`, `VpadTip`, `HideTip`, status bar, autostart) live in `MainViewModel` and are refreshed with the status poll.
- Only real setting changes (source, output, mode, rate, duty, enabled) trigger an engine snapshot and a save; tooltip notifications don't.
- Help topics are plain strings in `HelpContent.cs` rendered by `MainWindow.RenderHelp` (`##` heading, `-` bullet, `1.` step, `$` copyable command, `!` tip, `**bold**`, `` `code` ``).

## Building

```powershell
dotnet build -c Release
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist
```

## Manual test checklist

- Key turbo in Notepad (app profile), Hold and Toggle; key released on alt-tab and on master off.
- Mouse 4 → key; Left Click via right-click menu; left click cancels listening.
- Pad button → key; with ViGEmBus: pad → virtual pad (Same); status shows "Connected (player N)".
- HidHide cloak on at start (virtual pad on), off on close, tray Exit and sign-out.
- Start with Windows normal and as administrator (UAC once, task present, Run entry removed); decline UAC → unchanged.
- Dark / light / system themes; Help search; F1; tooltips change with state.
