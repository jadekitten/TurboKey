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
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Text.RegularExpressions;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace TurboKey
{
    public partial class MainWindow : Window
    {
        readonly MainViewModel _vm;
        readonly DispatcherTimer _timer;
        TurboBinding _capturing;

        /// <summary>Install button on an optional driver: confirm first, then let winget do the download/install.</summary>
        async void InstallDriver_Click(object sender, RoutedEventArgs e)
        {
            if (!((sender as FrameworkElement)?.DataContext is DriverItem d) || !d.CanInstall) return;
            if (MessageBox.Show(this, d.ConfirmText, "TurboKey — install " + d.Name, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No)
                != MessageBoxResult.Yes) return;
            var (ok, message) = await d.InstallAsync();
            _vm.DriverInstalled(d, ok);
            MessageBox.Show(this, message, "TurboKey — " + d.Name, MessageBoxButton.OK, ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
        }

        public MainWindow(MainViewModel vm)
        {
            InitializeComponent();
            DataContext = _vm = vm;
            using (var ico = IconHelper.MakeIcon(true, 64)) Icon = IconHelper.ToImageSource(ico);

            _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(60) };
            _timer.Tick += (s, e) => _vm.Tick();
            _timer.Start();

            StateChanged += (s, e) =>
            {
                // WindowChrome windows overhang the screen when maximized; pad them back in.
                Root.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
                MaxBtn.Content = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
            };
            SourceInitialized += (s, e) =>
            {
                int on = 1;
                Native.DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, 20, ref on, 4);
            };

        }

        App App => (App)Application.Current;

        // ---------------- window chrome ----------------

        void Min_Click(object s, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        void Max_Click(object s, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        void Close_Click(object s, RoutedEventArgs e) => Close();

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!App.ExitRequested)
            {
                e.Cancel = true;
                CancelCapture();
                if (_vm.CloseToTray) Hide();
                else Dispatcher.BeginInvoke(new Action(App.ExitApp));
                return;
            }
            base.OnClosing(e);
        }

        void Theme_Click(object s, RoutedEventArgs e) => _vm.Theme = Theme.IsDark ? "Light" : "Dark";
        void Settings_Click(object s, RoutedEventArgs e) => _vm.ShowSettings = !_vm.ShowSettings;
        void Back_Click(object s, RoutedEventArgs e) { _vm.ShowSettings = false; _vm.ShowHelp = false; }
        void Help_Click(object s, RoutedEventArgs e) => OpenHelp(null);

        // ---------------- help ----------------

        bool _helpReady;

        /// <summary>Opens the Help page, optionally at a topic id from <see cref="HelpContent"/>.</summary>
        public void OpenHelp(string topicId)
        {
            if (!_helpReady)
            {
                _helpReady = true;
                var v = typeof(MainWindow).Assembly.GetName().Version;
                HelpVersion.Text = $"TurboKey {v.Major}.{v.Minor}.{v.Build}, an Able-Ware product by Sara Drew (jadekitten) · Free software under the GPL-3.0, with no warranty (see About & license) · Hover over anything in TurboKey for a tooltip that explains it. Press F1 to come back here.";
                HelpTopics.ItemsSource = HelpContent.Topics;
            }
            _vm.ShowHelp = true;
            var t = HelpContent.Topics.FirstOrDefault(x => x.Id == topicId);
            if (t != null) { HelpSearch.Text = ""; HelpTopics.SelectedItem = t; }
            else if (HelpTopics.SelectedItem == null) HelpTopics.SelectedIndex = 0;
        }

        void HelpSearch_TextChanged(object s, TextChangedEventArgs e)
        {
            string q = HelpSearch.Text.Trim();
            var keep = HelpTopics.SelectedItem as HelpTopic;
            var list = q.Length == 0 ? HelpContent.Topics : HelpContent.Topics.Where(t =>
                t.Title.Contains(q, StringComparison.OrdinalIgnoreCase) || t.Body.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
            HelpTopics.ItemsSource = list;
            HelpNoMatch.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            HelpTopics.SelectedItem = keep != null && list.Contains(keep) ? keep : list.FirstOrDefault();
            if (list.Count == 0) HelpBody.Children.Clear();
        }

        void HelpTopics_SelectionChanged(object s, SelectionChangedEventArgs e)
        {
            if (HelpTopics.SelectedItem is HelpTopic t) { RenderHelp(t); HelpScroll.ScrollToTop(); }
        }

        void RenderHelp(HelpTopic t)
        {
            HelpBody.Children.Clear();
            HelpBody.Children.Add(Text(t.Title, 21, FontWeights.SemiBold, new Thickness(0, 0, 0, 12)));
            foreach (var raw in t.Body.Split('\n'))
            {
                string l = raw.Trim();
                if (l.Length == 0) continue;
                if (l.StartsWith("## ")) HelpBody.Children.Add(Text(l.Substring(3), 15.5, FontWeights.SemiBold, new Thickness(0, 16, 0, 6)));
                else if (l.StartsWith("- ")) HelpBody.Children.Add(ListRow("•", l.Substring(2), false));
                else if (Regex.Match(l, @"^(\d+)\.\s+(.*)$") is var m && m.Success) HelpBody.Children.Add(ListRow(m.Groups[1].Value, m.Groups[2].Value, true));
                else if (l.StartsWith("$ ")) HelpBody.Children.Add(CodeBox(l.Substring(2)));
                else if (l.StartsWith("! ")) HelpBody.Children.Add(TipBox(l.Substring(2)));
                else if (l == "@license") HelpBody.Children.Add(LicenseBox());
                else if (l == "@donate") HelpBody.Children.Add(DonateButton());
                else if (l == "@brand") HelpBody.Children.Add(BrandLogo());
                else if (l == "@website") HelpBody.Children.Add(WebsiteButton());
                else if (l == "@email") HelpBody.Children.Add(EmailButton());
                else { var p = Rich(l); p.Margin = new Thickness(0, 0, 0, 10); HelpBody.Children.Add(p); }
            }
        }

        static TextBlock Text(string s, double size, FontWeight w, Thickness margin)
        {
            var tb = new TextBlock { Text = s, FontSize = size, FontWeight = w, Margin = margin, TextWrapping = TextWrapping.Wrap };
            tb.SetResourceReference(TextBlock.ForegroundProperty, "Text");
            return tb;
        }

        /// <summary>Paragraph text with **bold** and `code` spans.</summary>
        static TextBlock Rich(string s)
        {
            var tb = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 13.5, LineHeight = 21 };
            tb.SetResourceReference(TextBlock.ForegroundProperty, "Text");
            foreach (var part in Regex.Split(s, @"(\*\*.+?\*\*|`.+?`)"))
            {
                if (part.Length == 0) continue;
                if (part.StartsWith("**") && part.EndsWith("**") && part.Length > 4)
                    tb.Inlines.Add(new Run(part.Substring(2, part.Length - 4)) { FontWeight = FontWeights.SemiBold });
                else if (part.StartsWith("`") && part.EndsWith("`") && part.Length > 2)
                {
                    var r = new Run(part.Substring(1, part.Length - 2)) { FontFamily = new FontFamily("Cascadia Mono, Consolas") };
                    r.SetResourceReference(TextElement.BackgroundProperty, "Surface3");
                    tb.Inlines.Add(r);
                }
                else tb.Inlines.Add(new Run(part));
            }
            return tb;
        }

        static FrameworkElement ListRow(string marker, string text, bool numbered)
        {
            var g = new Grid { Margin = new Thickness(4, 0, 0, 7) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(numbered ? 30 : 18) });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            FrameworkElement mk;
            if (numbered)
            {
                var b = new Border { Width = 20, Height = 20, CornerRadius = new CornerRadius(10), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 1, 0, 0) };
                b.SetResourceReference(Border.BackgroundProperty, "AccentSoft");
                var n = new TextBlock { Text = marker, FontSize = 11, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                n.SetResourceReference(TextBlock.ForegroundProperty, "Accent");
                b.Child = n; mk = b;
            }
            else
            {
                var d = new TextBlock { Text = marker, FontSize = 14, FontWeight = FontWeights.Bold };
                d.SetResourceReference(TextBlock.ForegroundProperty, "Accent");
                mk = d;
            }
            var body = Rich(text);
            Grid.SetColumn(body, 1);
            g.Children.Add(mk); g.Children.Add(body);
            return g;
        }

        static FrameworkElement CodeBox(string code)
        {
            var border = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 4, 4, 4), Margin = new Thickness(0, 2, 0, 10) };
            border.SetResourceReference(Border.BackgroundProperty, "Surface2");
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var tb = new TextBox
            {
                Text = code, IsReadOnly = true, BorderThickness = new Thickness(0), Background = Brushes.Transparent, Padding = new Thickness(0, 6, 0, 6),
                FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 12.5, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center,
            };
            var copy = new Button { Content = "\uE8C8", ToolTip = "Copy to clipboard", Margin = new Thickness(6, 0, 0, 0) };
            copy.SetResourceReference(StyleProperty, "IconButton");
            copy.Click += (s, e) => { try { Clipboard.SetText(code); copy.Content = "\uE73E"; copy.ToolTip = "Copied"; } catch { } };
            Grid.SetColumn(copy, 1);
            g.Children.Add(tb); g.Children.Add(copy);
            border.Child = g;
            return border;
        }

        /// <summary>The Able-Ware logo, in the variant that suits the current theme.</summary>
        static FrameworkElement BrandLogo()
        {
            string file = Theme.IsDark ? "able-ware-logo-dark-128.png" : "able-ware-logo-128.png";
            var img = new Image
            {
                Source = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Assets/" + file)),
                Height = 64, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 2, 0, 12),
                ToolTip = "Able-Ware: accessible software by Sara Drew",
            };
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
            System.Windows.Automation.AutomationProperties.SetName(img, "Able-Ware logo");
            return img;
        }

        static FrameworkElement EmailButton()
        {
            var v = typeof(MainWindow).Assembly.GetName().Version;
            var btn = new Button { Content = "Email " + Links.SupportEmail, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 2, 0, 10),
                                   Padding = new Thickness(14, 8, 14, 8), ToolTip = "Starts a new email to Able-Ware support in your email app." };
            btn.SetResourceReference(StyleProperty, "BtnBase");
            btn.Click += (s, e) => Links.Open($"mailto:{Links.SupportEmail}?subject=TurboKey%20{v.Major}.{v.Minor}.{v.Build}");
            return btn;
        }

        static FrameworkElement WebsiteButton()
        {
            var btn = new Button { Content = "Visit able-ware.com", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 2, 0, 10),
                                   Padding = new Thickness(14, 8, 14, 8), ToolTip = "Opens the Able-Ware website in your web browser." };
            btn.SetResourceReference(StyleProperty, "BtnBase");
            btn.Click += (s, e) => Links.Open(Links.Website);
            return btn;
        }

        static FrameworkElement DonateButton()
        {
            var btn = new Button { Content = "☕  Support TurboKey on Ko-fi", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 2, 0, 10),
                                   Padding = new Thickness(14, 8, 14, 8), ToolTip = "Opens ko-fi.com/saradrew847 in your web browser. Completely optional." };
            btn.SetResourceReference(StyleProperty, "BtnBase");
            btn.Click += (s, e) => Links.Open(Links.Donate);
            return btn;
        }

        /// <summary>The full GPL text (embedded from LICENSE), revealed on demand.</summary>
        static FrameworkElement LicenseBox()
        {
            string text;
            using (var s = typeof(MainWindow).Assembly.GetManifestResourceStream("TurboKey.LICENSE"))
            using (var r = new System.IO.StreamReader(s)) text = r.ReadToEnd();
            var panel = new StackPanel { Margin = new Thickness(0, 4, 0, 10) };
            var btn = new Button { Content = "Show the full GNU General Public License v3", HorizontalAlignment = HorizontalAlignment.Left,
                                   ToolTip = "Show or hide the complete license text included with TurboKey" };
            btn.SetResourceReference(StyleProperty, "BtnBase");
            var box = new TextBox
            {
                Text = text, IsReadOnly = true, TextWrapping = TextWrapping.NoWrap, MaxHeight = 420, Margin = new Thickness(0, 10, 0, 0),
                FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 11.5, Visibility = Visibility.Collapsed,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            };
            btn.Click += (s, e) =>
            {
                bool show = box.Visibility != Visibility.Visible;
                box.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
                btn.Content = show ? "Hide the license text" : "Show the full GNU General Public License v3";
            };
            panel.Children.Add(btn); panel.Children.Add(box);
            return panel;
        }

        static FrameworkElement TipBox(string text)
        {
            var border = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(14, 10, 14, 10), Margin = new Thickness(0, 4, 0, 12), BorderThickness = new Thickness(1) };
            border.SetResourceReference(Border.BackgroundProperty, "AccentSoft");
            border.SetResourceReference(Border.BorderBrushProperty, "Accent");
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(26) });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            var icon = new TextBlock { Text = "\uE946", FontSize = 14, Margin = new Thickness(0, 2, 0, 0) };
            icon.SetResourceReference(TextBlock.FontFamilyProperty, "Icons");
            icon.SetResourceReference(TextBlock.ForegroundProperty, "Accent");
            var body = Rich(text);
            Grid.SetColumn(body, 1);
            g.Children.Add(icon); g.Children.Add(body);
            border.Child = g;
            return border;
        }
        void RestartAdmin_Click(object s, RoutedEventArgs e) { _vm.SaveNow(); App.RestartElevated(); }

        void Donate_Click(object s, RoutedEventArgs e) => Links.Open(Links.Donate);
        void Website_Click(object s, RoutedEventArgs e) => Links.Open(Links.Website);

        void Uninstall_Click(object s, RoutedEventArgs e)
        {
            var w = new UninstallWindow(_vm) { Owner = this };
            w.ShowDialog();
            if (w.Finished) App.ExitApp();
        }
        void OpenFolder_Click(object s, RoutedEventArgs e)
        {
            System.IO.Directory.CreateDirectory(SettingsStore.Folder);
            Process.Start(new ProcessStartInfo("explorer.exe", "\"" + SettingsStore.Folder + "\"") { UseShellExecute = true });
        }

        // ---------------- profiles ----------------

        void AddApp_Click(object s, RoutedEventArgs e)
        {
            var picker = new AppPickerWindow { Owner = this };
            if (picker.ShowDialog() != true || picker.Result == null) return;
            var r = picker.Result;
            var existing = _vm.Settings.Profiles.FirstOrDefault(p => !p.IsGlobal &&
                              string.Equals(p.ProcessName, r.Process, StringComparison.OrdinalIgnoreCase));
            if (existing != null) { _vm.SelectedProfile = existing; return; }
            var prof = new AppProfile { Name = r.Name, ProcessName = r.Process, ExePath = r.Path };
            _vm.Settings.Profiles.Add(prof);
            _vm.SelectedProfile = prof;
        }

        void DeleteProfile_Click(object s, RoutedEventArgs e)
        {
            var p = _vm.SelectedProfile;
            if (p == null || p.IsGlobal) return;
            if (p.Bindings.Count > 0 &&
                MessageBox.Show(this, $"Remove the profile \"{p.Name}\" and its {p.Bindings.Count} turbo key(s)?", "TurboKey",
                                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            int idx = _vm.Settings.Profiles.IndexOf(p);
            _vm.Settings.Profiles.Remove(p);
            _vm.SelectedProfile = _vm.Settings.Profiles[Math.Max(0, Math.Min(idx, _vm.Settings.Profiles.Count) - 1)];
        }

        // ---------------- bindings ----------------

        void AddBinding_Click(object s, RoutedEventArgs e)
        {
            var p = _vm.SelectedProfile;
            if (p == null) return;
            var b = new TurboBinding();
            p.Bindings.Add(b);
            StartCapture(b, output: false);
        }

        void DeleteBinding_Click(object s, RoutedEventArgs e)
        {
            if (((FrameworkElement)s).DataContext is TurboBinding b)
            {
                if (_capturing == b) CancelCapture();
                _vm.SelectedProfile?.Bindings.Remove(b);
            }
        }

        void CaptureSource_Click(object s, RoutedEventArgs e)
        {
            if (((FrameworkElement)s).DataContext is TurboBinding b) StartCapture(b, output: false);
        }

        void CaptureOutput_Click(object s, RoutedEventArgs e)
        {
            if (((FrameworkElement)s).DataContext is TurboBinding b) StartCapture(b, output: true);
        }

        void ResetOutput_Click(object s, RoutedEventArgs e)
        {
            if (((FrameworkElement)s).DataContext is TurboBinding b) b.Output = new InputRef();
        }

        void StartCapture(TurboBinding b, bool output)
        {
            CancelCapture();
            _capturing = b;
            if (output) b.CapturingOutput = true; else b.CapturingSource = true;
            _vm.Engine.BeginCapture(r => Dispatcher.InvokeAsync(() =>
            {
                if (_capturing != b) return;
                _capturing = null;
                b.CapturingSource = b.CapturingOutput = false;
                if (r != null) Assign(b, r, output);
            }));
        }

        static void Assign(TurboBinding b, InputRef r, bool output)
        {
            if (output) b.Output = r.Equals(b.Source) ? new InputRef() : r;
            else
            {
                b.Source = r;
                if (b.Output.Equals(r)) b.Output = new InputRef();
            }
        }

        void CancelCapture()
        {
            if (_capturing != null)
            {
                _capturing.CapturingSource = _capturing.CapturingOutput = false;
                _capturing = null;
            }
            if (_vm.CapturingHotkey) { _vm.CapturingHotkey = false; _vm.Engine.MasterHotkey = _vm.Settings.MasterHotkey; }
            _vm.Engine.BeginCapture(null);
        }

        // Right-click menus: pick inputs that can't be "pressed" during capture (left click) or a pad that isn't plugged in.
        void SourceMenu_RightClick(object s, MouseButtonEventArgs e) { ShowPickMenu((FrameworkElement)s, false); e.Handled = true; }
        void OutputMenu_RightClick(object s, MouseButtonEventArgs e) { ShowPickMenu((FrameworkElement)s, true); e.Handled = true; }

        void ShowPickMenu(FrameworkElement target, bool output)
        {
            if (!(target.DataContext is TurboBinding b)) return;
            CancelCapture();
            var menu = new ContextMenu { PlacementTarget = target, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
            void Item(string header, Action act) { var mi = new MenuItem { Header = header }; mi.Click += (o, a) => act(); menu.Items.Add(mi); }

            if (output) { Item("Same as input", () => b.Output = new InputRef()); menu.Items.Add(new Separator()); }
            Item("Left Click", () => Assign(b, new InputRef(InputKind.Mouse, 1), output));
            Item("Right Click", () => Assign(b, new InputRef(InputKind.Mouse, 2), output));
            Item("Middle Click", () => Assign(b, new InputRef(InputKind.Mouse, 3), output));
            Item("Mouse 4", () => Assign(b, new InputRef(InputKind.Mouse, 4), output));
            Item("Mouse 5", () => Assign(b, new InputRef(InputKind.Mouse, 5), output));
            menu.Items.Add(new Separator());
            foreach (var (code, name) in InputNames.XButtons.Take(8))
                Item("Pad   " + name, () => Assign(b, new InputRef(InputKind.XInput, code), output));
            if (!output)
            {
                menu.Items.Add(new Separator());
                Item("Clear", () => { b.Source = new InputRef(); });
            }
            menu.IsOpen = true;
        }

        // ---------------- master hotkey ----------------

        void CaptureHotkey_Click(object s, RoutedEventArgs e)
        {
            CancelCapture();
            _vm.CapturingHotkey = true;
            _vm.Engine.MasterHotkey = null; // so pressing the current hotkey can be captured instead of toggling
            _vm.Engine.BeginCapture(r => Dispatcher.InvokeAsync(() =>
            {
                if (!_vm.CapturingHotkey) return;
                _vm.CapturingHotkey = false;
                _vm.SetMasterHotkey(r ?? _vm.Settings.MasterHotkey);
            }));
        }

        void ClearHotkey_RightClick(object s, MouseButtonEventArgs e)
        {
            CancelCapture();
            _vm.SetMasterHotkey(new InputRef());
            e.Handled = true;
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            if (e.Key == Key.F1) { OpenHelp(null); e.Handled = true; return; }
            // Esc is normally swallowed by the hook during capture; this is just a fallback.
            if (e.Key == Key.Escape && (_capturing != null || _vm.CapturingHotkey))
            {
                CancelCapture();
                _vm.Engine.MasterHotkey = _vm.Settings.MasterHotkey;
                e.Handled = true;
            }
            base.OnPreviewKeyDown(e);
        }
    }
}
