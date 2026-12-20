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
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Security.Principal;
using System.Windows.Threading;

namespace TurboKey
{
    public sealed class MainViewModel : Observable
    {
        public AppSettings Settings { get; }
        public TurboEngine Engine { get; }
        readonly DispatcherTimer _saveTimer;
        readonly Dispatcher _ui = Dispatcher.CurrentDispatcher;

        public MainViewModel(AppSettings settings, TurboEngine engine)
        {
            Settings = settings;
            Engine = engine;
            _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            _saveTimer.Tick += (s, e) => { _saveTimer.Stop(); SaveNow(); };

            foreach (var p in Settings.Profiles) Track(p);
            Settings.Profiles.CollectionChanged += (s, e) =>
            {
                if (e.NewItems != null) foreach (AppProfile p in e.NewItems) Track(p);
                Changed();
            };

            Engine.Enabled = Settings.EngineEnabled;
            Engine.MasterHotkey = Settings.MasterHotkey;
            Engine.VirtualPadEnabled = Settings.VirtualPad;
            Engine.EnabledChanged += v => _ui.InvokeAsync(() =>
            {
                Settings.EngineEnabled = v;
                Raise(nameof(EngineEnabled)); Raise(nameof(EngineTip));
                Save();
                EngineToggled?.Invoke(v);
            });
            Push();
            SelectedProfile = Settings.Profiles[0];
            RefreshAutostart();
            IsAdmin = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
        }

        public event Action<bool> EngineToggled;

        // -------- change tracking --------

        void Track(AppProfile p)
        {
            p.PropertyChanged += OnProfileChanged;
            p.Bindings.CollectionChanged += OnBindingsChanged;
            foreach (var b in p.Bindings) b.PropertyChanged += OnBindingChanged;
        }

        void OnProfileChanged(object s, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(AppProfile.Icon) || e.PropertyName == nameof(AppProfile.CountText) || e.PropertyName == nameof(AppProfile.ProfileTip)) return;
            Changed();
        }

