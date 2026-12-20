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
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using static TurboKey.Native;

namespace TurboKey
{
    /// <summary>Immutable copy of a profile handed to the engine thread.</summary>
    public sealed class ProfileSnapshot
    {
        public string Name;
        public string Process;       // null = global
        public bool Enabled;
        public bool IncludeGlobal;
        public TurboBinding[] Bindings;
    }

    public sealed class EngineStatus
    {
        public string Foreground = "";
        public bool SelfFocused;
        public string ProfileName;
        public int Armed;
        public int XInputPads;
        public int DInputPads;
        public string VirtualPad = "Off";
    }

    /// <summary>Per-binding runtime state.</summary>
    sealed class Runtime
    {
        public TurboBinding B;
        public volatile bool Held, Toggled, PhysDown;
        public bool InScope, WasActive, OutDown, CtrlPrev;
        public volatile bool Live;
        public InputRef OutRef;
        public long PhaseStart;
    }

    /// <summary>
    /// The turbo engine. Low-level keyboard/mouse hooks run on their own message-loop thread so the UI can never
    /// stall them; a 1 ms engine thread polls controllers, tracks the foreground app and emits pulses with SendInput
    /// (hardware scan codes, so DirectInput/raw-input games in exclusive fullscreen see them too).
    /// </summary>
    public sealed class TurboEngine : IDisposable
    {
        public static readonly IntPtr Signature = new IntPtr(0x54524B59); // "TRKY" marks our own injected events

        volatile ProfileSnapshot[] _profiles = Array.Empty<ProfileSnapshot>();
        volatile Runtime[] _active = Array.Empty<Runtime>();
        readonly Dictionary<Guid, Runtime> _runtimes = new Dictionary<Guid, Runtime>(); // engine thread only
        volatile bool _rebuild = true;

        volatile bool _enabled = true;
        public event Action<bool> EnabledChanged;
        public bool Enabled
        {
            get => _enabled;
            set { if (_enabled == value) return; _enabled = value; EnabledChanged?.Invoke(value); }
        }

        volatile InputRef _master;
        public InputRef MasterHotkey { get => _master; set => _master = value; }
        bool _masterDown;

        volatile Action<InputRef> _capture;
        int _swallowKeyUp, _swallowMouseUp;

        Thread _hookThread, _engineThread;
        uint _hookThreadId;
        IntPtr _kbHook, _msHook;
        HookProc _kbProc, _msProc; // keep delegates alive
        volatile bool _running;
        readonly ManualResetEventSlim _hookReady = new ManualResetEventSlim();

        uint _fgPid;
        string _fgName = "";
        readonly uint _selfPid = (uint)Environment.ProcessId;
        readonly Dictionary<uint, string> _pidNames = new Dictionary<uint, string>();
        string _profileName;

        // controllers
        readonly XINPUT_STATE[] _xs = new XINPUT_STATE[4];
        readonly bool[] _xConnected = new bool[4];
        readonly bool[] _joyConnected = new bool[16];
        readonly bool[] _joyIsXbox = new bool[16];
        readonly uint[] _joyButtons = new uint[16];
        HashSet<uint> _xinputHidIds = new HashSet<uint>();
        long _nextXProbe, _nextJoyProbe;
        int _xAll, _xPrev;
        uint _dAll, _dPrev;
        int _xPads, _dPads;

        // virtual pad
        volatile bool _wantVpad;
        public bool VirtualPadEnabled { get => _wantVpad; set => _wantVpad = value; }
        VirtualPad _vpad;
        long _vpadRetry;
        string _vpadStatus = "Off";
        int _vpadMaskControlled, _vpadMaskPressed;
        XINPUT_GAMEPAD _lastReport; bool _haveReport;

        volatile EngineStatus _status = new EngineStatus();
        public EngineStatus Status => _status;
        volatile HashSet<Guid> _live = new HashSet<Guid>();
        public HashSet<Guid> LiveIds => _live;

