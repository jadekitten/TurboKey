<p>
  <a href="https://able-ware.com"><picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/brand/able-ware-logo-dark.svg">
    <img src="docs/brand/able-ware-logo.svg" alt="Able-Ware" height="56">
  </picture></a>
</p>

# TurboKey

[![License: GPL v3](https://img.shields.io/badge/license-GPL--3.0-7C5CFF.svg)](LICENSE) [![Latest release](https://img.shields.io/github/v/release/jadekitten/TurboKey?color=7C5CFF)](https://github.com/jadekitten/TurboKey/releases/latest) [![Support on Ko-fi](https://img.shields.io/badge/Ko--fi-support-FF5E5B?logo=ko-fi&logoColor=white)](https://ko-fi.com/saradrew847)

**System-wide autofire / turbo for any key, mouse button or controller button — on Windows.**

**By Sara Drew ([jadekitten](https://github.com/jadekitten)).** Questions and help: [support@able-ware.com](mailto:support@able-ware.com).

Hold a key (or tap it once) and TurboKey presses it for you many times a second. It works in fullscreen and windowed games and apps, can be limited to the games you choose, supports Xbox, PlayStation and DirectInput controllers, lets any number of turbo keys fire at once, and comes in dark and light themes.

![TurboKey main window](docs/images/main-dark.png)

---

## Contents

- [Features](#features)
- [Requirements](#requirements)
- [Install & run](#install--run)
- [Quick start](#quick-start)
- [Turbo keys](#turbo-keys)
- [Hold vs Toggle](#hold-vs-toggle)
- [Speed & press length](#speed--press-length)
- [Mouse buttons](#mouse-buttons)
- [Profiles & per-game turbo](#profiles--per-game-turbo)
- [Controllers](#controllers)
- [Virtual Xbox controller (pad-to-pad turbo)](#virtual-xbox-controller-pad-to-pad-turbo)
- [Hiding the real controller (HidHide)](#hiding-the-real-controller-hidhide)
- [Master switch, hotkey & tray](#master-switch-hotkey--tray)
- [Fullscreen games & compatibility](#fullscreen-games--compatibility)
- [Administrator mode](#administrator-mode)
- [Start with Windows](#start-with-windows)
- [Appearance](#appearance)
- [Tooltips & built-in help](#tooltips--built-in-help)
- [Settings file, backup & privacy](#settings-file-backup--privacy)
- [Troubleshooting](#troubleshooting)
- [Uninstalling](#uninstalling)
- [Building from source](#building-from-source)
- [Fair use](#fair-use)
- [Support TurboKey](#support-turbokey)
- [Contributing](#contributing)
- [License](#license)

---

## Features

| | |
|---|---|
| **Any input** | Every keyboard key, all five mouse buttons, all Xbox-pad buttons and triggers, and up to 32 DirectInput buttons. |
| **Hold or Toggle** | Autofire while held, or tap once to start and again to stop. |
| **Many at once** | Unlimited turbo keys, each with its own speed and press length, all able to fire together. |
| **Remap while firing** | Fire the input itself, or something else — e.g. hold Mouse 4 to rapid-fire Z, or hold ✕ to rapid-fire Space. |
| **System-wide or per game** | A Global profile for every app, plus profiles that only work while a chosen game is focused. |
| **Fullscreen-proof** | Sends hardware scan codes, so exclusive-fullscreen DirectInput / raw-input games receive it. |
| **Controllers** | XInput (Xbox) and DirectInput pads; PlayStation pads via DsHidMini / DS4Windows; optional virtual Xbox pad for true pad-to-pad turbo. |
| **Master switch** | One hotkey (Pause by default) turns everything on/off, even inside fullscreen games. |
| **Tray app** | Runs quietly in the system tray; optional start with Windows, normally or as administrator. |
| **Dark & light** | Dark, light, or follow Windows. |
| **Built-in help** | A searchable Help page (F1) and context-sensitive tooltips on every control. |
| **Private** | No network connections of its own, no telemetry, nothing typed is ever stored. |
| **Free software** | GPL-3.0-or-later — free to use, study, share and modify. |

## Requirements

- Windows 10 or 11, 64-bit.
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) (x64).
- Optional, for controller-to-controller turbo: [ViGEmBus](https://github.com/nefarius/ViGEmBus/releases) and [HidHide](https://github.com/nefarius/HidHide/releases) (both free, by Nefarius).

## Install & run

TurboKey is a single program file — there is no installer.

1. Build it (see [Building from source](#building-from-source)) or take `TurboKey.exe` from a release.
2. Put `TurboKey.exe` anywhere you like and run it.
3. It appears as a lightning bolt in the system tray. Closing the window keeps it running there; right-click the tray icon → **Exit** to quit.

Only one copy runs at a time. The optional controller drivers can be installed from inside TurboKey (**Settings → Optional drivers → Install**), or yourself with winget:

```powershell
winget install --id ViGEm.ViGEmBus --exact
winget install --id Nefarius.HidHide --exact
winget install --id Nefarius.DsHidMini --exact
```

## Quick start

1. Select a profile on the left. **Global** works in every app.
2. Click **Add turbo key**. The key cap starts **LISTENING**.
3. Press the key, mouse button or controller button to autofire (Esc cancels).
4. Choose **Hold** or **Toggle** and set the **Speed**.
5. Switch to your game. The card's green dot lights up while it fires.

> Nothing fires while TurboKey's own window is focused, so you can set things up safely. The status bar says "paused while you edit".

**The main screen**

- **Title bar** — the **TURBO ON / OFF** pill (master switch, shows its hotkey), dark/light switch, Help, Settings.
- **Left** — profiles: Global plus one per game or app, each with a turbo-key count.
- **Middle** — the turbo keys of the selected profile.
- **Status bar** — focused app → active profile, number of armed turbo keys, detected controllers, administrator status. Hover any part for details.

## Turbo keys

Each card is one turbo key.

![Turbo key cards](docs/images/main-light.png)

| Control | What it does |
|---|---|
| **Input key cap** (left) | What you press. Click it, then press any key, mouse button or controller button. The small label shows the kind: KEYBOARD, MOUSE, GAMEPAD, DIRECTINPUT. |
| **Output key cap** (right) | What gets fired. **Same** repeats the input itself. Click and press something else to fire a different input. The small **×** returns it to Same. |
| **Right-click a key cap** | Menu of inputs that are awkward to press while listening: Left / Right / Middle Click, Mouse 4/5, the main pad buttons. The input menu has **Clear**, the output menu **Same as input**. |
| **Speed** | Presses per second, 1–30. |
| **Press** | How long each press is held, 10–90 % of each cycle. |
| **Hold / Toggle** | See below. |
| **Switch** | Turns this turbo key on/off without deleting it (off cards are dimmed). |
| **Bin** | Deletes the turbo key. |
| **Green dot / border** | This key is firing right now. |
| **Orange note** | A hint when something needs attention, e.g. an output that needs the virtual controller. |

**What happens to the original press**

- **Keyboard and mouse inputs** are captured: while the profile is active, the game receives only TurboKey's rapid presses, not your held key. Elsewhere the key behaves normally.
- **Controller inputs** can't be blocked by Windows, so the game also sees the real button — unless you use the virtual controller with HidHide.
- Several cards may share the same input; all of them fire.

## Hold vs Toggle

- **Hold** — autofire runs while you hold the input and stops when you let go.
- **Toggle** — tap once to start, tap again to stop. The tap itself isn't passed to the game.
  - A toggled key keeps its state while you switch apps, but only fires while its profile is active.
  - Turning the master switch off stops and resets every toggled key.

## Speed & press length

Most games read input once per frame: at 60 FPS a game can notice at most about **30 separate presses per second**, and many accept a new press only every few frames.

- **10–15/s** works almost everywhere; **20–30/s** for fast, high-frame-rate games.
- If a game ignores presses, **lower Speed** or **raise Press** (60–70 %) so each press lasts a frame or two.
- If a game thinks you're holding the key, **lower Press** so there is a clear release between presses.

TurboKey times presses on its own high-priority 1 ms thread, independent of the window, so timing is steady even when minimized.

## Mouse buttons

Left, right, middle, Mouse 4 and Mouse 5 can be inputs or outputs. The wheel and movement are never touched.

- To bind **Left Click**, right-click the key cap and choose it. While listening, a left click **cancels** — otherwise clicking away would bind Left Click by accident.
- A Left Click turbo key in **Global** turns every held click into rapid clicks everywhere — put it in a game profile instead.

## Profiles & per-game turbo

TurboKey checks the focused window ten times a second and arms the matching profile's turbo keys — in fullscreen, borderless or windowed mode.

- **Global** — used in every app that has no profile of its own. Switch it off to use turbo only in the apps you add.
- **App / game profiles** — **Add application / game**, then pick a running window (searchable) or **Browse for .exe**. Their turbo keys fire only while that program is focused.
- **Rename** — click the big profile title.
- **Include global keys** — also fire Global's turbo keys while this app is focused.
- **Profile on** — a switched-off app profile is ignored, so Global applies to that app instead.
- **Bin** — removes the profile (asks first if it has turbo keys).

Profiles match by **program file name** (e.g. `game.exe`), not window title or folder. Launchers often start a separate program: if a profile doesn't kick in, focus the game and read the program name in the status bar.

## Controllers

The status bar shows what TurboKey detected, e.g. "1 XInput · 0 DirectInput".

- **XInput (Xbox-style)** — Xbox 360/One/Series pads and anything emulating one. All 16 inputs, including triggers (pressed past ~15 %) and stick clicks. Buttons show both names: **A / ✕**, **B / ○**, **X / □**, **Y / △**, **LB / L1**, **RB / R1**, **LT / L2**, **RT / R2**, **Back / Select**, **LS / L3**, **RS / R3**.
- **DirectInput** — older/generic gamepads, arcade sticks, wheels; up to 32 buttons ("Button 1", "Button 2"…).
- **DualShock 3 (PS3)** — install [DsHidMini](https://github.com/nefarius/DsHidMini) and use its XInput mode.
- **DualShock 4 / DualSense** — DS4Windows or Steam Input can present them as XInput pads.
- Pads that appear through both systems (Xbox pads, DsHidMini) are detected and counted **once**.

### Optional drivers

**Settings → Optional drivers** lists ViGEmBus, HidHide and DsHidMini with their status. For a missing one, click **Install**: TurboKey shows the package, publisher and license and asks you to confirm; it then runs Windows Package Manager (`winget install --id <package> --exact`), which downloads the official installer. Approve the Windows administrator prompt, and restart if asked. If winget isn't available, TurboKey points you to the download page instead. Remove drivers from Windows **Settings → Apps**.

**Two ways to use a controller**

1. **Controller button → key or mouse** — no extra drivers. Set the card's output to a key, e.g. hold ✕ to rapid-fire Space. The game still gets the normal button too.
2. **Controller button → controller button** — true pad turbo; needs the virtual controller below.

DirectInput buttons can't be re-sent as themselves; give them a key, mouse or Xbox-button output.

## Virtual Xbox controller (pad-to-pad turbo)

TurboKey can create a **virtual Xbox 360 controller** and mirror your real pad into it — sticks, triggers and every button — with turbo applied to the buttons you choose.

1. Install **ViGEmBus**.
2. Turn on **Settings → Virtual Xbox controller**. The status changes to "Connected (player N)".
3. Add a turbo key, press a pad button and leave the output on **Same** (or set any input's output to an Xbox button).
4. Hide the real pad from games with HidHide (next section).

- Turbo outputs can be any Xbox button or trigger; triggers pulse between fully released and fully pressed.
- The first connected real XInput pad is mirrored; the virtual pad is never mirrored into itself.
- Without ViGEmBus the status reads "Unavailable — ViGEmBus driver not installed"; TurboKey retries every few seconds.

## Hiding the real controller (HidHide)

With the virtual controller on, games see two pads — the real one (no turbo) and the virtual one — and many only listen to the first. HidHide hides the real pad from games while TurboKey can still read it.

**One-time setup**

1. Install HidHide and restart Windows.
2. Open **HidHide Configuration Client**.
3. **Applications** tab — add `TurboKey.exe` (TurboKey also re-adds itself on every start, wherever it is).
4. **Devices** tab — tick your controller and **Enable device hiding**.

**Automatic hiding** — **Settings → Hide the real controller while TurboKey is open** (on by default):

- Hiding turns **on** when TurboKey opens — only while the virtual controller is also on, so games are never left without a controller.
- Hiding turns **off** when TurboKey closes, crashes, or Windows signs out / shuts down, and when you turn the virtual controller off.

If TurboKey is force-killed (e.g. End task) the clean-up can't run. Open and close TurboKey once, or:

```powershell
& "C:\Program Files\Nefarius Software Solutions\HidHide\x64\HidHideCLI.exe" --cloak-off
```

Plugging the pad into another USB port or changing DsHidMini's mode can give it a new device ID — tick it again in HidHide's Devices tab.

## Master switch, hotkey & tray

- The **TURBO ON / OFF** pill turns every turbo key on/off. Off releases anything held and resets toggled keys.
- The **master hotkey** (default **Pause/Break**) does the same from anywhere, including fullscreen games, and isn't passed to the game. Change it in **Settings → Master on / off hotkey** (click and press a key or mouse button; right-click to clear).
- The tray icon is violet when turbo is on and grey when off; a short notice appears when you toggle turbo in the background.
- Left-click the tray icon to open TurboKey; right-click for **Open**, **Turbo enabled**, **Exit**.
- **Settings → Behaviour** — keep running in the tray when the window is closed (default on), start minimized.

## Fullscreen games & compatibility

TurboKey watches input with low-level system-wide hooks on a dedicated thread and sends presses with `SendInput` as **hardware scan codes**, exactly like a real keyboard, so DirectInput and raw-input games — including exclusive fullscreen — receive them.

When a game ignores turbo:

- **The game runs as administrator** — Windows blocks normal apps from sending it input. See [Administrator mode](#administrator-mode).
- **Anti-cheat** — some games block or flag simulated input. TurboKey doesn't try to bypass this.
- **Controller-only games** — use the virtual controller.
- **Too fast** — lower Speed or raise Press.

## Administrator mode

Windows keeps normal programs from controlling programs that run as administrator. If a game or its launcher runs elevated, TurboKey must too.

- The status bar and Settings show **Administrator** or **Standard user**.
- **Settings → Restart as administrator** relaunches TurboKey elevated.
- To always start elevated, use **Start with Windows → as administrator**.

## Start with Windows

**Settings → Behaviour → Start TurboKey when Windows starts.** At sign-in TurboKey opens quietly in the tray.

**Normal** — adds a `TurboKey` value to `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` (no admin needed). It shows in Task Manager's Startup tab; if you disable it there, TurboKey's switch shows it as off, and turning it on again re-enables it. If the exe is moved, the entry is updated next time you run it.

**…as administrator** — Windows never elevates Run-key programs, so TurboKey creates a **Task Scheduler** task named **`TurboKey (admin autostart)`** with *Run with highest privileges* and a sign-in trigger. It starts TurboKey elevated at every sign-in with **no UAC prompt**.

- Creating or removing the task asks for administrator permission **once**; if you decline, nothing changes.
- The task replaces the Run entry, so TurboKey never starts twice.
- If you move the exe, switch the option off and on again.
- Inspect it in **Task Scheduler → Task Scheduler Library**.

## Appearance

**Settings → Appearance** — Dark, Light or System (follows Windows and switches live). The sun/moon button in the title bar flips dark/light instantly.

## Tooltips & built-in help

- **Help page** — the **?** button in the title bar or **F1**. Searchable topics covering everything in this README, with copyable commands.
- **Context-sensitive tooltips** — hover over any control. Tooltips describe the current state, not just the control: a key cap says whether it's listening, what it fires and how its mode works; Speed shows the interval in milliseconds and advice for the current value; the virtual-controller and hiding switches say whether they're connected, waiting or unavailable; status-bar items explain why a profile is (or isn't) active.

## Settings file, backup & privacy

Settings are saved automatically, a moment after each change, to:

```
%APPDATA%\TurboKey\settings.json
```

- Click the path at the bottom of Settings to open the folder.
- **Back up / move** — copy `settings.json` (exit TurboKey before replacing it).
- **Reset** — exit TurboKey and delete `settings.json`. A broken file is ignored and TurboKey starts fresh.

**Privacy** — TurboKey makes no network connections of its own and collects nothing. The optional driver **Install** buttons, used only after you confirm, run Windows Package Manager (winget), which downloads the driver from its publisher. It only reads input to do its job and never records or stores what you type.

## Troubleshooting

| Problem | Fix |
|---|---|
| Turbo does nothing | Check the pill says **TURBO ON**. Focus the game and read the status bar: is the right profile active with keys armed? Is the card switched on with an input set? Does the game run as administrator? Anti-cheat may block simulated input. |
| Presses are missed / game thinks the key is held | Lower **Speed**, or adjust **Press**. |
| A key seems stuck | Press the master hotkey (or click the pill) — turning turbo off releases everything. |
| Typing goes strange | A letter key in **Global** turbos everywhere. Move it to a game profile, or turn Global off. |
| Can't bind Left Click | Right-click the key cap → **Left Click**. |
| Controller not detected | Check the status-bar count. PlayStation and some generic pads need a driver (DsHidMini, DS4Windows). Reconnect; new pads are noticed within seconds. |
| Virtual controller "Unavailable" | Install ViGEmBus (restart if asked). TurboKey retries automatically. |
| Pad turbo doesn't reach the game | The game reads your real pad. Hide it with HidHide and keep **Hide the real controller** on. |
| Controller vanished from games | TurboKey was force-closed while hiding was on. Open/close TurboKey, or run the `--cloak-off` command above. |
| Didn't start with Windows | Check Task Manager's **Startup** tab; if the exe moved, switch the option off and on. |
| "TurboKey is already running" | It's in the tray (the ^ by the clock). Right-click the lightning bolt → Exit. |

**Still stuck?** Email [support@able-ware.com](mailto:support@able-ware.com) (say which game, which keys or buttons, and what you expected) or [open an issue](https://github.com/jadekitten/TurboKey/issues). In the app: **Help → Troubleshooting → Email support**.

## Uninstalling

Open **Settings → Uninstall TurboKey → Uninstall…**. Nothing is removed until you confirm:

- **Always removed:** the Start-with-Windows entry and administrator start-up task, HidHide hiding (turned off) and TurboKey's entry in HidHide's allowed apps.
- **On by default:** delete your settings (`%APPDATA%\TurboKey`) and delete `TurboKey.exe` once TurboKey closes.
- **Drivers TurboKey installed:** any driver installed with TurboKey's own **Install** button is offered for removal, unticked by default since other apps may use it. Ticked drivers are removed with `winget uninstall`; Windows asks for permission. Drivers you installed yourself are never offered.

To remove TurboKey by hand instead:

1. In Settings, turn off **Start TurboKey when Windows starts** (also removes the administrator task).
2. Tray icon → **Exit** (also turns HidHide hiding off).
3. Delete `TurboKey.exe` and `%APPDATA%\TurboKey`.
4. Optionally uninstall ViGEmBus and HidHide from Windows Settings → Apps.

If TurboKey is already gone, remove anything left behind with:

```powershell
reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v TurboKey /f
schtasks /Delete /TN "TurboKey (admin autostart)" /F
& "C:\Program Files\Nefarius Software Solutions\HidHide\x64\HidHideCLI.exe" --cloak-off
```

## Building from source

Requires the .NET 8 SDK (or newer) on Windows.

```powershell
git clone https://github.com/jadekitten/TurboKey.git
cd TurboKey
dotnet build -c Release
# single-file exe in .\dist
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist
```

Add `--self-contained true` to produce an exe that doesn't need the .NET runtime installed (much larger). See [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md) for how TurboKey works inside.

## Fair use

Autofire can break the rules of online and competitive games. Check a game's rules before using TurboKey with it. You use TurboKey at your own risk.

## Support TurboKey

TurboKey is free and always will be. If it's useful to you and you'd like to say thanks, you can [buy Sara a coffee on Ko-fi](https://ko-fi.com/saradrew847) ☕ — completely optional. It's also in the app: **Settings → Support on Ko-fi** or **Help → About & license**.

## Contributing

TurboKey is open source and contributions are welcome — bug reports, ideas, documentation fixes and pull requests. See [CONTRIBUTING.md](CONTRIBUTING.md).

## License

TurboKey is free and open-source software under the [GNU General Public License v3.0 or later](LICENSE) (GPL-3.0-or-later).

- You may use, study, share and modify TurboKey.
- If you distribute TurboKey or a modified version, you must do so under the same license and make the complete source code available — derived versions stay open source too.
- TurboKey comes with **no warranty**.

```
TurboKey - system-wide autofire for keys, mouse buttons and controllers.
Copyright (C) 2026 Sara Drew (jadekitten)

This program is free software: you can redistribute it and/or modify it under the terms of the
GNU General Public License as published by the Free Software Foundation, either version 3 of the
License, or (at your option) any later version.

This program is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without
even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU
General Public License for more details.
```

The full license text is in [LICENSE](LICENSE) and inside the app (Help → About & license).

Third-party components:

- [Nefarius.ViGEm.Client](https://github.com/ViGEm/ViGEm.NET) (MIT, compatible with the GPL) is bundled for the virtual controller.
- [ViGEmBus](https://github.com/nefarius/ViGEmBus), [HidHide](https://github.com/nefarius/HidHide) and [DsHidMini](https://github.com/nefarius/DsHidMini) are separate, optional downloads by Nefarius under their own licenses (BSD-3-Clause, MIT, BSD-3-Clause); they are not included. TurboKey's Install buttons fetch them through winget only when you confirm.

## Author

TurboKey is created and maintained by **Sara Drew** ([@jadekitten](https://github.com/jadekitten)).

TurboKey is an **Able-Ware** product — Sara's line of accessible software ([able-ware.com](https://able-ware.com)). Also from Able-Ware: [KeyGrip](https://github.com/jadekitten/keygrip), which turns keyboard keys into an Xbox 360 controller. The Able-Ware logo and brand files are in [docs/brand](docs/brand); the wheelchair figure is the International Symbol of Access, redrawn for this logo.
