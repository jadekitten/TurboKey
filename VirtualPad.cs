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
using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Targets;
using Nefarius.ViGEm.Client.Targets.Xbox360;

namespace TurboKey
{
    /// <summary>A virtual Xbox 360 pad via ViGEmBus. TurboKey mirrors the real pad into it with turbo applied.</summary>
    sealed class VirtualPad : IDisposable
    {
        ViGEmClient _client;
        IXbox360Controller _pad;
        public string Error { get; private set; }

        public bool Start()
        {
            try
            {
                _client = new ViGEmClient();
                _pad = _client.CreateXbox360Controller();
                _pad.AutoSubmitReport = false;
                _pad.Connect();
                return true;
            }
            catch (Exception ex)
            {
                Error = ex.GetType().Name.Contains("BusNotFound") ? "ViGEmBus driver not installed" : ex.Message;
                Dispose();
                return false;
            }
        }

        public int UserIndex
        {
            get { try { return _pad?.UserIndex ?? -1; } catch { return -1; } }
        }

        public void Submit(Native.XINPUT_GAMEPAD g)
        {
            _pad.SetButtonsFull(g.wButtons);
            _pad.SetSliderValue(Xbox360Slider.LeftTrigger, g.bLeftTrigger);
            _pad.SetSliderValue(Xbox360Slider.RightTrigger, g.bRightTrigger);
            _pad.SetAxisValue(Xbox360Axis.LeftThumbX, g.sThumbLX);
            _pad.SetAxisValue(Xbox360Axis.LeftThumbY, g.sThumbLY);
            _pad.SetAxisValue(Xbox360Axis.RightThumbX, g.sThumbRX);
            _pad.SetAxisValue(Xbox360Axis.RightThumbY, g.sThumbRY);
            _pad.SubmitReport();
        }

        public void Dispose()
        {
            try { _pad?.Disconnect(); } catch { }
            try { _client?.Dispose(); } catch { }
            _pad = null; _client = null;
        }
    }
}