        public void Start()
        {
            _running = true;
            _hookThread = new Thread(HookLoop) { IsBackground = true, Name = "TurboKey hooks", Priority = ThreadPriority.Highest };
            _hookThread.Start();
            _hookReady.Wait(3000);
            _engineThread = new Thread(EngineLoop) { IsBackground = true, Name = "TurboKey engine", Priority = ThreadPriority.AboveNormal };
            _engineThread.Start();
        }

        public void SetProfiles(ProfileSnapshot[] profiles) { _profiles = profiles; _rebuild = true; }

        /// <summary>Next physical input (key, mouse button other than left click, or controller button) is reported to the callback (null = cancelled).</summary>
        public void BeginCapture(Action<InputRef> callback) => _capture = callback;
        public void CancelCapture() { var c = _capture; _capture = null; if (c != null) Report(c, null); }

        static void Report(Action<InputRef> cb, InputRef r) => ThreadPool.QueueUserWorkItem(_ => cb(r));

        // ================= Hooks =================

        void HookLoop()
        {
            _hookThreadId = GetCurrentThreadId();
            _kbProc = KeyboardProc;
            _msProc = MouseProc;
            IntPtr mod = GetModuleHandle(null);
            _kbHook = SetWindowsHookEx(WH_KEYBOARD_LL, _kbProc, mod, 0);
            _msHook = SetWindowsHookEx(WH_MOUSE_LL, _msProc, mod, 0);
            _hookReady.Set();
            while (GetMessage(out _, IntPtr.Zero, 0, 0) > 0) { }
            if (_kbHook != IntPtr.Zero) UnhookWindowsHookEx(_kbHook);
            if (_msHook != IntPtr.Zero) UnhookWindowsHookEx(_msHook);
        }

        IntPtr KeyboardProc(int nCode, IntPtr w, IntPtr l)
        {
            if (nCode >= 0)
            {
                var k = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(l);
                if (k.dwExtraInfo != Signature)
                {
                    int msg = (int)w;
                    bool down = msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN;
                    bool up = msg == WM_KEYUP || msg == WM_SYSKEYUP;
                    if (HandleInput(InputKind.Key, (int)k.vkCode, down, up)) return (IntPtr)1;
                }
            }
            return CallNextHookEx(IntPtr.Zero, nCode, w, l);
        }

        IntPtr MouseProc(int nCode, IntPtr w, IntPtr l)
        {
            if (nCode >= 0)
            {
                int msg = (int)w;
                if (msg != WM_MOUSEMOVE && msg != WM_MOUSEWHEEL && msg != WM_MOUSEHWHEEL)
                {
                    var m = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(l);
                    if (m.dwExtraInfo != Signature)
                    {
                        int btn = 0; bool down = false;
                        switch (msg)
                        {
                            case WM_LBUTTONDOWN: btn = 1; down = true; break;
                            case WM_LBUTTONUP: btn = 1; break;
                            case WM_RBUTTONDOWN: btn = 2; down = true; break;
                            case WM_RBUTTONUP: btn = 2; break;
                            case WM_MBUTTONDOWN: btn = 3; down = true; break;
                            case WM_MBUTTONUP: btn = 3; break;
                            case WM_XBUTTONDOWN: btn = ((m.mouseData >> 16) & 0xFFFF) == 1 ? 4 : 5; down = true; break;
                            case WM_XBUTTONUP: btn = ((m.mouseData >> 16) & 0xFFFF) == 1 ? 4 : 5; break;
                        }
                        if (btn != 0 && HandleInput(InputKind.Mouse, btn, down, !down)) return (IntPtr)1;
                    }
                }
            }
            return CallNextHookEx(IntPtr.Zero, nCode, w, l);
        }

