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
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Serialization;
using System.Windows.Media;

namespace TurboKey
{
    public enum InputKind { None = 0, Key = 1, Mouse = 2, XInput = 3, DInput = 4 }
    public enum TurboMode { Hold = 0, Toggle = 1 }

    /// <summary>One physical input: a key (VK code), mouse button (1-5), Xbox button (bit mask) or DirectInput button (index).</summary>
    public sealed class InputRef : IEquatable<InputRef>
    {
        public InputKind Kind { get; set; }
        public int Code { get; set; }

        public InputRef() { }
        public InputRef(InputKind kind, int code) { Kind = kind; Code = code; }

        [JsonIgnore] public bool IsNone => Kind == InputKind.None;
        [JsonIgnore] public string Name => InputNames.Name(this);
        [JsonIgnore] public string KindLabel => InputNames.KindLabel(Kind);

        public bool Equals(InputRef o) => o != null && o.Kind == Kind && o.Code == Code;
        public override bool Equals(object o) => Equals(o as InputRef);
        public override int GetHashCode() => ((int)Kind << 24) ^ Code;
    }

    public abstract class Observable : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnChanged(string name) { }
        protected void Raise([CallerMemberName] string name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        protected bool Set<T>(ref T field, T value, [CallerMemberName] string name = null)
        {
            if (Equals(field, value)) return false;
            field = value; Raise(name); OnChanged(name); return true;
        }
    }

    public sealed class TurboBinding : Observable
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        InputRef _source = new InputRef();
        public InputRef Source
        {
            get => _source;
            set { if (Set(ref _source, value ?? new InputRef())) RaiseDerived(); }
        }

        InputRef _output = new InputRef();
        /// <summary>What gets pulsed. None = same as the source.</summary>
        public InputRef Output
        {
            get => _output;
            set { if (Set(ref _output, value ?? new InputRef())) RaiseDerived(); }
        }

        TurboMode _mode;
        public TurboMode Mode { get => _mode; set => Set(ref _mode, value); }

        double _rate = 12;
        /// <summary>Presses per second.</summary>
        public double Rate { get => _rate; set { if (Set(ref _rate, Math.Round(Math.Clamp(value, 1, 30)))) Raise(nameof(RateText)); } }

        double _duty = 50;
        /// <summary>Percentage of each cycle the input is held down.</summary>
        public double Duty { get => _duty; set { if (Set(ref _duty, Math.Round(Math.Clamp(value, 10, 90)))) Raise(nameof(DutyText)); } }

        bool _enabled = true;
        public bool Enabled { get => _enabled; set => Set(ref _enabled, value); }

        [JsonIgnore] public InputRef EffectiveOutput => _output.IsNone ? _source : _output;
        [JsonIgnore] public bool HasCustomOutput => !_output.IsNone;
        [JsonIgnore] public string OutputName => _output.IsNone ? "Same" : _output.Name;
        [JsonIgnore] public string OutputKindLabel => _output.IsNone ? "OUTPUT" : _output.KindLabel;
        [JsonIgnore] public string RateText => $"{Rate:0}/s";
        [JsonIgnore] public string DutyText => $"{Duty:0}%";

        [JsonIgnore]
        public string Hint
        {
            get
            {
                if (_source.IsNone) return "Click the key cap, then press any key, mouse button or controller button. Right-click it for Left Click and pad buttons.";
                var o = EffectiveOutput;
                if (o.Kind == InputKind.DInput) return "DirectInput buttons can't be re-sent directly. Right-click the output to pick a key, mouse button or Xbox button.";
                if (o.Kind == InputKind.XInput) return "Fires on the virtual Xbox pad: turn it on in Settings (needs ViGEmBus; hide the real pad with HidHide so the game only sees the virtual one).";
                if (_source.Kind == InputKind.XInput || _source.Kind == InputKind.DInput) return "The controller button still reaches the game as normal; the turbo output is sent alongside it.";
                return "";
            }
        }