        void OnBindingsChanged(object s, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null) foreach (TurboBinding b in e.NewItems) b.PropertyChanged += OnBindingChanged;
            if (e.OldItems != null) foreach (TurboBinding b in e.OldItems) b.PropertyChanged -= OnBindingChanged;
            Changed();
        }

        void OnBindingChanged(object s, PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(TurboBinding.Source):
                case nameof(TurboBinding.Output):
                case nameof(TurboBinding.Mode):
                case nameof(TurboBinding.Rate):
                case nameof(TurboBinding.Duty):
                case nameof(TurboBinding.Enabled):
                    Changed();
                    break;
            }
        }
        void Changed() { Push(); Save(); }

        public void Push() => Engine.SetProfiles(Settings.Profiles.Select(p => new ProfileSnapshot
        {
            Name = p.Name,
            Process = p.IsGlobal ? null : p.ProcessName,
            Enabled = p.Enabled,
            IncludeGlobal = p.IncludeGlobal,
            Bindings = p.Bindings.ToArray(),
        }).ToArray());

        public void Save() { _saveTimer.Stop(); _saveTimer.Start(); }
        public void SaveNow() => SettingsStore.Save(Settings);

        // -------- view state --------

        AppProfile _selected;
        public AppProfile SelectedProfile
        {
            get => _selected;
            set { if (Set(ref _selected, value) && value != null) { ShowSettings = false; ShowHelp = false; } }
        }

        bool _showSettings, _showHelp;
        public bool ShowSettings
        {
            get => _showSettings;
            set { if (Set(ref _showSettings, value)) { if (value) { ShowHelp = false; RefreshDrivers(); } Raise(nameof(ShowProfiles)); } }
        }
        public bool ShowHelp
        {
            get => _showHelp;
            set { if (Set(ref _showHelp, value)) { if (value) ShowSettings = false; Raise(nameof(ShowProfiles)); } }
        }
        public bool ShowProfiles => !_showSettings && !_showHelp;

        public bool EngineEnabled { get => Engine.Enabled; set => Engine.Enabled = value; }

        public string Theme
        {
            get => Settings.Theme;
            set
            {
                Settings.Theme = value;
                TurboKey.Theme.Apply(value);
                Raise(); Raise(nameof(ThemeGlyph)); Raise(nameof(ThemeTip));
                Save();
            }
        }
        public string ThemeGlyph => TurboKey.Theme.IsDark ? "\uE706" : "\uE708";
        public void RefreshTheme() { TurboKey.Theme.Apply(Settings.Theme); Raise(nameof(ThemeGlyph)); Raise(nameof(ThemeTip)); }

        public bool VirtualPad
        {
            get => Settings.VirtualPad;
            set { Settings.VirtualPad = value; Engine.VirtualPadEnabled = value; Raise(); Save(); ApplyHiding(); }
        }

        /// <summary>Hide the real controller from games while TurboKey is open (only matters with the virtual pad on).</summary>
        public bool HideRealPad
        {
            get => Settings.HideRealPad;
            set { Settings.HideRealPad = value; Raise(); Save(); ApplyHiding(); }
        }

        public bool HidHideInstalled => TurboKey.HidHide.Installed;

        // -------- optional drivers (Install buttons run winget only after the user confirms) --------
        public DriverItem[] DriverList { get; } = Drivers.Create();

        /// <summary>Re-checks which drivers are present (they may have been installed or removed outside TurboKey).</summary>
        public void RefreshDrivers()
        {
            foreach (var d in DriverList) d.Refresh();
            Raise(nameof(HidHideInstalled)); Raise(nameof(HideTip));
        }

        /// <summary>Called after an Install finishes, so the virtual pad and hiding pick up the new driver.</summary>
        public void DriverInstalled(DriverItem d, bool ok)
        {
            RefreshDrivers();
            // Remember that TurboKey put it there, so "Uninstall TurboKey" can offer to take it away again.
            if ((ok || d.Installed) && !Settings.InstalledDrivers.Contains(d.WingetId)) { Settings.InstalledDrivers.Add(d.WingetId); SaveNow(); }
            if (d.WingetId == "Nefarius.HidHide" && TurboKey.HidHide.Installed) ApplyHiding();
        }
        string _hideStatus = "";
        public string HideStatus { get => _hideStatus; private set { if (Set(ref _hideStatus, value)) Raise(nameof(HideTip)); } }

        /// <summary>Hiding is on only while TurboKey runs AND the virtual pad is on; otherwise games would have no controller at all.</summary>
        public void ApplyHiding()
        {
            if (!TurboKey.HidHide.Installed) { HideStatus = "HidHide is not installed."; return; }
            bool want = Settings.HideRealPad && Settings.VirtualPad;
            HideStatus = "Updating…";
            System.Threading.Tasks.Task.Run(() =>
            {
                bool ok = TurboKey.HidHide.SetCloak(want);
                _ui.InvokeAsync(() => HideStatus = !ok ? "Couldn't reach HidHide."
                    : want ? "Real controller hidden from games — shown again when TurboKey closes."
                    : Settings.VirtualPad ? "Real controller visible to games." : "Real controller visible (virtual pad is off).");
            });
        }
        public bool CloseToTray { get => Settings.CloseToTray; set { Settings.CloseToTray = value; Raise(); Save(); } }
        // -------- start with Windows (normal = Run key, admin = scheduled task) --------

        bool _startWin, _startAdmin, _autostartBusy;
        string _autostartStatus = "";
        public bool StartWithWindows { get => _startWin; set => ApplyAutostart(value, _startAdmin); }
        public bool StartAsAdmin { get => _startAdmin; set => ApplyAutostart(_startWin, value); }
        public bool AutostartBusy { get => _autostartBusy; private set { Set(ref _autostartBusy, value); Raise(nameof(AutostartIdle)); } }
        public bool AutostartIdle => !_autostartBusy;
        public string AutostartStatus { get => _autostartStatus; private set { if (Set(ref _autostartStatus, value)) { Raise(nameof(AutostartTip)); Raise(nameof(AdminAutostartTip)); } } }

        /// <summary>Reads the real state from Windows (the Run key and Task Scheduler), not from settings.json.</summary>
        public void RefreshAutostart()
        {
            bool admin = AdminAutostart.IsEnabled;
            _startWin = admin || Autostart.IsEnabled;
            _startAdmin = admin || (!_startWin && Settings.AutostartAsAdmin);
            Raise(nameof(StartWithWindows)); Raise(nameof(StartAsAdmin)); Raise(nameof(AutostartTip)); Raise(nameof(AdminAutostartTip));
            AutostartStatus = admin ? "Starts as administrator at sign-in (Task Scheduler task \"" + AdminAutostart.TaskName + "\")."
                            : _startWin ? "Starts at sign-in as a normal user."
                            : "";
        }

        async void ApplyAutostart(bool on, bool admin)
        {
            if (_autostartBusy) return;
            AutostartBusy = true;
            AutostartStatus = on && admin ? "Waiting for Windows permission (UAC)…" : "Updating…";
            bool ok = await System.Threading.Tasks.Task.Run(() =>
            {
                try
                {
                    bool adminNow = AdminAutostart.IsEnabled;
                    if (on && admin)
                    {
                        bool done = adminNow || AdminAutostart.RequestChange(true);
                        if (done) Autostart.Set(false); // the task replaces the Run entry, so it never starts twice
                        return done;
                    }
                    bool removed = !adminNow || AdminAutostart.RequestChange(false);
                    if (removed) Autostart.Set(on);
                    return removed;
                }
                catch { return false; }
            });
            if (ok) { Settings.AutostartAsAdmin = admin; Save(); }
            AutostartBusy = false;
            RefreshAutostart();
            if (!ok) AutostartStatus = "Not changed: the administrator permission prompt was declined or failed.";
        }
        public bool StartMinimized { get => Settings.StartMinimized; set { Settings.StartMinimized = value; Raise(); Save(); } }

        public string MasterHotkeyName => Settings.MasterHotkey?.IsNone != false ? "None" : Settings.MasterHotkey.Name;
        bool _capHotkey;
        public bool CapturingHotkey { get => _capHotkey; set { if (Set(ref _capHotkey, value)) Raise(nameof(HotkeyTip)); } }
        public void SetMasterHotkey(InputRef r)
        {
            Settings.MasterHotkey = r ?? new InputRef();
            Engine.MasterHotkey = r;
            Raise(nameof(MasterHotkeyName)); Raise(nameof(EngineTip)); Raise(nameof(HotkeyTip));
            Save();
        }

        public bool IsAdmin { get; }

        // ---------- context-sensitive tooltips ----------
        int _armedCount, _xPads, _dPads;
        string _profileName, _fgName;

        string HotkeyPhrase => Settings.MasterHotkey?.IsNone != false ? "set a master hotkey in Settings" : $"press {MasterHotkeyName} anywhere";
        public string EngineTip => EngineEnabled
            ? $"Turbo is ON — armed turbo keys fire in their profiles.\nClick, or {HotkeyPhrase}, to switch every turbo key off at once."
            : $"Turbo is OFF — nothing fires, toggled keys are reset.\nClick, or {HotkeyPhrase}, to switch turbo back on.";
        public string ThemeTip => TurboKey.Theme.IsDark ? "Switch to light mode" : "Switch to dark mode";
        public string HotkeyTip => _capHotkey ? "Listening — press the new master hotkey (key or mouse button). Esc or a left click cancels."
            : Settings.MasterHotkey?.IsNone != false ? "No master hotkey. Click, then press a key to use one."
            : $"Master hotkey: {MasterHotkeyName}. It switches turbo on/off from anywhere, even inside fullscreen games, and isn't passed to the game.\nClick to change · right-click to clear.";
        public string ForegroundTip => SelfFocused
            ? "TurboKey itself is focused, so turbo is paused while you edit.\nSwitch to a game or app to arm its turbo keys."
            : _profileName == null
                ? $"{ForegroundText} is focused and no profile applies (Global is off).\nAdd it with “Add application / game”, or turn Global on."
                : $"{ForegroundText} is focused, so the “{_profileName}” profile is active.";
        public string ArmedTip => _armedCount == 0
            ? "No turbo keys are armed for the focused app — none are set up, or they're switched off."
            : $"{_armedCount} turbo key{(_armedCount == 1 ? " is" : "s are")} ready to fire in the focused app.";
        public string PadsTip => (_xPads + _dPads == 0
                ? "No controllers detected. PlayStation and some generic pads need a driver such as DsHidMini or DS4Windows."
                : $"{_xPads} XInput (Xbox-style) and {_dPads} DirectInput controller(s) detected. Pads that show up in both are counted once.")
            + $"\nVirtual Xbox controller: {VpadText}.";
        public string VpadTip => VpadText == "Off"
            ? "Off. Turn on to mirror your real controller into a virtual Xbox 360 pad with turbo applied (needs the ViGEmBus driver)."
            : VpadText.StartsWith("Unavailable") ? $"{VpadText}.\nInstall ViGEmBus (Settings → Optional drivers) — TurboKey connects within a few seconds."
            : VpadText.StartsWith("Connected") ? $"{VpadText}. Games should read this pad; hide the real one with HidHide so they don't read both."
            : VpadText;
        public string HideTip => !TurboKey.HidHide.Installed
            ? "HidHide isn't installed, so the real controller can't be hidden from games."
            : (Settings.HideRealPad
                ? (Settings.VirtualPad ? "On: the real controller is hidden from games while TurboKey is open, and shown again when it closes."
                                       : "On, but waiting: hiding only starts while the virtual controller is on, so games always have a controller.")
                : "Off: games see both your real controller and the virtual one.")
              + (string.IsNullOrEmpty(_hideStatus) ? "" : $"\nNow: {_hideStatus}");
        public string AutostartTip => _autostartBusy ? "Updating…"
            : _startWin ? (_startAdmin ? "On — TurboKey starts as administrator at sign-in (Task Scheduler)." : "On — TurboKey starts in the tray at sign-in.") + "\nClick to stop starting with Windows."
            : "Off. Click to start TurboKey quietly in the tray whenever you sign in.";
        public string AdminAutostartTip => _startAdmin && _startWin
            ? "On — a Task Scheduler task starts TurboKey elevated at sign-in with no prompt, so turbo reaches games that run as administrator.\nTurning it off asks for administrator permission once."
            : _startAdmin ? "Will start as administrator once “Start with Windows” is on."
            : "Off. Turn on to start elevated at sign-in (asks for administrator permission once, then never again).";
        public string AdminTip => IsAdmin
            ? "Running as administrator: turbo also reaches games that run elevated."
            : "Running as a normal user: games running as administrator won't receive turbo.\nUse Settings → Restart as administrator, or start with Windows as administrator.";
        public string AdminText => IsAdmin ? "Administrator" : "Standard user";
        public string SettingsPath => SettingsStore.FilePath;

        // -------- live status (polled by the window) --------

        string _fg = "", _profileText = "", _armed = "", _pads = "", _vpad = "Off";
        bool _selfFocused;
        public string ForegroundText { get => _fg; private set => Set(ref _fg, value); }
        public string ProfileText { get => _profileText; private set => Set(ref _profileText, value); }
        public string ArmedText { get => _armed; private set => Set(ref _armed, value); }
        public string PadsText { get => _pads; private set => Set(ref _pads, value); }
        public string VpadText { get => _vpad; private set => Set(ref _vpad, value); }
        public bool SelfFocused { get => _selfFocused; private set => Set(ref _selfFocused, value); }

        int _tick;
        public void Tick()
        {
            var live = Engine.LiveIds;
            if (_selected != null) foreach (var b in _selected.Bindings) b.Live = live.Contains(b.Id);

            if (++_tick % 4 != 0) return;
            var st = Engine.Status;
            SelfFocused = st.SelfFocused;
            ForegroundText = st.SelfFocused ? "TurboKey" : (string.IsNullOrEmpty(st.Foreground) ? "Desktop" : st.Foreground + ".exe");
            ProfileText = st.SelfFocused ? "paused while you edit"
                        : st.ProfileName == null ? "no profile — nothing armed" : st.ProfileName;
            ArmedText = st.Armed == 1 ? "1 turbo key armed" : $"{st.Armed} turbo keys armed";
            int pads = st.XInputPads + st.DInputPads;
            PadsText = pads == 0 ? "No controllers" : $"{st.XInputPads} XInput · {st.DInputPads} DirectInput";
            VpadText = st.VirtualPad;
            _armedCount = st.Armed; _xPads = st.XInputPads; _dPads = st.DInputPads; _profileName = st.ProfileName; _fgName = st.Foreground;
            Raise(nameof(ForegroundTip)); Raise(nameof(ArmedTip)); Raise(nameof(PadsTip)); Raise(nameof(VpadTip));
        }
    }
}