        /// <summary>Runs on the hook thread. Returns true to swallow the event.</summary>
        bool HandleInput(InputKind kind, int code, bool down, bool up)
        {
            var cap = _capture;
            if (cap != null && down)
            {
                _capture = null;
                if (kind == InputKind.Mouse && code == 1) { Report(cap, null); return false; } // a left click cancels
                if (kind == InputKind.Key && code == 0x1B) Report(cap, null);                 // Esc cancels
                else Report(cap, new InputRef(kind, code));
                if (kind == InputKind.Key) _swallowKeyUp = code; else _swallowMouseUp = code;
                return true;
            }
            if (up)
            {
                if (kind == InputKind.Key && _swallowKeyUp == code) { _swallowKeyUp = 0; return true; }
                if (kind == InputKind.Mouse && _swallowMouseUp == code) { _swallowMouseUp = 0; return true; }
            }

            var mh = _master;
            if (mh != null && mh.Kind == kind && mh.Code == code)
            {
                if (down && !_masterDown) { _masterDown = true; Enabled = !Enabled; }
                if (up) _masterDown = false;
                return true;
            }

            if (!_enabled) return false;
            bool handled = false;
            foreach (var rt in _active)
            {
                var b = rt.B;
                var s = b.Source;
                if (s.Kind != kind || s.Code != code || !b.Enabled) continue;
                handled = true;
                if (down)
                {
                    if (b.Mode == TurboMode.Hold) rt.Held = true;
                    else if (!rt.PhysDown) rt.Toggled = !rt.Toggled;
                    rt.PhysDown = true;
                }
                else if (up) { rt.Held = false; rt.PhysDown = false; }
            }
            return handled;
        }

        // ================= Engine thread =================

        void EngineLoop()
        {
            timeBeginPeriod(1);
            long f = Stopwatch.Frequency;
            long nextFg = 0, nextPoll = 0, nextStatus = 0, nextLive = 0;
            try
            {
                while (_running)
                {
                    long now = Stopwatch.GetTimestamp();
                    if (now >= nextFg) { UpdateForeground(); nextFg = now + f / 10; }
                    if (_rebuild) Rebuild();
                    if (now >= nextPoll) { PollControllers(now); nextPoll = now + f / 500; }
                    Tick(now);
                    UpdateVirtualPad(now);
                    if (now >= nextLive) { PublishLive(); nextLive = now + f / 30; }
                    if (now >= nextStatus) { PublishStatus(); nextStatus = now + f / 4; }
                    Thread.Sleep(1);
                }
            }
            finally
            {
                foreach (var rt in _runtimes.Values) if (rt.OutDown) { Emit(rt.OutRef, false); rt.OutDown = false; }
                try { _vpad?.Dispose(); } catch { }
                timeEndPeriod(1);
            }
        }

        void UpdateForeground()
        {
            GetWindowThreadProcessId(GetForegroundWindow(), out uint pid);
            if (pid == _fgPid) return;
            _fgPid = pid;
            if (!_pidNames.TryGetValue(pid, out var name))
            {
                if (_pidNames.Count > 512) _pidNames.Clear();
                name = Native.ProcessName(pid) ?? "";
                _pidNames[pid] = name;
            }
            _fgName = name;
            _rebuild = true;
        }