        bool _live, _capS, _capO;
        [JsonIgnore] public bool Live { get => _live; set => Set(ref _live, value); }
        [JsonIgnore] public bool CapturingSource { get => _capS; set => Set(ref _capS, value); }
        [JsonIgnore] public bool CapturingOutput { get => _capO; set => Set(ref _capO, value); }

        // ---------- context-sensitive tooltips ----------
        static readonly string[] TipProps = { nameof(SourceTip), nameof(OutputTip), nameof(RateTip), nameof(DutyTip),
                                              nameof(HoldTip), nameof(ToggleTip), nameof(EnabledTip), nameof(LiveTip) };
        protected override void OnChanged(string name)
        {
            if (Array.IndexOf(TipProps, name) < 0) foreach (var p in TipProps) Raise(p);
        }

        string SrcName => _source.IsNone ? "the input" : _source.Name;

        [JsonIgnore]
        public string SourceTip
        {
            get
            {
                if (_capS) return "Listening — press any key, mouse button or controller button to autofire.\nEsc or a left click cancels. Right-click for Left Click and pad buttons.";
                if (_source.IsNone) return "No input yet. Click, then press the key, mouse button or controller button to autofire.\nRight-click for Left Click and pad buttons.";
                string how = _mode == TurboMode.Hold ? $"Hold {_source.Name} to autofire." : $"Tap {_source.Name} to start autofire, tap again to stop.";
                string what = _source.Kind == InputKind.Key || _source.Kind == InputKind.Mouse
                    ? "While this profile is active the game gets TurboKey's rapid presses instead of your held press."
                    : "Controller buttons can't be blocked, so the game also sees the real button unless the pad is hidden with HidHide.";
                return $"Input: {_source.Name} ({_source.KindLabel.ToLowerInvariant()}). {how}\n{what}\nClick to change · right-click for more inputs.";
            }
        }

        [JsonIgnore]
        public string OutputTip
        {
            get
            {
                if (_capO) return "Listening — press what should be fired instead.\nPressing the same input as the left key cap sets this back to Same. Esc cancels.";
                var o = EffectiveOutput;
                string fires = _output.IsNone ? $"Fires {SrcName} itself (Same)." : $"Fires {o.Name} instead of {SrcName}.";
                string extra = o.Kind == InputKind.XInput ? "\nGoes to the virtual Xbox controller — turn it on in Settings."
                             : o.Kind == InputKind.DInput ? "\nDirectInput buttons can't be sent; pick a key, mouse or Xbox button."
                             : "";
                return fires + extra + "\nClick to choose a different output · right-click for mouse and pad options" + (_output.IsNone ? "." : " · × resets to Same.");
            }
        }

        [JsonIgnore]
        public string RateTip
        {
            get
            {
                string advice = _rate >= 25 ? "\nVery fast — many 60 FPS games can't register this many. Lower it if presses are missed."
                              : _rate <= 5 ? "\nSlow, deliberate presses." : "\n10–20 per second works in most games.";
                return $"Speed: {_rate:0} presses per second (one every {1000 / _rate:0} ms).{advice}";
            }
        }

        [JsonIgnore]
        public string DutyTip
        {
            get
            {
                double cycle = 1000 / _rate, down = cycle * _duty / 100;
                return $"Press length: held down {_duty:0}% of each cycle — about {down:0} ms down, {cycle - down:0} ms up.\nRaise it if the game misses presses; lower it if the game thinks the key is held.";
            }
        }

        [JsonIgnore] public string HoldTip => _mode == TurboMode.Hold ? $"Hold (selected): autofires while you hold {SrcName}." : $"Hold: autofire only while you hold {SrcName}.";
        [JsonIgnore] public string ToggleTip => _mode == TurboMode.Toggle ? $"Toggle (selected): tap {SrcName} once to start, again to stop." : $"Toggle: tap {SrcName} once to start autofire, again to stop — no need to keep holding.";
        [JsonIgnore] public string EnabledTip => _enabled ? "On — click to pause this turbo key without deleting it." : "Off — this turbo key never fires. Click to turn it back on.";
        [JsonIgnore] public string LiveTip => _live ? $"Firing now — {SrcName} is being autofired." : "Lights up green while this turbo key is firing.";

