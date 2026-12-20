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

namespace TurboKey
{
    /// <summary>Turns HidHide's device hiding ("cloak") on and off through its command-line tool.</summary>
    public static class HidHide
    {
        static readonly object Gate = new object();

        static string Cli => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                                          @"Nefarius Software Solutions\HidHide\x64\HidHideCLI.exe");

        public static bool Installed => File.Exists(Cli);

        /// <summary>Last state we set: null = never touched (so exit doesn't change anything).</summary>
        public static bool? State { get; private set; }

        /// <summary>Removes TurboKey from HidHide's list of apps allowed to see hidden devices (used when uninstalling).</summary>
        public static bool Unregister(string exePath) => Run($"--app-unreg \"{exePath}\"");

        static bool Run(string args, int timeoutMs = 4000)
        {
            if (!Installed) return false;
            lock (Gate)
            {
                try
                {
                    using var p = Process.Start(new ProcessStartInfo(Cli, args) { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true });
                    return p != null && p.WaitForExit(timeoutMs) && p.ExitCode == 0;
                }
                catch { return false; }
            }
        }

        public static bool SetCloak(bool on, int timeoutMs = 4000)
        {
            if (!Installed) return false;
            lock (Gate)
            {
                // Re-register TurboKey every time we hide, so it can still read the real pad even if the exe was moved.
                string args = on ? $"--app-reg \"{Environment.ProcessPath}\" --cloak-on" : "--cloak-off";
                try
                {
                    using var p = Process.Start(new ProcessStartInfo(Cli, args)
                    {
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                    });
                    if (p == null || !p.WaitForExit(timeoutMs)) return false;
                    if (p.ExitCode != 0) return false;
                    State = on;
                    return true;
                }
                catch { return false; }
            }
        }
    }
}