        void Rebuild()
        {
            _rebuild = false;
            var profiles = _profiles;
            var list = new List<Runtime>();
            _profileName = null;

            if (_fgPid != _selfPid) // nothing fires while TurboKey itself is focused, so you can edit safely
            {
                var glob = profiles.FirstOrDefault(p => p.Process == null);
                var app = profiles.FirstOrDefault(p => p.Process != null && p.Enabled &&
                                                       string.Equals(p.Process, _fgName, StringComparison.OrdinalIgnoreCase));
                IEnumerable<TurboBinding> binds = Enumerable.Empty<TurboBinding>();
                if (app != null)
                {
                    binds = app.Bindings; _profileName = app.Name;
                    if (app.IncludeGlobal && glob != null && glob.Enabled) binds = binds.Concat(glob.Bindings);
                }
                else if (glob != null && glob.Enabled) { binds = glob.Bindings; _profileName = glob.Name; }

                foreach (var b in binds)
                {
                    if (!_runtimes.TryGetValue(b.Id, out var rt)) _runtimes[b.Id] = rt = new Runtime();
                    rt.B = b;
                    list.Add(rt);
                }
            }

            var inScope = new HashSet<Runtime>(list);
            foreach (var rt in _runtimes.Values)
            {
                bool now = inScope.Contains(rt);
                if (rt.InScope && !now) { rt.Held = false; rt.PhysDown = false; rt.CtrlPrev = false; }
                rt.InScope = now;
            }

            var alive = new HashSet<Guid>(profiles.SelectMany(p => p.Bindings).Select(b => b.Id));
            foreach (var id in _runtimes.Keys.Where(id => !alive.Contains(id)).ToList())
            {
                var rt = _runtimes[id];
                if (rt.OutDown) Emit(rt.OutRef, false);
                _runtimes.Remove(id);
            }
            _active = list.ToArray();
        }

        void PollControllers(long now)
        {
            long f = Stopwatch.Frequency;
            int virt = _vpad?.UserIndex ?? -1;
            bool probeX = now >= _nextXProbe;
            if (probeX) _nextXProbe = now + f; // re-check empty XInput slots once a second

            int xAll = 0, xPads = 0;
            for (uint i = 0; i < 4; i++)
            {
                if (!_xConnected[i] && !probeX) continue;
                _xConnected[i] = XInputGetState(i, out _xs[i]) == 0;
                if (!_xConnected[i] || i == virt) continue;
                xPads++;
                var g = _xs[i].Gamepad;
                xAll |= g.wButtons;
                if (g.bLeftTrigger > 40) xAll |= 0x10000;
                if (g.bRightTrigger > 40) xAll |= 0x20000;
            }

            bool probeJ = now >= _nextJoyProbe;
            if (probeJ) _nextJoyProbe = now + f * 3;
            uint dAll = 0; int dPads = 0;
            var ji = new JOYINFOEX { dwSize = (uint)Marshal.SizeOf<JOYINFOEX>(), dwFlags = JOY_RETURNBUTTONS };
            for (uint j = 0; j < 16; j++)
            {
                if (!_joyConnected[j] && !probeJ) continue;
                bool was = _joyConnected[j];
                _joyConnected[j] = joyGetPosEx(j, ref ji) == 0;
                if (!_joyConnected[j]) continue;
                if (!was)
                {
                    var caps = new JOYCAPSW();
                    if (joyGetDevCapsW((UIntPtr)j, ref caps, (uint)Marshal.SizeOf<JOYCAPSW>()) != 0) _joyIsXbox[j] = false;
                    else
                    {
                        // A new device appeared: refresh the list of XInput-backed HID pads, then check this one against it.
                        try { _xinputHidIds = XInputHidIds(); } catch { }
                        _joyIsXbox[j] = IsXboxPad(caps) || _xinputHidIds.Contains(((uint)caps.wMid << 16) | caps.wPid);
                    }
                }
                if (_joyIsXbox[j]) continue; // XInput pads are read through XInput instead
                dPads++;
                _joyButtons[j] = ji.dwButtons;
                dAll |= ji.dwButtons;
            }
            _xAll = xAll; _dAll = dAll; _xPads = xPads; _dPads = dPads;

            // capture
            var cap = _capture;
            if (cap != null)
            {
                int xNew = xAll & ~_xPrev;
                uint dNew = dAll & ~_dPrev;
                if (xNew != 0) { _capture = null; Report(cap, new InputRef(InputKind.XInput, xNew & -xNew)); }
                else if (dNew != 0) { _capture = null; Report(cap, new InputRef(InputKind.DInput, BitIndex(dNew))); }
            }
            _xPrev = xAll; _dPrev = dAll;

            // controller-sourced bindings
            if (!_enabled) return;
            foreach (var rt in _active)
            {
                var s = rt.B.Source;
                bool pressed;
                if (s.Kind == InputKind.XInput) pressed = (xAll & s.Code) != 0;
                else if (s.Kind == InputKind.DInput) pressed = s.Code < 32 && (dAll & (1u << s.Code)) != 0;
                else continue;
                if (rt.B.Mode == TurboMode.Hold) rt.Held = pressed;
                else if (pressed && !rt.CtrlPrev) rt.Toggled = !rt.Toggled;
                rt.CtrlPrev = pressed;
            }
        }

