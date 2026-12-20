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
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace TurboKey
{
    /// <summary>A driver TurboKey installed, offered for removal (unticked by default).</summary>
    public sealed class DriverChoice
    {
        public DriverItem Driver { get; init; }
        public bool Selected { get; set; }
        public string Label => "Also uninstall " + Driver.Name;
        public string Purpose => Driver.Purpose;
        public string Tip => $"Remove {Driver.Name} ({Driver.WingetId}) with Windows Package Manager. TurboKey installed it, but other apps may rely on it.";
    }

    public partial class UninstallWindow : Window
    {
        readonly MainViewModel _vm;
        readonly List<DriverChoice> _drivers;
        public bool Finished { get; private set; }

        public UninstallWindow(MainViewModel vm)
        {
            InitializeComponent();
            _vm = vm;
            SettingsPathRun.Text = SettingsStore.Folder;
            ExePathRun.Text = Environment.ProcessPath;

            // Only drivers TurboKey itself installed and that are still on the PC.
            vm.RefreshDrivers();
            _drivers = vm.DriverList.Where(d => d.Installed && vm.Settings.InstalledDrivers.Contains(d.WingetId))
                                    .Select(d => new DriverChoice { Driver = d }).ToList();
            DriverChecks.ItemsSource = _drivers;
            DriversBox.Visibility = _drivers.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            MouseLeftButtonDown += (s, e) => { if (e.ButtonState == MouseButtonState.Pressed) try { DragMove(); } catch { } };
        }

        void Cancel_Click(object s, RoutedEventArgs e) { if (!_busy) Close(); }
        bool _busy;

        void Report(StringBuilder log, string line) =>
            Dispatcher.Invoke(() => { log.AppendLine(line); ProgressText.Text = log.ToString().TrimEnd(); });

        async void Uninstall_Click(object s, RoutedEventArgs e)
        {
            _busy = true;
            bool delSettings = DeleteSettings.IsChecked == true, delExe = DeleteExe.IsChecked == true;
            var chosen = _drivers.Where(d => d.Selected).Select(d => d.Driver).ToList();
            OptionsPanel.IsEnabled = false; UninstallBtn.IsEnabled = false; CancelBtn.IsEnabled = false; CloseX.IsEnabled = false;
            ProgressBox.Visibility = Visibility.Visible;
            var log = new StringBuilder();
            string exe = Environment.ProcessPath;

            await Task.Run(() =>
            {
                // 1. Start with Windows
                try
                {
                    if (Autostart.IsEnabled) { Autostart.Set(false); Report(log, "✓ Removed the Start-with-Windows entry."); }
                    if (AdminAutostart.IsEnabled)
                        Report(log, AdminAutostart.RequestChange(false) && !AdminAutostart.IsEnabled
                            ? "✓ Removed the administrator start-up task."
                            : "✗ The administrator start-up task is still there (permission declined). Delete \"" + AdminAutostart.TaskName + "\" in Task Scheduler.");
                    else if (!log.ToString().Contains("Start-with-Windows")) Report(log, "✓ TurboKey wasn't set to start with Windows.");
                }
                catch (Exception ex) { Report(log, "✗ Start with Windows: " + ex.Message); }

                // 2. HidHide: give the real controller back and forget TurboKey's exe
                if (HidHide.Installed)
                {
                    HidHide.SetCloak(false);
                    HidHide.Unregister(exe);
                    Report(log, "✓ HidHide hiding is off and TurboKey is no longer in its allowed apps.");
                }

                // 3. Drivers TurboKey installed, only those the user ticked
                foreach (var d in chosen)
                {
                    Report(log, $"… Uninstalling {d.Name} — approve the Windows prompt if it appears.");
                    var (ok, msg) = DriverUninstall.Run(d);
                    Report(log, (ok ? "✓ " : "✗ ") + msg);
                    if (ok) Dispatcher.Invoke(() => _vm.Settings.InstalledDrivers.Remove(d.WingetId));
                }
            });

            // 4. Settings
            if (delSettings)
            {
                SettingsStore.Frozen = true; // nothing (including exit) may recreate the folder
                try { if (Directory.Exists(SettingsStore.Folder)) Directory.Delete(SettingsStore.Folder, true); Report(log, "✓ Deleted your settings."); }
                catch (Exception ex) { Report(log, "✗ Couldn't delete " + SettingsStore.Folder + ": " + ex.Message); }
            }
            else { _vm.SaveNow(); Report(log, "✓ Kept your settings in " + SettingsStore.Folder + "."); }

            // 5. The program file can only go once TurboKey has exited
            if (delExe)
            {
                try
                {
                    string q = exe.Replace("'", "''");
                    Process.Start(new ProcessStartInfo("powershell.exe",
                        $"-NoProfile -NonInteractive -WindowStyle Hidden -Command \"Wait-Process -Id {Environment.ProcessId} -ErrorAction SilentlyContinue; Start-Sleep -Milliseconds 500; Remove-Item -LiteralPath '{q}' -Force\"")
                    { UseShellExecute = false, CreateNoWindow = true });
                    Report(log, "✓ TurboKey.exe will be deleted when TurboKey closes.");
                }
                catch (Exception ex) { Report(log, "✗ Couldn't schedule deleting TurboKey.exe (" + ex.Message + "). Delete it yourself: " + exe); }
            }

            Report(log, "\nTurboKey is uninstalled. Thanks for using it!");
            Finished = true;
            DoneBtn.Visibility = Visibility.Visible; UninstallBtn.Visibility = Visibility.Collapsed; CancelBtn.Visibility = Visibility.Collapsed;
            DoneBtn.Focus();
        }

        void Done_Click(object s, RoutedEventArgs e) => Close();
    }
}