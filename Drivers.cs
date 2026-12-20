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

using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace TurboKey
{
    /// <summary>
    /// One optional third-party driver TurboKey can use. TurboKey itself never downloads anything: the Install
    /// button (after the user confirms) runs Windows Package Manager (winget), which fetches the publisher's
    /// official installer from the winget community repository's manifest.
    /// </summary>
    public sealed class DriverItem : Observable
    {
        public string Name { get; init; }
        public string Purpose { get; init; }
        public string WingetId { get; init; }
        public string Publisher { get; init; } = "Nefarius Software Solutions e.U.";
        public string License { get; init; }
        public string Url { get; init; }
        public bool MayNeedRestart { get; init; }
        public Func<bool> Detect { get; init; }

        bool _installed, _busy;
        string _status = "";
        public bool Installed { get => _installed; private set { if (Set(ref _installed, value)) { Raise(nameof(CanInstall)); Raise(nameof(Badge)); Raise(nameof(Tip)); } } }
        public bool Busy { get => _busy; private set { if (Set(ref _busy, value)) { Raise(nameof(CanInstall)); Raise(nameof(ButtonText)); Raise(nameof(Tip)); } } }
        public string Status { get => _status; private set { if (Set(ref _status, value)) Raise(nameof(Tip)); } }
        public bool CanInstall => !_installed && !_busy;
        public string Badge => _installed ? "Installed" : "Not installed";
        public string ButtonText => _busy ? "Installing…" : "Install";

        public string Tip => _busy
            ? $"Installing {Name} with winget… Approve the Windows administrator prompt if it appears."
            : _installed
                ? $"{Name} is installed. To remove it, use Windows Settings → Apps."
                : $"Download and install {Name} ({WingetId}) from {Publisher} using Windows Package Manager (winget). You'll be asked to confirm first; Windows will ask for administrator permission.";

        public void Refresh()
        {
            bool ok;
            try { ok = Detect(); } catch { ok = false; }
            Installed = ok;
        }

        public string ConfirmText =>
            $"Install {Name}?\n\n" +
            $"{Purpose}\n\n" +
            "TurboKey will run Windows Package Manager (winget) to download and install:\n\n" +
            $"    {Name}  —  package {WingetId}\n" +
            $"    Publisher: {Publisher}\n" +
            $"    License: {License}\n" +
            $"    Project: {Url}\n\n" +
            "By continuing you accept the package's license. Windows will ask for administrator permission" +
            (MayNeedRestart ? ", and a restart may be needed before it works." : ".") +
            "\n\nContinue?";

        /// <summary>Runs winget. Returns (success, message for the user).</summary>
        public async Task<(bool ok, string message)> InstallAsync()
        {
            if (Busy) return (false, "Already installing.");
            Busy = true; Status = "Downloading and installing…";
            try
            {
                var (started, exit, output) = await Task.Run(() => Drivers.RunWinget(
                    $"install --id {WingetId} --exact --source winget --silent --accept-package-agreements --accept-source-agreements --disable-interactivity"));
                Refresh();
                if (!started)
                {
                    Status = "";
                    return (false, "Windows Package Manager (winget) isn't available on this PC.\n\nYou can install it from the Microsoft Store (\"App Installer\"), or download " + Name + " yourself from:\n" + Url);
                }
                if (Installed)
                {
                    Status = MayNeedRestart ? "Installed. Restart Windows if it doesn't work straight away." : "Installed.";
                    return (true, Status);
                }
                if (exit == unchecked((int)0x8A15002B)) // APPINSTALLER_CLI_ERROR_UPDATE_NOT_APPLICABLE: already installed
                {
                    Status = "Windows says it's already installed — restart Windows if TurboKey still can't see it.";
                    return (false, $"Windows Package Manager reports that {Name} is already installed, but TurboKey can't detect it yet.\n\nRestart Windows. If that doesn't help, repair or reinstall it from Windows Settings → Apps, or from:\n{Url}");
                }                Status = exit == 0 ? "Finished — restart Windows to complete it." : $"Install didn't complete (winget code 0x{exit:X8}).";
                return (exit == 0, exit == 0
                    ? $"{Name} was installed, but Windows needs a restart before TurboKey can see it."
                    : $"{Name} wasn't installed (winget code 0x{exit:X8}). It may have been cancelled, or the Windows administrator prompt declined.\n\nYou can try again, or download it yourself from:\n{Url}\n\n{Drivers.Tail(output)}");
            }
            finally { Busy = false; }
        }
    }

    public static class DriverUninstall
    {
        /// <summary>Runs winget uninstall. Success = the driver is no longer detected (or winget reported success).</summary>
        public static (bool ok, string message) Run(DriverItem d)
        {
            var (started, exit, output) = Drivers.RunWinget(
                $"uninstall --id {d.WingetId} --exact --source winget --silent --accept-source-agreements --disable-interactivity");
            d.Refresh();
            if (!started) return (false, $"{d.Name}: not removed — Windows Package Manager (winget) isn't available. Remove it from Windows Settings → Apps.");
            if (!d.Installed) return (true, $"{d.Name}: removed.");
            if (exit == 0) return (true, $"{d.Name}: removed — restart Windows to finish.");
            return (false, $"{d.Name}: not removed (winget code 0x{exit:X8}; the administrator prompt may have been declined). Remove it from Windows Settings → Apps.");
        }
    }

    public static class Drivers
    {
        static bool ServiceExists(string name)
        {
            using var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + name);
            return k != null;
        }

        public static DriverItem[] Create() => new[]
        {
            new DriverItem
            {
                Name = "ViGEmBus", WingetId = "ViGEm.ViGEmBus", License = "BSD-3-Clause",
                Url = "https://github.com/nefarius/ViGEmBus",
                Purpose = "Needed for the virtual Xbox controller (pad-to-pad turbo).",
                MayNeedRestart = true, Detect = () => ServiceExists("ViGEmBus"),
            },
            new DriverItem
            {
                Name = "HidHide", WingetId = "Nefarius.HidHide", License = "MIT",
                Url = "https://github.com/nefarius/HidHide",
                Purpose = "Hides the real controller from games so they only see the virtual one.",
                MayNeedRestart = true, Detect = () => HidHide.Installed,
            },
            new DriverItem
            {
                Name = "DsHidMini", WingetId = "Nefarius.DsHidMini", License = "BSD-3-Clause",
                Url = "https://github.com/nefarius/DsHidMini",
                Purpose = "Makes PlayStation 3 (DualShock 3) controllers work as Xbox (XInput) pads.",
                MayNeedRestart = false,
                Detect = () => File.Exists(Path.Combine(Environment.SystemDirectory, @"drivers\UMDF\dshidmini.dll")),
            },
        };

        internal static (bool started, int exit, string output) RunWinget(string args, int timeoutMs = 15 * 60 * 1000)
        {
            try
            {
                using var p = Process.Start(new ProcessStartInfo("winget", args)
                {
                    UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardOutput = true, RedirectStandardError = true,
                });
                if (p == null) return (false, -1, "");
                var outTask = p.StandardOutput.ReadToEndAsync();
                var errTask = p.StandardError.ReadToEndAsync();
                if (!p.WaitForExit(timeoutMs)) { try { p.Kill(true); } catch { } return (true, -1, "Timed out."); }
                return (true, p.ExitCode, outTask.Result + errTask.Result);
            }
            catch (System.ComponentModel.Win32Exception) { return (false, -1, ""); }
        }

        /// <summary>Last few meaningful lines of winget's output (it prints progress bars with carriage returns).</summary>
        internal static string Tail(string output)
        {
            if (string.IsNullOrWhiteSpace(output)) return "";
            var lines = output.Replace("\r\n", "\n").Split('\n');
            var keep = new System.Collections.Generic.List<string>();
            for (int i = lines.Length - 1; i >= 0 && keep.Count < 4; i--)
            {
                var l = lines[i]; int cr = l.LastIndexOf('\r'); if (cr >= 0) l = l.Substring(cr + 1);
                l = l.Trim(); if (l.Length > 1 && l.IndexOfAny(new[] { '█', '▒' }) < 0) keep.Insert(0, l);
            }
            return keep.Count == 0 ? "" : "winget said:\n" + string.Join("\n", keep);
        }
    }
}