        static bool IsXboxPad(JOYCAPSW c)
        {
            if (c.wMid != 0x045E) return false;
            switch (c.wPid)
            {
                case 0x028E: case 0x028F: case 0x02A1: case 0x0719: // 360 wired / wireless
                case 0x02D1: case 0x02DD: case 0x02E0: case 0x02EA: case 0x02FD: case 0x02FF: // One / One S
                case 0x0B00: case 0x0B05: case 0x0B12: case 0x0B13: case 0x0B20: case 0x0B22: // Elite 2 / Series
                    return true;
            }
            return false;
        }

        static int BitIndex(uint v) { int i = 0; while ((v & 1) == 0) { v >>= 1; i++; } return i; }

        void Tick(long now)
        {
            bool en = _enabled;
            long f = Stopwatch.Frequency;
            int controlled = 0, pressed = 0;
            foreach (var rt in _runtimes.Values)
            {
                var b = rt.B;
                if (!en) rt.Toggled = false;
                bool active = en && rt.InScope && b.Enabled && !b.Source.IsNone && (b.Mode == TurboMode.Hold ? rt.Held : rt.Toggled);
                if (active && !rt.WasActive) rt.PhaseStart = now;

                bool want = false;
                if (active)
                {
                    double period = f / b.Rate;
                    double pos = (now - rt.PhaseStart) % period;
                    want = pos < period * b.Duty / 100.0;
                }

                var outRef = b.EffectiveOutput;
                if (outRef.Kind == InputKind.XInput)
                {
                    if (rt.OutDown && rt.OutRef.Kind != InputKind.XInput) { Emit(rt.OutRef, false); rt.OutDown = false; }
                    if (active) { controlled |= outRef.Code; if (want) pressed |= outRef.Code; }
                }
                else
                {
                    if (rt.OutDown && (!want || !outRef.Equals(rt.OutRef))) { Emit(rt.OutRef, false); rt.OutDown = false; }
                    if (want && !rt.OutDown) { Emit(outRef, true); rt.OutDown = true; rt.OutRef = outRef; }
                }
                rt.WasActive = active;
                rt.Live = active;
            }
            _vpadMaskControlled = controlled;
            _vpadMaskPressed = pressed;
        }

        void UpdateVirtualPad(long now)
        {
            if (_wantVpad && _vpad == null && now >= _vpadRetry)
            {
                var vp = new VirtualPad();
                if (vp.Start()) { _vpad = vp; _vpadStatus = "Connecting…"; _haveReport = false; }
                else { _vpadStatus = "Unavailable — " + vp.Error; _vpadRetry = now + Stopwatch.Frequency * 5; }
            }
            else if (!_wantVpad && _vpad != null)
            {
                try { _vpad.Dispose(); } catch { }
                _vpad = null;
            }
            if (!_wantVpad) { _vpadStatus = "Off"; return; }
            if (_vpad == null) return;

            int idx = _vpad.UserIndex;
            if (idx < 0) return; // wait until Windows assigns the virtual pad a slot, so we never mirror it into itself
            _vpadStatus = $"Connected (player {idx + 1})";

            var g = new XINPUT_GAMEPAD();
            for (int i = 0; i < 4; i++) if (_xConnected[i] && i != idx) { g = _xs[i].Gamepad; break; }

            int c = _vpadMaskControlled, p = _vpadMaskPressed;
            g.wButtons = (ushort)((g.wButtons & ~(c & 0xFFFF)) | (p & 0xFFFF));
            if ((c & 0x10000) != 0) g.bLeftTrigger = (byte)((p & 0x10000) != 0 ? 255 : 0);
            if ((c & 0x20000) != 0) g.bRightTrigger = (byte)((p & 0x20000) != 0 ? 255 : 0);

            if (_haveReport && g.Equals(_lastReport)) return;
            try { _vpad.Submit(g); _lastReport = g; _haveReport = true; }
            catch (Exception ex) { _vpadStatus = "Error — " + ex.Message; try { _vpad.Dispose(); } catch { } _vpad = null; _vpadRetry = now + Stopwatch.Frequency * 5; }
        }