        void RaiseDerived()
        {
            Raise(nameof(Hint)); Raise(nameof(OutputName)); Raise(nameof(OutputKindLabel));
            Raise(nameof(HasCustomOutput)); Raise(nameof(EffectiveOutput));
        }
    }

    public sealed class AppProfile : Observable
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        string _name = "Global";
        public string Name { get => _name; set => Set(ref _name, value); }

        string _process;
        /// <summary>Process name without ".exe". Null/empty = the Global profile.</summary>
        public string ProcessName
        {
            get => _process;
            set { if (Set(ref _process, value)) { Raise(nameof(IsGlobal)); Raise(nameof(Subtitle)); Raise(nameof(ScopeText)); } }
        }

        string _exe;
        public string ExePath { get => _exe; set { if (Set(ref _exe, value)) Raise(nameof(Icon)); } }

        bool _enabled = true;
        public bool Enabled { get => _enabled; set => Set(ref _enabled, value); }

        bool _includeGlobal;
        public bool IncludeGlobal { get => _includeGlobal; set => Set(ref _includeGlobal, value); }

        ObservableCollection<TurboBinding> _bindings;
        public ObservableCollection<TurboBinding> Bindings
        {
            get => _bindings;
            set
            {
                if (_bindings != null) _bindings.CollectionChanged -= OnBindingsChanged;
                _bindings = value ?? new ObservableCollection<TurboBinding>();
                _bindings.CollectionChanged += OnBindingsChanged;
                Raise(); Raise(nameof(CountText));
            }
        }

        public AppProfile() { Bindings = new ObservableCollection<TurboBinding>(); }

        void OnBindingsChanged(object s, NotifyCollectionChangedEventArgs e) { Raise(nameof(CountText)); Raise(nameof(ProfileTip)); }

        protected override void OnChanged(string name)
        {
            if (name != nameof(ProfileTip)) Raise(nameof(ProfileTip));
        }

        [JsonIgnore]
        public string ProfileTip
        {
            get
            {
                int n = _bindings?.Count ?? 0;
                string keys = n == 1 ? "1 turbo key" : $"{n} turbo keys";
                if (IsGlobal)
                    return _enabled ? $"Global — {keys}, used in every app that has no profile of its own."
                                    : $"Global is off — {keys} that won't fire. Turbo only works in apps with their own profile.";
                string s = $"{_name} ({_process}.exe) — {keys}, active only while it's the focused window.";
                if (!_enabled) s += "\nThis profile is off, so the Global profile applies to this app instead.";
                else if (_includeGlobal) s += "\nAlso fires the Global profile's turbo keys.";
                return s;
            }
        }

        [JsonIgnore] public bool IsGlobal => string.IsNullOrEmpty(_process);
        public override string ToString() => Name; // what screen readers announce in the profile list
        [JsonIgnore] public string HeadingTip => IsGlobal ? "The Global profile can't be renamed." : $"Click to rename this profile. It still matches {_process}.exe whatever it's called.";
        [JsonIgnore] public string Subtitle => IsGlobal ? "Every application" : _process + ".exe";
        [JsonIgnore] public string CountText => _bindings.Count.ToString();
        [JsonIgnore] public ImageSource Icon => IconHelper.ForExe(_exe);
        [JsonIgnore]
        public string ScopeText => IsGlobal
            ? "Active in every app that doesn't have its own profile. Turn it off to only use turbo inside chosen apps."
            : $"Active only while {_process}.exe is the focused window — fullscreen or windowed.";
    }

    public sealed class AppSettings
    {
        public ObservableCollection<AppProfile> Profiles { get; set; } = new ObservableCollection<AppProfile>();
        public string Theme { get; set; } = "Dark";
        public InputRef MasterHotkey { get; set; } = new InputRef(InputKind.Key, 0x13); // Pause/Break
        public bool EngineEnabled { get; set; } = true;
        public bool VirtualPad { get; set; }
        public bool HideRealPad { get; set; } = true;
        public bool CloseToTray { get; set; } = true;
        public bool StartMinimized { get; set; }
        public bool AutostartAsAdmin { get; set; }

        /// <summary>winget ids of drivers that TurboKey's own Install button installed, so uninstalling TurboKey can offer to remove them.</summary>
        public System.Collections.Generic.List<string> InstalledDrivers { get; set; } = new System.Collections.Generic.List<string>();
    }

    public static class InputNames
    {
        public static string KindLabel(InputKind k) => k switch
        {
            InputKind.Key => "KEYBOARD",
            InputKind.Mouse => "MOUSE",
            InputKind.XInput => "GAMEPAD",
            InputKind.DInput => "DIRECTINPUT",
            _ => "INPUT",
        };

        public static readonly (int code, string name)[] XButtons =
        {
            (0x1000, "A / ✕"), (0x2000, "B / ○"), (0x4000, "X / □"), (0x8000, "Y / △"),
            (0x100, "LB / L1"), (0x200, "RB / R1"), (0x10000, "LT / L2"), (0x20000, "RT / R2"),
            (0x1, "D-Pad Up"), (0x2, "D-Pad Down"), (0x4, "D-Pad Left"), (0x8, "D-Pad Right"),
            (0x10, "Start"), (0x20, "Back / Select"), (0x40, "LS / L3"), (0x80, "RS / R3"),
        };

        public static string Name(InputRef r)
        {
            switch (r.Kind)
            {
                case InputKind.Key: return KeyName(r.Code);
                case InputKind.Mouse:
                    return r.Code switch { 1 => "Left Click", 2 => "Right Click", 3 => "Middle Click", 4 => "Mouse 4", 5 => "Mouse 5", _ => "Mouse ?" };
                case InputKind.XInput:
                    foreach (var (c, n) in XButtons) if (c == r.Code) return n;
                    return "Pad ?";
                case InputKind.DInput: return $"Button {r.Code + 1}";
                default: return "Not set";
            }
        }

        static string KeyName(int vk)
        {
            if (vk >= 0x30 && vk <= 0x39) return ((char)vk).ToString();
            if (vk >= 0x41 && vk <= 0x5A) return ((char)vk).ToString();
            if (vk >= 0x70 && vk <= 0x87) return "F" + (vk - 0x6F);
            if (vk >= 0x60 && vk <= 0x69) return "Num " + (vk - 0x60);
            switch (vk)
            {
                case 0x08: return "Backspace";
                case 0x09: return "Tab";
                case 0x0D: return "Enter";
                case 0x13: return "Pause";
                case 0x14: return "Caps Lock";
                case 0x1B: return "Esc";
                case 0x20: return "Space";
                case 0x21: return "Page Up";
                case 0x22: return "Page Down";
                case 0x23: return "End";
                case 0x24: return "Home";
                case 0x25: return "Left";
                case 0x26: return "Up";
                case 0x27: return "Right";
                case 0x28: return "Down";
                case 0x2C: return "Print Scr";
                case 0x2D: return "Insert";
                case 0x2E: return "Delete";
                case 0x5B: return "L-Win";
                case 0x5C: return "R-Win";
                case 0x5D: return "Menu";
                case 0x6A: return "Num *";
                case 0x6B: return "Num +";
                case 0x6D: return "Num -";
                case 0x6E: return "Num .";
                case 0x6F: return "Num /";
                case 0x90: return "Num Lock";
                case 0x91: return "Scroll Lock";
                case 0xA0: return "L-Shift";
                case 0xA1: return "R-Shift";
                case 0xA2: return "L-Ctrl";
                case 0xA3: return "R-Ctrl";
                case 0xA4: return "L-Alt";
                case 0xA5: return "R-Alt";
            }
            uint sc = Native.MapVirtualKey((uint)vk, 4);
            if (sc != 0)
            {
                int lp = (int)((sc & 0xFF) << 16);
                if ((sc & 0xFF00) == 0xE000) lp |= 1 << 24;
                var sb = new StringBuilder(64);
                if (Native.GetKeyNameText(lp, sb, sb.Capacity) > 0) return sb.ToString();
            }
            return $"Key 0x{vk:X2}";
        }
    }
}
