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
using System.Threading;
using System.Windows;
using Forms = System.Windows.Forms;

namespace TurboKey
{
    public partial class App : Application
    {
        Mutex _mutex;
        TurboEngine _engine;
        MainViewModel _vm;
        Forms.NotifyIcon _tray;
        System.Drawing.Icon _iconOn, _iconOff;
        public static bool ExitRequested { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            // When restarting elevated, wait for the old instance to exit first.
            for (int i = 0; i < e.Args.Length - 1; i++)
                if (e.Args[i] == "--wait" && int.TryParse(e.Args[i + 1], out int pid))
                    try { Process.GetProcessById(pid).WaitForExit(5000); } catch { }

            // Elevated helper: create/remove the admin autostart task, then exit (no UI, no single-instance check).
            int flag = Array.IndexOf(e.Args, AdminAutostart.Flag);
            if (flag >= 0 && e.Args.Length > flag + 2)
            {
                bool ok = AdminAutostart.Apply(e.Args[flag + 1] == "on", e.Args[flag + 2]);
                Shutdown(ok ? 0 : 1);
                return;
            }

            _mutex = new Mutex(true, "TurboKey.SingleInstance.v1", out bool created);
            if (!created)
            {
                if (Array.IndexOf(e.Args, Autostart.Flag) >= 0) { Shutdown(); return; } // already running at sign-in: stay quiet
                MessageBox.Show("TurboKey is already running — look for the lightning bolt in the system tray.", "TurboKey",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                Shutdown();
                return;
            }

            base.OnStartup(e);
            var settings = SettingsStore.Load();
            Theme.Apply(settings.Theme);

            _engine = new TurboEngine();
            _engine.Start();
            _vm = new MainViewModel(settings, _engine);
            _vm.ApplyHiding(); // re-hide the real controller now that TurboKey is open

            // Whatever way TurboKey goes away, give the real controller back to games, and take the icon out of the
            // tray so none is left behind.
            AppDomain.CurrentDomain.UnhandledException += (s, a) => { Unhide(); try { Dispatcher.Invoke(RemoveTray); } catch { } };
            AppDomain.CurrentDomain.ProcessExit += (s, a) =>
            {
                Unhide();
                try { if (!Dispatcher.HasShutdownStarted) Dispatcher.Invoke(RemoveTray); } catch { }
            };
            DispatcherUnhandledException += (s, a) => { Unhide(); RemoveTray(); };
            SessionEnding += (s, a) => { Unhide(); RemoveTray(); };

            Microsoft.Win32.SystemEvents.UserPreferenceChanged += (s, a) =>
            {
                if (settings.Theme == "System") Dispatcher.InvokeAsync(_vm.RefreshTheme);
            };

            var w = new MainWindow(_vm);
            MainWindow = w;
            SetupTray(w);
            _vm.EngineToggled += on => UpdateTray(on, showTip: true);
            UpdateTray(_vm.EngineEnabled, showTip: false);

            // Launched at sign-in: stay quietly in the tray. Otherwise honour "Start minimized".
            bool fromAutostart = Array.IndexOf(e.Args, Autostart.Flag) >= 0;
            Autostart.RepairPath();
            if (!fromAutostart && !settings.StartMinimized) w.Show();
        }

        void SetupTray(MainWindow w)
        {
            _iconOn = IconHelper.MakeIcon(true);
            _iconOff = IconHelper.MakeIcon(false);
            var menu = new Forms.ContextMenuStrip();
            menu.Items.Add("Open TurboKey", null, (s, e) => ShowMain());
            var toggle = new Forms.ToolStripMenuItem("Turbo enabled") { CheckOnClick = false };
            toggle.Click += (s, e) => _vm.EngineEnabled = !_vm.EngineEnabled;
            menu.Items.Add(toggle);
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("Exit", null, (s, e) => ExitApp());
            menu.Opening += (s, e) => toggle.Checked = _vm.EngineEnabled;

            _tray = new Forms.NotifyIcon { Icon = _iconOn, Text = "TurboKey", Visible = true, ContextMenuStrip = menu };
            _tray.MouseClick += (s, e) => { if (e.Button == Forms.MouseButtons.Left) ShowMain(); };
        }

        void UpdateTray(bool on, bool showTip)
        {
            if (_tray == null) return;
            _tray.Icon = on ? _iconOn : _iconOff;
            _tray.Text = on ? "TurboKey — turbo ON" : "TurboKey — turbo OFF";
            if (showTip && (MainWindow == null || !MainWindow.IsActive))
                _tray.ShowBalloonTip(900, "TurboKey", on ? "Turbo ON" : "Turbo OFF", Forms.ToolTipIcon.None);
        }

        public void ShowMain()
        {
            var w = MainWindow;
            if (w == null) return;
            w.Show();
            if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal;
            w.Activate();
        }

        public void ExitApp()
        {
            ExitRequested = true;
            Shutdown();
        }

        public void RestartElevated()
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = Environment.ProcessPath,
                    Arguments = "--wait " + Environment.ProcessId,
                    UseShellExecute = true,
                    Verb = "runas",
                });
            }
            catch (System.ComponentModel.Win32Exception) { return; } // UAC prompt cancelled
            ExitApp();
        }

        static void Unhide()
        {
            if (HidHide.State == true) HidHide.SetCloak(false);
        }

        /// <summary>
        /// Takes the icon out of the tray. Windows leaves an icon behind (until the mouse passes over it) if the app
        /// that made it ends without doing this, so it's called on every way out: Exit, signing out or shutting down,
        /// and a crash.
        /// </summary>
        void RemoveTray()
        {
            var t = _tray;
            _tray = null;
            if (t == null) return;
            try { t.Visible = false; t.Dispose(); } catch { }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            Unhide();
            try { _vm?.SaveNow(); } catch { }
            _engine?.Dispose();
            RemoveTray();
            try { _mutex?.ReleaseMutex(); } catch { }
            base.OnExit(e);
        }
    }
}
