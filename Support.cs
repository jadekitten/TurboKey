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
using GraphicsPath = System.Drawing.Drawing2D.GraphicsPath;
using SmoothingMode = System.Drawing.Drawing2D.SmoothingMode;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace TurboKey
{
    public static class Links
    {
        /// <summary>Optional tip jar for people who want to thank the author. Opened only when the user clicks.</summary>
        public const string Donate = "https://ko-fi.com/saradrew847";
        public const string Repo = "https://github.com/jadekitten/TurboKey";
        public const string Website = "https://able-ware.com";
        public const string SupportEmail = "support@able-ware.com";

        public static void Open(string url)
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
        }
    }

    public static class SettingsStore
    {
        public static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TurboKey");
        public static string FilePath => Path.Combine(Folder, "settings.json");

        static readonly JsonSerializerOptions Opts = new JsonSerializerOptions
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() },
        };

        public static AppSettings Load()
        {
            AppSettings s = null;
            try { if (File.Exists(FilePath)) s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), Opts); }
            catch { /* corrupt file: start fresh */ }
            s ??= new AppSettings();
            s.Profiles ??= new System.Collections.ObjectModel.ObservableCollection<AppProfile>();
            var glob = s.Profiles.FirstOrDefault(p => p.IsGlobal);
            if (glob == null) s.Profiles.Insert(0, new AppProfile { Name = "Global" });
            else if (s.Profiles.IndexOf(glob) != 0) s.Profiles.Move(s.Profiles.IndexOf(glob), 0);
            s.MasterHotkey ??= new InputRef(InputKind.Key, 0x13);
            s.InstalledDrivers ??= new System.Collections.Generic.List<string>();
            return s;
        }

        /// <summary>Set while uninstalling: nothing may write settings.json again (it would recreate the folder).</summary>
        public static bool Frozen { get; set; }

        public static void Save(AppSettings s)
        {
            if (Frozen) return;
            try
            {
                Directory.CreateDirectory(Folder);
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(s, Opts));
                File.Move(tmp, FilePath, true);
            }
            catch { }
        }
    }

    public static class Theme
    {
        public static bool IsDark { get; private set; } = true;

        public static bool SystemIsDark()
        {
            try
            {
                using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
                return k?.GetValue("AppsUseLightTheme") is int v ? v == 0 : true;
            }
            catch { return true; }
        }

        public static void Apply(string mode)
        {
            bool dark = mode == "Light" ? false : mode == "System" ? SystemIsDark() : true;
            IsDark = dark;
            var r = Application.Current.Resources;
            void C(string key, string hex)
            {
                var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
                b.Freeze();
                r[key] = b;
            }
            if (dark)
            {
                C("Bg", "#0E1014"); C("Surface", "#15181E"); C("Surface2", "#1C2028"); C("Surface3", "#262B35");
                C("Border", "#272C37"); C("Text", "#ECEEF3"); C("SubText", "#8B93A7"); C("Faint", "#5A6275");
                C("Accent", "#7C5CFF"); C("AccentHover", "#9277FF"); C("AccentSoft", "#267C5CFF");
                C("Success", "#2BD98F"); C("SuccessSoft", "#1F2BD98F"); C("Danger", "#FF5C7A"); C("DangerSoft", "#22FF5C7A");
                C("Warning", "#FFB547"); C("ScrollThumb", "#3A4150");
            }
            else
            {
                C("Bg", "#F3F4F8"); C("Surface", "#FFFFFF"); C("Surface2", "#F0F1F5"); C("Surface3", "#E3E6EC");
                C("Border", "#DDE0E7"); C("Text", "#151922"); C("SubText", "#5D6578"); C("Faint", "#9AA1B2");
                C("Accent", "#6A4BFF"); C("AccentHover", "#5A3BF0"); C("AccentSoft", "#1A6A4BFF");
                C("Success", "#12A86B"); C("SuccessSoft", "#1A12A86B"); C("Danger", "#E5395A"); C("DangerSoft", "#18E5395A");
                C("Warning", "#C77A00"); C("ScrollThumb", "#C5CAD5");
            }
            var grad = new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#9B6BFF"),
                                               (Color)ColorConverter.ConvertFromString("#4F7BFF"), 45);
            grad.Freeze();
            r["AccentGradient"] = grad;
        }
    }

    public static class IconHelper
    {
        static readonly Dictionary<string, ImageSource> Cache = new Dictionary<string, ImageSource>(StringComparer.OrdinalIgnoreCase);

        public static ImageSource ForExe(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (Cache.TryGetValue(path, out var img)) return img;
            try
            {
                if (File.Exists(path))
                {
                    using var ico = System.Drawing.Icon.ExtractAssociatedIcon(path);
                    if (ico != null)
                    {
                        img = Imaging.CreateBitmapSourceFromHIcon(ico.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                        img.Freeze();
                    }
                }
            }
            catch { img = null; }
            Cache[path] = img;
            return img;
        }

        /// <summary>Draws the lightning-bolt app icon (violet when turbo is on, grey when off).</summary>
        public static System.Drawing.Icon MakeIcon(bool on, int size = 32)
        {
            using var bmp = new System.Drawing.Bitmap(size, size);
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(System.Drawing.Color.Transparent);
                float s = size / 32f;
                var c1 = on ? System.Drawing.Color.FromArgb(155, 107, 255) : System.Drawing.Color.FromArgb(120, 124, 136);
                var c2 = on ? System.Drawing.Color.FromArgb(79, 123, 255) : System.Drawing.Color.FromArgb(78, 82, 94);
                using var path = new GraphicsPath();
                float r = 9 * s, x = 1 * s, y = 1 * s, w = 30 * s, h = 30 * s;
                path.AddArc(x, y, r, r, 180, 90); path.AddArc(x + w - r, y, r, r, 270, 90);
                path.AddArc(x + w - r, y + h - r, r, r, 0, 90); path.AddArc(x, y + h - r, r, r, 90, 90);
                path.CloseFigure();
                using var br = new System.Drawing.Drawing2D.LinearGradientBrush(new System.Drawing.RectangleF(0, 0, size, size), c1, c2, 45f);
                g.FillPath(br, path);
                var bolt = new[] { new System.Drawing.PointF(18.5f, 4), new System.Drawing.PointF(8, 18), new System.Drawing.PointF(15, 18),
                                   new System.Drawing.PointF(13, 28), new System.Drawing.PointF(24, 13.5f), new System.Drawing.PointF(17, 13.5f),
                                   new System.Drawing.PointF(19.5f, 4) }
                           .Select(p => new System.Drawing.PointF(p.X * s, p.Y * s)).ToArray();
                g.FillPolygon(System.Drawing.Brushes.White, bolt);
            }
            IntPtr hIcon = bmp.GetHicon();
            var icon = (System.Drawing.Icon)System.Drawing.Icon.FromHandle(hIcon).Clone();
            Native.DestroyIcon(hIcon);
            return icon;
        }

        public static ImageSource ToImageSource(System.Drawing.Icon icon)
        {
            var src = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            src.Freeze();
            return src;
        }
    }

    // ---------------- Converters ----------------

    public sealed class BoolVis : IValueConverter
    {
        public bool Invert { get; set; }
        public object Convert(object v, Type t, object p, CultureInfo c) => ((v is bool b && b) ^ Invert) ? Visibility.Visible : Visibility.Collapsed;
        public object ConvertBack(object v, Type t, object p, CultureInfo c) => throw new NotSupportedException();
    }

    /// <summary>Visible when the value is non-null / non-empty (or the reverse with Invert).</summary>
    public sealed class HasValueVis : IValueConverter
    {
        public bool Invert { get; set; }
        public object Convert(object v, Type t, object p, CultureInfo c)
        {
            bool has = v != null && !(v is string s && s.Length == 0) && !(v is int i && i == 0);
            return (has ^ Invert) ? Visibility.Visible : Visibility.Collapsed;
        }
        public object ConvertBack(object v, Type t, object p, CultureInfo c) => throw new NotSupportedException();
    }

    /// <summary>For radio-button groups bound to an enum or string.</summary>
    public sealed class EqualsConverter : IValueConverter
    {
        public object Convert(object v, Type t, object p, CultureInfo c) => string.Equals(v?.ToString(), p?.ToString());
        public object ConvertBack(object v, Type t, object p, CultureInfo c)
        {
            if (!(v is bool b) || !b) return Binding.DoNothing;
            return t.IsEnum ? Enum.Parse(t, p.ToString()) : p;
        }
    }

    public sealed class InvertBool : IValueConverter
    {
        public object Convert(object v, Type t, object p, CultureInfo c) => !(v is bool b && b);
        public object ConvertBack(object v, Type t, object p, CultureInfo c) => !(v is bool b && b);
    }
}