        void PublishLive()
        {
            var set = new HashSet<Guid>();
            foreach (var kv in _runtimes) if (kv.Value.Live) set.Add(kv.Key);
            _live = set;
        }

        void PublishStatus()
        {
            _status = new EngineStatus
            {
                Foreground = _fgName,
                SelfFocused = _fgPid == _selfPid,
                ProfileName = _profileName,
                Armed = _active.Count(r => r.B.Enabled && !r.B.Source.IsNone),
                XInputPads = _xPads,
                DInputPads = _dPads,
                VirtualPad = _vpadStatus,
            };
        }

        // ================= Output =================

        static readonly int InputSize = Marshal.SizeOf<INPUT>();

        static void Emit(InputRef r, bool down)
        {
            if (r == null) return;
            if (r.Kind == InputKind.Key) SendKey(r.Code, down);
            else if (r.Kind == InputKind.Mouse) SendMouse(r.Code, down);
        }

        static void SendKey(int vk, bool down)
        {
            var inp = new INPUT { type = INPUT_KEYBOARD };
            inp.U.ki.wVk = (ushort)vk;
            inp.U.ki.dwExtraInfo = Signature;
            uint flags = down ? 0 : KEYEVENTF_KEYUP;
            uint sc = MapVirtualKey((uint)vk, 4 /* MAPVK_VK_TO_VSC_EX */);
            if (sc != 0 && vk != 0x13)
            {
                inp.U.ki.wScan = (ushort)(sc & 0xFF);
                flags |= KEYEVENTF_SCANCODE;
                if ((sc & 0xFF00) == 0xE000 || (sc & 0xFF00) == 0xE100) flags |= KEYEVENTF_EXTENDEDKEY;
            }
            inp.U.ki.dwFlags = flags;
            SendInput(1, new[] { inp }, InputSize);
        }

        static void SendMouse(int btn, bool down)
        {
            var inp = new INPUT { type = INPUT_MOUSE };
            inp.U.mi.dwExtraInfo = Signature;
            switch (btn)
            {
                case 1: inp.U.mi.dwFlags = down ? MOUSEEVENTF_LEFTDOWN : MOUSEEVENTF_LEFTUP; break;
                case 2: inp.U.mi.dwFlags = down ? MOUSEEVENTF_RIGHTDOWN : MOUSEEVENTF_RIGHTUP; break;
                case 3: inp.U.mi.dwFlags = down ? MOUSEEVENTF_MIDDLEDOWN : MOUSEEVENTF_MIDDLEUP; break;
                case 4: case 5:
                    inp.U.mi.dwFlags = down ? MOUSEEVENTF_XDOWN : MOUSEEVENTF_XUP;
                    inp.U.mi.mouseData = (uint)(btn == 4 ? 1 : 2);
                    break;
                default: return;
            }
            SendInput(1, new[] { inp }, InputSize);
        }

        public void Dispose()
        {
            if (!_running) return;
            _running = false;
            _engineThread?.Join(1000);
            if (_hookThreadId != 0) PostThreadMessage(_hookThreadId, WM_QUIT, IntPtr.Zero, IntPtr.Zero);
            _hookThread?.Join(1000);
        }
    }
}
