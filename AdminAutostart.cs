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
using System.Security;
using System.Security.Principal;
using System.Text;

namespace TurboKey
{
    /// <summary>
    /// "Start with Windows as administrator". Windows never elevates programs from the Run key, so this uses a
    /// Task Scheduler task with "Run with highest privileges" and a sign-in trigger — it starts TurboKey elevated with
    /// no UAC prompt at every sign-in. Creating or deleting the task needs admin rights once, so a non-elevated
    /// TurboKey relaunches itself elevated with <see cref="Flag"/> to make the change.
    /// </summary>
    public static class AdminAutostart
    {
        public const string TaskName = "TurboKey (admin autostart)";
        public const string Flag = "--set-admin-autostart";

        public static bool IsEnabled => Schtasks($"/Query /TN \"{TaskName}\"") == 0;

        static bool IsElevated => new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);

        /// <summary>Create/remove the task, elevating with a UAC prompt if needed. Returns false if declined or failed.</summary>
        public static bool RequestChange(bool on)
        {
            string user = WindowsIdentity.GetCurrent().Name;
            if (IsElevated) return Apply(on, user);
            try
            {
                using var p = Process.Start(new ProcessStartInfo
                {
                    FileName = Environment.ProcessPath,
                    Arguments = $"{Flag} {(on ? "on" : "off")} \"{user}\"",
                    UseShellExecute = true,
                    Verb = "runas",
                });
                if (p == null || !p.WaitForExit(30000)) return false;
                return p.ExitCode == 0;
            }
            catch (System.ComponentModel.Win32Exception) { return false; } // UAC declined
        }

        /// <summary>Runs inside the elevated helper instance.</summary>
        public static bool Apply(bool on, string user)
        {
            if (!on) return !IsEnabled || Schtasks($"/Delete /TN \"{TaskName}\" /F") == 0;

            string xml = $@"<?xml version=""1.0"" encoding=""UTF-16""?>
<Task version=""1.2"" xmlns=""http://schemas.microsoft.com/windows/2004/02/mit/task"">
  <RegistrationInfo>
    <Description>Starts TurboKey as administrator when {Esc(user)} signs in, so turbo also works in games that run as administrator.</Description>
  </RegistrationInfo>
  <Triggers>
    <LogonTrigger>
      <Enabled>true</Enabled>
      <UserId>{Esc(user)}</UserId>
      <Delay>PT3S</Delay>
    </LogonTrigger>
  </Triggers>
  <Principals>
    <Principal id=""Author"">
      <UserId>{Esc(user)}</UserId>
      <LogonType>InteractiveToken</LogonType>
      <RunLevel>HighestAvailable</RunLevel>
    </Principal>
  </Principals>
  <Settings>
    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
    <AllowHardTerminate>true</AllowHardTerminate>
    <StartWhenAvailable>false</StartWhenAvailable>
    <IdleSettings><StopOnIdleEnd>false</StopOnIdleEnd><RestartOnIdle>false</RestartOnIdle></IdleSettings>
    <AllowStartOnDemand>true</AllowStartOnDemand>
    <Enabled>true</Enabled>
    <Hidden>false</Hidden>
    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
    <Priority>4</Priority>
  </Settings>
  <Actions Context=""Author"">
    <Exec>
      <Command>{Esc(Environment.ProcessPath)}</Command>
      <Arguments>{Autostart.Flag}</Arguments>
    </Exec>
  </Actions>
</Task>";
            string file = Path.Combine(Path.GetTempPath(), "TurboKey-task-" + Guid.NewGuid().ToString("N") + ".xml");
            try
            {
                File.WriteAllText(file, xml, Encoding.Unicode);
                return Schtasks($"/Create /TN \"{TaskName}\" /XML \"{file}\" /F") == 0;
            }
            finally { try { File.Delete(file); } catch { } }
        }

        static string Esc(string s) => SecurityElement.Escape(s ?? "");

        static int Schtasks(string args)
        {
            try
            {
                using var p = Process.Start(new ProcessStartInfo("schtasks.exe", args)
                {
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                });
                if (p == null) return -1;
                p.StandardOutput.ReadToEnd(); p.StandardError.ReadToEnd();
                return p.WaitForExit(10000) ? p.ExitCode : -1;
            }
            catch { return -1; }
        }
    }
}
