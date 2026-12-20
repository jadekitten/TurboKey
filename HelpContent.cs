// TurboKey - system-wide autofire for keys, mouse buttons and controllers.
// Copyright (C) 2026 Sara Drew (jadekitten)
// SPDX-License-Identifier: GPL-3.0-or-later
//
// This program is free software: you can redistribute it and/or modify it under the terms of the
// GNU General Public License as published by the Free Software Foundation, either version 3 of the
// License, or (at your option) any later version.
//
// This program is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without
// even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU
// General Public License (LICENSE file) for more details, or <https://www.gnu.org/licenses/>.

using System.Collections.Generic;

namespace TurboKey
{
    public sealed class HelpTopic
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Glyph { get; set; }
        /// <summary>
        /// Light markup, one block per line: "## " sub-heading, "- " bullet, "1. " numbered step, "$ " copyable command,
        /// "! " tip box, anything else a paragraph. Inline **bold** and `code` are supported.
        /// </summary>
        public string Body { get; set; }

        /// <summary>Also what screen readers announce for the topic list.</summary>
        public override string ToString() => Title;
    }

    /// <summary>All in-app help. Keep in sync with README.md.</summary>
    public static class HelpContent
    {
        public static readonly List<HelpTopic> Topics = new List<HelpTopic>
        {
            new HelpTopic { Id = "start", Title = "Getting started", Glyph = "\uE768", Body = @"
TurboKey makes any key, mouse button or controller button **autofire** (turbo): hold it, or tap it once, and TurboKey presses it for you many times a second. It works system-wide — in fullscreen and windowed games and apps — and can be limited to the games you choose.
## Your first turbo key
1. Pick a profile on the left. **Global** works in every app.
2. Click **Add turbo key**. The new key cap starts **LISTENING**.
3. Press the key, mouse button or controller button you want to autofire. (Esc cancels.)
4. Choose **Hold** (fires while held) or **Toggle** (tap to start, tap to stop), and set the **Speed**.
5. Switch to your game and use it. The green dot on the card lights up while it is firing.
! Nothing fires while the TurboKey window itself is focused, so you can set things up safely. The status bar shows “paused while you edit”.
## The main screen
- **Title bar:** the **TURBO ON / OFF** pill is the master switch (its hotkey is shown inside it), then the dark/light switch, Help, and Settings.
- **Left:** your profiles — Global plus one per game or app.
- **Middle:** the turbo keys of the selected profile.
- **Status bar:** which app is focused → which profile is active, how many turbo keys are armed, detected controllers, and whether TurboKey runs as administrator.
## Requirements
- Windows 10 or 11 (64-bit) with the .NET 8 Desktop Runtime.
- Optional, for controller-to-controller turbo: the ViGEmBus driver, and HidHide to hide the real pad from games.
" },

            new HelpTopic { Id = "cards", Title = "Turbo keys", Glyph = "\uE765", Body = @"
Each card in a profile is one turbo key. You can have as many as you like, and **any number can fire at the same time**, each at its own speed.
## Input → Output
- **Input key cap (left):** what you press. Click it, then press any key, mouse button or controller button. The small label above the name says what kind it is (KEYBOARD, MOUSE, GAMEPAD, DIRECTINPUT).
- **Output key cap (right):** what gets fired. **Same** repeats the input itself. Click it and press something else to fire a different input — for example hold **Mouse 4** to rapid-fire **Z**. The small **×** returns it to Same.
- **Right-click either key cap** for a menu of inputs that are awkward to press while listening: Left, Right and Middle Click, Mouse 4/5 and the main pad buttons. The input menu also has **Clear**; the output menu has **Same as input**.
## Other controls on a card
- **Speed:** presses per second, 1–30.
- **Press:** how long each press is held, as a share of each cycle (10–90%).
- **Hold / Toggle:** see “Hold vs Toggle”.
- **Switch:** turns this one turbo key on or off without deleting it. Off cards are dimmed.
- **Bin:** deletes the turbo key.
- **Green dot / green border:** this key is firing right now.
- **Orange note:** a hint when something needs attention, e.g. an output that needs the virtual controller.
## What happens to the original press
- **Keyboard and mouse inputs** are captured: while the profile is active, the game receives only TurboKey’s rapid presses, not your held key. Outside the profile your key behaves normally.
- **Controller inputs** can’t be blocked by Windows, so the game still sees the real button as well — unless you use the virtual controller with HidHide (see those topics).
- Several cards may use the same input; all of them fire.
" },

            new HelpTopic { Id = "modes", Title = "Hold vs Toggle", Glyph = "\uE8EE", Body = @"
## Hold
Autofire runs **while you hold** the input and stops the moment you let go. Best for shooting, mashing through text, or anything you control moment to moment.
## Toggle
**Tap once** to start autofire, **tap again** to stop. You don’t have to keep holding anything — great for long grinding sessions.
- A toggled key keeps its on/off state while you switch to other apps, but it only fires while its profile is active.
- Turning the master switch **off** stops and resets every toggled key.
- Tapping the input itself only toggles; it is not passed to the game.
" },

            new HelpTopic { Id = "timing", Title = "Speed & press length", Glyph = "\uE916", Body = @"
## Speed (presses per second)
Most games read input once per frame. At 60 FPS a game can notice at most about **30 separate presses per second**, and many games only accept a new press every few frames.
- **10–15/s** works almost everywhere.
- **20–30/s** for fast games running at high frame rates.
- If a game ignores some presses, **lower the speed**.
## Press length
Each cycle is split into “held down” and “released”. At 50% the key is down half the time.
- If presses are missed, **raise Press** (60–70%) so each press lasts at least a frame or two.
- If the game thinks you are holding the key, **lower Press** so there is a clear release between presses.
## Accuracy
TurboKey runs on its own high-priority 1 ms timer, independent of the window, so timing stays steady even when TurboKey is minimized or in the tray.
" },

            new HelpTopic { Id = "mouse", Title = "Mouse buttons", Glyph = "\uE962", Body = @"
Left, right and middle click plus the two side buttons (Mouse 4 and Mouse 5) can all be inputs or outputs.
- To use **Left Click**, right-click the key cap and choose it from the menu. While a key cap is listening, a left click **cancels** — otherwise clicking anywhere to stop listening would bind Left Click by accident.
- Right, middle and side buttons can simply be pressed while listening.
- The mouse wheel and mouse movement are never affected.
! A Left Click turbo key in the Global profile turns every held click into rapid clicks in every app. Put it in a game’s profile instead.
" },

            new HelpTopic { Id = "controllers", Title = "Controllers", Glyph = "\uE7FC", Body = @"
TurboKey reads controllers two ways and shows what it found in the status bar (for example “1 XInput · 0 DirectInput”).
## XInput (Xbox-style) pads
Xbox 360/One/Series pads and anything that pretends to be one. All 16 inputs work, including the triggers (pressed past about 15%) and stick clicks. Buttons show both names, e.g. **A / ✕**, **LB / L1**, **LT / L2**, **Back / Select**, **LS / L3**.
## DirectInput pads
Older or generic gamepads, arcade sticks and wheels — up to 32 buttons, shown as “Button 1”, “Button 2”…
## PlayStation and other pads
- **DualShock 3 (PS3):** install DsHidMini (Settings → Optional drivers → Install) and use its XInput mode. TurboKey then sees it as an XInput pad.
- **DualShock 4 / DualSense:** DS4Windows or Steam Input can present them as XInput pads.
- Pads that appear through both systems (Xbox pads, DsHidMini) are detected and counted **once**.
## Optional drivers
**Settings → Optional drivers** shows whether **ViGEmBus**, **HidHide** and **DsHidMini** are installed, with an **Install** button for each one that is missing.
1. Click **Install**. TurboKey shows the package name, publisher and license, and nothing is downloaded unless you click **Yes**.
2. TurboKey runs **Windows Package Manager (winget)**, which downloads the official installer from the publisher. Approve the Windows administrator prompt.
3. When it finishes, the status updates. Restart Windows if TurboKey says so.
- winget comes with Windows 10/11 (the “App Installer” app). If it is missing, TurboKey shows where to download the driver yourself.
- To remove a driver later, use Windows **Settings → Apps**.
## Two ways to use a controller
- **Controller button → key or mouse:** works with no extra drivers. Set the card’s output to a key, e.g. hold **✕** to rapid-fire **Space**. The game still receives the normal button press too.
- **Controller button → controller button:** true pad turbo, the game sees the button itself pulse. Needs the **Virtual Xbox controller** (next topic).
! DirectInput buttons can’t be re-sent as themselves. Give a DirectInput input an output key, mouse button or Xbox button.
" },

            new HelpTopic { Id = "vpad", Title = "Virtual Xbox controller", Glyph = "\uE7FC", Body = @"
For turbo on the controller itself, TurboKey creates a **virtual Xbox 360 controller** and mirrors your real pad into it — sticks, triggers and every button — with turbo applied to the buttons you chose.
## Setting it up
1. Install the free **ViGEmBus** driver (by Nefarius): **Settings → Optional drivers → Install**, then approve the Windows prompt.
2. Turn on **Settings → Virtual Xbox controller**. The status should change to “Connected (player N)”.
3. Add a turbo key, press a pad button (e.g. ✕) and leave the output on **Same** — or set the output of any input to an Xbox button.
4. Hide your real pad from games with HidHide so they only read the virtual one (see “Hiding the real controller”).
## Good to know
- Turbo outputs to the virtual pad can be any Xbox button or trigger; triggers pulse between fully released and fully pressed.
- The first connected real XInput pad is mirrored. TurboKey never mirrors the virtual pad into itself.
- If ViGEmBus is missing the status says “Unavailable — ViGEmBus driver not installed”; TurboKey retries every few seconds, so it connects as soon as the driver appears.
- Turn the virtual controller off and it disappears from Windows immediately.
" },

            new HelpTopic { Id = "hidhide", Title = "Hiding the real controller", Glyph = "\uE890", Body = @"
With the virtual controller on, games see **two** pads: your real one (with no turbo) and the virtual one. Many games only listen to the first, so the turbo seems to do nothing. **HidHide** (free, by Nefarius) hides the real pad from games while TurboKey can still read it.
## One-time setup
1. Install HidHide (**Settings → Optional drivers → Install**) and restart Windows.
2. Open **HidHide Configuration Client**.
3. **Applications** tab: add **TurboKey.exe**. (TurboKey also re-adds itself every time it starts, from wherever it is.)
4. **Devices** tab: tick your controller and tick **Enable device hiding**.
## Automatic hiding
**Settings → Hide the real controller while TurboKey is open** (on by default):
- Hiding switches **on** when TurboKey opens — but only while the virtual controller is also on, otherwise games would have no controller at all.
- Hiding switches **off** when TurboKey closes, crashes, or Windows signs out or shuts down, and when you turn the virtual controller off. Your pad always works normally without TurboKey.
- The status line under the switch shows the current state.
## If the pad stays hidden
Only a forced kill (e.g. End task in Task Manager) skips the clean-up. Open and close TurboKey once, or run:
$ & ""C:\Program Files\Nefarius Software Solutions\HidHide\x64\HidHideCLI.exe"" --cloak-off
! Plugging the pad into a different USB port, or changing DsHidMini’s mode, can give it a new device ID. Tick it again in HidHide’s Devices tab.
" },

            new HelpTopic { Id = "profiles", Title = "Profiles & per-game turbo", Glyph = "\uE737", Body = @"
Profiles decide **where** turbo keys work. TurboKey checks the focused window ten times a second and arms the matching profile’s keys. It works the same in fullscreen, borderless and windowed mode.
## Global
Used in every app that has **no profile of its own**. Turn the **Profile on** switch off to use turbo only inside the apps you add.
## App / game profiles
1. Click **Add application / game**.
2. Pick a running window (search by name or title), or **Browse for .exe** if the game isn’t running.
3. Add turbo keys to the new profile. They only fire while that program is the focused window.
## Profile options
- **Name:** click the big title to rename an app profile.
- **Include global keys:** also fire the Global profile’s keys while this app is focused.
- **Profile on:** a switched-off app profile is ignored, so Global applies to that app instead.
- **Bin:** removes the profile (you’re asked first if it has turbo keys).
- The number badge in the list is the profile’s turbo key count; dimmed profiles are off.
## How matching works
Profiles match by **program file name** (e.g. `game.exe`), not by window title or folder, so it doesn’t matter where the game is installed. Launchers often start a separate program: if a profile doesn’t kick in, check the status bar while the game is focused — it shows the exact program name to add.
" },

            new HelpTopic { Id = "master", Title = "Master switch & tray", Glyph = "\uE7E8", Body = @"
## Master on/off
- The **TURBO ON / OFF** pill in the title bar turns every turbo key on or off at once. Turning off releases anything held and resets toggled keys.
- The **master hotkey** (Pause/Break by default) does the same from anywhere — including inside fullscreen games. The hotkey itself is not passed to the game.
- Change it in **Settings → Master on / off hotkey**: click the key cap and press a key or mouse button. Right-click the key cap to clear it.
## System tray
- TurboKey lives in the tray as a lightning bolt: violet when turbo is on, grey when off. A short notice appears when you toggle turbo while TurboKey is in the background.
- **Left-click** the tray icon to open TurboKey; **right-click** for Open, Turbo enabled, and **Exit**.
- Closing the window keeps TurboKey running in the tray (change it in **Settings → Behaviour**). Use **Exit** to quit completely.
- Only one copy of TurboKey runs at a time; starting it again tells you to look in the tray.
" },

            new HelpTopic { Id = "games", Title = "Games & compatibility", Glyph = "\uE7F4", Body = @"
TurboKey watches input with system-wide hooks and sends presses as **hardware scan codes**, the same way a real keyboard does, so DirectInput and raw-input games — including **exclusive fullscreen** — receive them.
## When a game ignores turbo
- **Game runs as administrator:** Windows blocks normal apps from sending it input. Restart TurboKey as administrator (see “Administrator mode”).
- **Anti-cheat:** some games block or flag simulated input. TurboKey can’t get around that and won’t try.
- **Controller-only games:** use the virtual controller.
- **Too fast:** lower Speed or raise Press.
! Autofire may break the rules of online and competitive games. Check a game’s rules before using TurboKey there; you use it at your own risk.
" },

            new HelpTopic { Id = "admin", Title = "Administrator mode", Glyph = "\uE7EF", Body = @"
Windows keeps normal programs from controlling programs that run as administrator. If a game (or its launcher) runs as administrator, TurboKey must too, or nothing will reach it.
- The status bar and **Settings** show whether TurboKey runs as **Administrator** or **Standard user**.
- **Settings → Restart as administrator** relaunches TurboKey elevated (Windows asks for permission).
- To always start elevated, use **Start with Windows → as administrator** (see “Start with Windows”).
TurboKey doesn’t need administrator rights for anything else.
" },

            new HelpTopic { Id = "autostart", Title = "Start with Windows", Glyph = "\uE7E8", Body = @"
**Settings → Behaviour → Start TurboKey when Windows starts.** At sign-in TurboKey opens quietly in the tray, with no window.
## Normal start
Adds TurboKey to your account’s startup list (no admin rights needed). It appears in Task Manager’s **Startup** tab; if you disable it there, the switch in TurboKey shows it as off, and turning it on again re-enables it. If you move TurboKey.exe, the entry is updated the next time you run it.
## Start as administrator
Turn on **…as administrator** as well. Windows never elevates startup-list programs, so TurboKey creates a **Task Scheduler** task named **TurboKey (admin autostart)** with “Run with highest privileges” that starts it at your sign-in — elevated, with **no permission prompt** each time.
- Setting it up or removing it asks for administrator permission **once**. If you decline, nothing changes and the status line says so.
- The task replaces the normal startup entry, so TurboKey never starts twice.
- If you move TurboKey.exe, switch the option off and on again so the task points to the new place.
- You can inspect it in **Task Scheduler → Task Scheduler Library**.
" },

            new HelpTopic { Id = "appearance", Title = "Appearance", Glyph = "\uE790", Body = @"
- **Settings → Appearance:** Dark, Light, or System (follows Windows’ app colour setting and switches automatically when you change it).
- The **sun / moon** button in the title bar flips between dark and light instantly.
" },

            new HelpTopic { Id = "data", Title = "Settings file & backup", Glyph = "\uE74E", Body = @"
Everything is saved automatically, a moment after each change, to:
$ %APPDATA%\TurboKey\settings.json
- Click the path at the bottom of **Settings** to open the folder.
- **Back up / move to another PC:** copy settings.json. Close TurboKey (tray → Exit) before replacing it.
- **Reset everything:** exit TurboKey and delete settings.json. A broken file is ignored and TurboKey starts fresh.
## Privacy
TurboKey makes **no network connections** of its own and collects nothing. (The optional driver **Install** buttons, used only when you confirm, run Windows Package Manager, which downloads the driver from its publisher.) It only reads input on your PC to do its job; it never records or stores what you type.
" },

            new HelpTopic { Id = "trouble", Title = "Troubleshooting", Glyph = "\uE9CE", Body = @"
## Turbo does nothing
- Is the title bar pill **TURBO ON**? Press the master hotkey to check.
- Focus the game and look at the status bar: is the right profile active, with your keys armed? If it says “no profile”, add the game or turn Global on.
- Is the card’s switch on and its input set?
- Does the game run as administrator? Restart TurboKey as administrator.
- Anti-cheat may block simulated input.
## Some presses are missed / the game thinks I’m holding the key
Lower **Speed**, or adjust **Press** — see “Speed & press length”.
## A key seems stuck
Press the master hotkey (or click the pill) to turn turbo off; this releases every key TurboKey is holding.
## My typing goes strange
A letter key in the **Global** profile turbos everywhere. Move it to a game profile, or turn Global off.
## I can’t bind Left Click
Right-click the key cap and choose **Left Click** — a left click cancels listening on purpose.
## Controller not detected
Check the status bar count. PlayStation and some generic pads need a driver (e.g. DsHidMini, DS4Windows). Unplug and reconnect; TurboKey notices new pads within a few seconds.
## Virtual controller says Unavailable
Install ViGEmBus (Settings → Optional drivers) and restart Windows if asked. TurboKey retries automatically.
## Pad turbo doesn’t reach the game
The game is probably reading your real pad. Hide it with HidHide and keep **Hide the real controller** on.
## My controller vanished from games
TurboKey was probably force-closed while hiding was on. Open and close TurboKey, or run:
$ & ""C:\Program Files\Nefarius Software Solutions\HidHide\x64\HidHideCLI.exe"" --cloak-off
## TurboKey didn’t start with Windows
Check Task Manager’s **Startup** tab (it may be disabled there), and whether TurboKey.exe was moved — switch the option off and on again.
## “TurboKey is already running”
It’s in the tray (click the ^ arrow next to the clock). Right-click the lightning bolt → Exit to quit it.
## Still stuck?
Email **support@able-ware.com**. Say which game, which keys or buttons, and what you expected to happen. Bug reports are also welcome on GitHub (`github.com/jadekitten/TurboKey/issues`).
@email
" },

            new HelpTopic { Id = "tips", Title = "Shortcuts & tips", Glyph = "\uE82F", Body = @"
- **F1** opens this help. **Esc** cancels a listening key cap.
- **Right-click** a key cap for mouse and pad inputs.
- Hover over almost anything for a tooltip.
- Use **Toggle** mode for long grinding; **Hold** for moment-to-moment control.
- Keep turbo keys in game profiles rather than Global so normal typing is never affected.
- The status bar is the quickest way to see what TurboKey thinks is happening right now.
" },

            new HelpTopic { Id = "about", Title = "About & license", Glyph = "\uE946", Body = @"
@brand
**TurboKey** is part of **Able-Ware**, Sara Drew's line of accessible software. Its sister app **KeyGrip** turns keyboard keys into an Xbox 360 controller (`github.com/jadekitten/keygrip`). Both are on the Able-Ware website: `able-ware.com`.
@website
**TurboKey** — Copyright (C) 2026 **Sara Drew** (jadekitten).
TurboKey is **free software**: you can redistribute it and/or modify it under the terms of the **GNU General Public License** as published by the Free Software Foundation, either **version 3** of the License, or (at your option) any later version.
! TurboKey is distributed in the hope that it will be useful, but **WITHOUT ANY WARRANTY**; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU General Public License for more details.
## What that means
- You may use, study, share and modify TurboKey, for any purpose.
- If you give TurboKey or a modified version to others, it must stay under the GPL and you must make its complete source code available.
## The license
@license
- Source code, releases, documentation and the full license: `github.com/jadekitten/TurboKey`
- Bug reports, ideas and pull requests are welcome there (see CONTRIBUTING.md).
- Questions or problems: email **support@able-ware.com**.
@email
## Say thanks
TurboKey is free and always will be. If it helps you and you'd like to thank its author, you can buy **Sara Drew** a coffee on Ko-fi (`ko-fi.com/saradrew847`). It's entirely optional, and TurboKey works exactly the same either way.
@donate
## Third-party components
- **Nefarius.ViGEm.Client** (MIT, GPL-compatible) is built in for the virtual controller.
- **ViGEmBus** (BSD-3-Clause), **HidHide** (MIT) and **DsHidMini** (BSD-3-Clause) by Nefarius are separate optional downloads with their own licenses. TurboKey can install them for you (Settings → Optional drivers) but does not include them.
" },
            new HelpTopic { Id = "remove", Title = "Uninstalling", Glyph = "\uE74D", Body = @"
TurboKey is a single program file with no installer. To remove it, open **Settings → Uninstall TurboKey → Uninstall…**. The window lists what will happen, and nothing is removed until you click **Uninstall**:
- **Always:** the Start-with-Windows entry and the administrator start-up task (Windows may ask for permission), HidHide hiding turned off, and TurboKey removed from HidHide's allowed apps.
- **Your choice (on by default):** delete your settings and profiles (**%APPDATA%\TurboKey**), and delete **TurboKey.exe** once TurboKey closes.
- **Drivers TurboKey installed:** if you used **Install** in Settings → Optional drivers, each of those drivers is offered with its own switch, **off** by default because other apps (DS4Windows, Steam Input…) may use them. Switch one on to remove it with Windows Package Manager; Windows asks for permission and may need a restart.
! Drivers you installed yourself (not with TurboKey's Install button) are never offered. Remove them from Windows **Settings → Apps** if you want.
## Removing it by hand
1. In **Settings**, turn off **Start TurboKey when Windows starts** (this also removes the administrator task).
2. Right-click the tray icon → **Exit** (this also turns HidHide hiding off).
3. Delete TurboKey.exe and the folder **%APPDATA%\TurboKey**.
4. Optional: uninstall **ViGEmBus**, **HidHide** and **DsHidMini** from **Settings → Apps** in Windows.
## If TurboKey is already gone
These commands remove what it may have left behind:
$ reg delete ""HKCU\Software\Microsoft\Windows\CurrentVersion\Run"" /v TurboKey /f
$ schtasks /Delete /TN ""TurboKey (admin autostart)"" /F
$ & ""C:\Program Files\Nefarius Software Solutions\HidHide\x64\HidHideCLI.exe"" --cloak-off
" },
        };
    }
}
