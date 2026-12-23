using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;
using Microsoft.Win32;

[assembly: AssemblyTitle("Pulse Island")]
[assembly: AssemblyDescription("A compact now-playing overlay for Windows")]
[assembly: AssemblyProduct("Pulse Island")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.8")]

namespace PulseIsland
{
    internal static class App
    {
        [STAThread]
        static void Main(string[] args)
        {
            Updater.WaitForPrevious(args);
            bool first;
            using (var signal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\PulseIsland.Open.57486050", out first))
            {
                if (!first)
                {
                    if (!args.Contains(StartupShortcut.Argument)) signal.Set();
                    return;
                }
                var app = new Application();
                Forms.Application.EnableVisualStyles();
                var window = new Overlay();
                window.Loaded += delegate { window.StartUpdates(args); };
                var watcher = ThreadPool.RegisterWaitForSingleObject(signal, delegate {
                    app.Dispatcher.BeginInvoke(new Action(window.Reveal));
                }, null, Timeout.Infinite, false);
                try { app.Run(window); }
                finally { watcher.Unregister(null); }
            }
        }
    }

    internal sealed partial class Overlay : Window
    {
        const int ExtendedStyle = -20;
        const int ToolWindow = 0x80, NoActivate = 0x8000000, AppWindow = 0x40000;
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr hwnd, int index, int style);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);

        readonly Island island;
        readonly MediaService media = new MediaService();
        readonly OutputVolume audio = new OutputVolume();
        readonly Forms.NotifyIcon tray;
        readonly Forms.ContextMenuStrip menu;
        readonly DispatcherTimer passTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        bool passing;
        CityPicker picker;
        SettingsPanel settings;
        int topGap = 16, bottomGap = 6;
        readonly DispatcherTimer saveDelay = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        readonly string weatherFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Pulse Island", "Weather.json");
        Source[] sources = new Source[0];
        IntPtr handle;
        int scale = 100;
        internal int SizePercent { get { return scale; } }
        string screen = "";
        bool bottom, closing, started;
        readonly string config = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Pulse Island", "Layout.txt");

        public Overlay()
        {
            Title = "Pulse Island";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = true;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = 0; Top = 0;
            Focusable = false;
            UseLayoutRounding = false;
            island = new Island(audio, media);
            island.HorizontalAlignment = HorizontalAlignment.Center;
            island.GamePositionChanged += delegate {
                if (GameDistance != DesktopDistance) Place();
            };
            Content = island;
            island.Forecast = WeatherSettings.Load(weatherFile);
            island.PickCityRequested += ChooseCity;
            island.MouseEnter += delegate { passTimer.Start(); };
            passTimer.Tick += delegate { CheckPassThrough((GetAsyncKeyState(0x12) & 0x8000) != 0); };
            ReadLayout();
            ApplySize();
            InitLyrics();
            clockTimer.Tick += delegate { RefreshClock(); };
            saveDelay.Tick += delegate { WriteLayout(); };

            menu = new Forms.ContextMenuStrip {
                ShowImageMargin = false, ShowCheckMargin = true, Renderer = new DarkRenderer(),
                Font = new Drawing.Font("Segoe UI", 10), Padding = new Forms.Padding(3,5,3,5)
            };
            menu.Opening += (s, args) => { island.MenuOpen = true; FillMenu(); args.Cancel = false; };
            menu.Closed += delegate { island.MenuOpen = picker != null || settings != null; island.Wake(); RequestFront(); };
            island.MenuRequested += delegate {
                SetForegroundWindow(handle);
                menu.Show(Forms.Cursor.Position);
            };
            tray = new Forms.NotifyIcon {
                Icon = Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location),
                Text = "Pulse Island", ContextMenuStrip = menu
            };
            tray.MouseClick += (s, args) => {
                if (args.Button == Forms.MouseButtons.Left)
                {
                    if (!IsVisible) Reveal();
                    else island.Toggle(!island.Expanded);
                }
            };
            media.Changed += (track, list, online) => OnUi(delegate {
                sources = list;
                island.Update(track, online);
                island.UpdatePlayerFocus(games);
                UpdateLyrics();
            });
            media.Notice += message => OnUi(delegate { island.ShowNotice(message); });
            Loaded += delegate {
                Place();
                if (started) return;
                started = true;
                tray.Visible = true;
                RefreshClock();
                StartWatchingOrder();
                media.Start();
                SystemEvents.DisplaySettingsChanged += ScreensChanged;
                SystemEvents.PowerModeChanged += PowerChanged;
            };
            DpiChanged += delegate { OnUi(Place); };
        }

        void ReadLayout()
        {
            try
            {
                string[] lines = File.ReadAllLines(config);
                if (lines.Length < 3) return;
                screen = lines[0];
                bottom = lines[1] == "bottom";
                int p;
                if (Int32.TryParse(lines[2], out p) && p >= 70 && p <= 125) scale = p;
                if (lines.Length >= 4 && Int32.TryParse(lines[3], out p) && p >= 0 && p <= 95) island.IdleTransparency = p;
                if (lines.Length >= 5 && Int32.TryParse(lines[4], out p) && p >= 0) topGap = p;
                if (lines.Length >= 6 && Int32.TryParse(lines[5], out p) && p >= 0) bottomGap = p;
                ReadGameOptions(lines);
                ReadAppearance(lines);
            }
            catch { }
        }

        void WriteLayout()
        {
            saveDelay.Stop();
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(config));
                File.WriteAllLines(config, new string[] { screen, bottom ? "bottom" : "top", scale.ToString(),
                    island.IdleTransparency.ToString(), topGap.ToString(), bottomGap.ToString() }.Concat(GameOptions()).Concat(AppearanceOptions()));
            }
            catch
            {
                if (!closing) tray.ShowBalloonTip(3500, "Pulse Island", "Layout changes will only last for this session.", Forms.ToolTipIcon.Info);
            }
        }

        void SaveLayout()
        {
            WriteLayout();
            ApplySize();
            Place();
        }

        // The game profile may be wider than a small desktop profile.
        double FrameWidth { get { return island.Width * Math.Max(scale, island.GameSize) / 100.0; } }

        void ApplySize()
        {
            double factor = scale / 100.0;
            island.LayoutTransform = new ScaleTransform(factor, factor);
            island.Bottom = bottom;
            Width = FrameWidth;
            Height = Island.FrameH * factor;
        }

        void OnUi(Action action)
        {
            if (!closing) Dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(delegate { if (!closing) action(); }));
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            handle = new WindowInteropHelper(this).Handle;
            SetWindowLong(handle, ExtendedStyle, (GetWindowLong(handle, ExtendedStyle) | ToolWindow | NoActivate) & ~AppWindow);
            HwndSource.FromHwnd(handle).AddHook(Filter);
            Place();
        }

        IntPtr Filter(IntPtr hwnd, int message, IntPtr wparam, IntPtr lparam, ref bool handled)
        {
            if (message == 0x21) { handled = true; return new IntPtr(3); } // WM_MOUSEACTIVATE / MA_NOACTIVATE
            if (message == 0x1E) OnUi(RefreshClock); // WM_TIMECHANGE
            if (message == 0x1A) OnUi(Place); // Work area changed
            return IntPtr.Zero;
        }

        Forms.Screen Display()
        {
            return Forms.Screen.AllScreens.FirstOrDefault(d => d.DeviceName == screen) ?? Forms.Screen.PrimaryScreen;
        }

        double DisplayScale() { return Math.Max(1, GetDpiForWindow(handle) / 96.0); }
        double PixelScale() { return scale / 100.0 * DisplayScale(); }

        int MaxGap(Forms.Screen display)
        {
            return SizeLimit(display, scale);
        }

        internal int SizeLimit(Forms.Screen display, int percent)
        {
            // Reserve enough room for the entire player, including the opening animation.
            if (display == null) return 0;
            int space = bottom ? display.WorkingArea.Height : display.WorkingArea.Bottom - display.Bounds.Top;
            double factor = percent / 100.0 * DisplayScale();
            return Math.Max(0, space - (int)Math.Ceiling((Island.LargeH + 8) * factor));
        }

        internal int SizeLimit(int percent) { return SizeLimit(Display(), percent); }

        int DesktopDistance { get { return bottom ? bottomGap : topGap; } }

        int CurrentDistance(Forms.Screen display)
        {
            int limit = MaxGap(display);
            int desktop = Math.Min(limit, DesktopDistance);
            int game = Math.Min(limit, GameDistance);
            return desktop + (int)Math.Round((game - desktop) * island.GamePosition);
        }

        void Place()
        {
            if (closing || handle == IntPtr.Zero) return;
            var display = Display();
            if (display == null) return;
            var area = display.WorkingArea;
            double factor = PixelScale();
            int gap = CurrentDistance(display);
            int x = area.Left + (int)Math.Round((area.Width - Width * DisplayScale()) / 2);
            // The painted surface starts one unit inside the transparent WPF frame.
            int y = bottom ? area.Bottom - gap - (int)Math.Round((Island.FrameH - 1) * factor)
                : display.Bounds.Top + gap - (int)Math.Round(factor);
            const uint noZOrder = 0x4;
            SetWindowPos(handle, Above, x, y, 0, 0, NoSize | NoActivatePosition | NoOwnerOrder |
                (island.MenuOpen ? noZOrder : 0));
            PlaceLyrics();
        }

        internal void PlacePanel(Window panel, bool city)
        {
            var display = Display();
            if (display == null || closing || !panel.IsLoaded) return;
            var id = new WindowInteropHelper(panel).Handle;
            var area = display.WorkingArea;
            double dpi = Math.Max(1, GetDpiForWindow(id) / 96.0);
            if (panel is SettingsPanel) ((SettingsPanel)panel).FitPanel(area.Height/dpi);
            int w = (int)Math.Ceiling(panel.ActualWidth * dpi);
            int h = (int)Math.Ceiling(panel.ActualHeight * dpi);
            if (panel is SettingsPanel) h=Math.Max(h,(int)Math.Ceiling(((SettingsPanel)panel).PageHeight*dpi));
            int center = area.Left + area.Width / 2;
            int x = center - w / 2;
            int y = area.Top + (area.Height - h) / 2;
            if (city && settings!=null && panel.Owner==settings)
            {
                var location=settings.PointToScreen(new Point(settings.ActualWidth/2,36));
                x=(int)Math.Round(location.X)-w/2;
                y=(int)Math.Round(location.Y);
            }
            else if (city)
            {
                int gap = CurrentDistance(display);
                y = bottom ? area.Bottom - gap - h : display.Bounds.Top + gap;
            }
            else
            {
                // Keep the controls stationary and beside the preview while dragging.
                int right = center + (int)Math.Round((island.Width * .5 + 12) * PixelScale());
                if (right + w + 12 <= area.Right) x = right;
            }
            x = Math.Max(area.Left, Math.Min(area.Right - w, x));
            y = Math.Max(area.Top, Math.Min(area.Bottom - h, y));
            SetWindowPos(id, Above, x, y, 0, 0, NoSize | NoActivatePosition | NoOwnerOrder);
        }

        void OpenSettings()
        {
            OnUi(delegate {
                if (settings != null) { settings.Activate(); return; }
                if (picker != null || Display() == null) return;
                if (!IsVisible) { Show(); Place(); }
                CheckPassThrough(false);
                settings = new SettingsPanel(this, island.IdleTransparency, DesktopDistance,
                    MaxGap(Display()), bottom, island.Forecast.Enabled);
                settings.Adjusted += delegate(int transparency, int gap, int size) {
                    island.IdleTransparency = transparency;
                    if (bottom) bottomGap = gap; else topGap = gap;
                    if (scale != size)
                    {
                        scale = size;
                        ApplySize();
                    }
                    Place();
                    saveDelay.Stop();
                    saveDelay.Start();
                };
                settings.WeatherChanged += SetWeather;
                settings.GamePreviewChanged += delegate(bool preview) { island.SetGaming(preview && shrinkGames); };
                settings.GamingChanged += delegate(bool enabled) {
                    shrinkGames = enabled;
                    island.SetGaming(enabled);
                    WriteLayout();
                };
                island.MenuOpen = true;
                island.SetGaming(false);
                try { settings.ShowDialog(); }
                finally
                {
                    if (saveDelay.IsEnabled) WriteLayout();
                    settings = null;
                    island.MenuOpen = false;
                    UpdateGameMode();
                    island.Wake();
                    RequestFront();
                }
            });
        }

        void CheckPassThrough(bool altHeld)
        {
            // Lyrics never receive hit tests. Alt fades them at any pointer position.
            FadeLyrics(altHeld);
            const int transparent = 0x20;
            bool next = (passing || island.IsMouseOver) && IsVisible && island.Idle && !island.IsMouseCaptured && !island.MenuOpen &&
                picker == null && altHeld;
            if (next != passing)
            {
                int style = GetWindowLong(handle, ExtendedStyle);
                SetWindowLong(handle, ExtendedStyle, next ? (style | transparent) : (style & ~transparent));
                island.SetPassThrough(next);
                passing = next;
            }
            if (!passing && !island.IsMouseOver && (lyricWindow==null || !lyricWindow.IsVisible)) passTimer.Stop();
        }

        void SaveWeather()
        {
            if (!island.Forecast.Save(weatherFile))
                tray.ShowBalloonTip(3500, "Pulse Island", "Weather settings could only be saved for this session.", Forms.ToolTipIcon.Info);
        }

        void SetWeather(bool enabled)
        {
            island.Forecast.Enabled = enabled;
            if (!enabled && island.WeatherOpen) island.Toggle(false);
            SaveWeather();
        }

        void ChooseCity()
        {
            OnUi(delegate { PickWeatherCity(null); });
        }

        internal string WeatherCity { get { return island.Forecast.Location==null ? "" : island.Forecast.Location.Label; } }

        internal void PickWeatherCity(SettingsPanel host)
        {
            if (picker!=null || settings!=host || (!island.Forecast.Enabled && !ShowTime) || closing) return;
            if (!IsVisible) { Show(); Place(); }
            bool openAfter = host==null && (island.WeatherOpen || !island.Expanded);
            if (island.WeatherOpen) island.Toggle(false);
            picker = new CityPicker(this,island.Forecast.Location,bottom,host);
            island.MenuOpen = true;
            try
            {
                picker.ShowDialog();
                if (picker.Selected==null || closing) return;
                island.Forecast.Location = picker.Selected;
                SaveWeather();
                RefreshClock();
                if (openAfter) island.OpenWeather();
            }
            finally
            {
                picker=null;
                island.MenuOpen=settings!=null;
                island.Wake();
                RequestFront();
            }
        }

        void ScreensChanged(object sender, EventArgs args) { OnUi(Place); }
        void PowerChanged(object sender, PowerModeChangedEventArgs args)
        {
            if (args.Mode == PowerModes.Resume) { OnUi(Place); OnUi(RefreshClock); media.Signal(); }
        }

        internal void Reveal()
        {
            if (closing) return;
            if (settings != null) { settings.Activate(); return; }
            if (picker != null) { picker.Activate(); return; }
            if (!IsVisible) Show();
            Place();
            island.Toggle(true);
            media.Signal();
        }

        static Forms.ToolStripMenuItem Item(Forms.ToolStripItemCollection items, string label, Action click, bool check = false)
        {
            var item = new Forms.ToolStripMenuItem(label.Replace("&", "&&")) {
                Checked = check, ForeColor = Drawing.Color.WhiteSmoke, BackColor = DarkRenderer.Surface,
                Padding = new Forms.Padding(3,5,4,5)
            };
            if (click != null) item.Click += delegate { click(); };
            items.Add(item);
            return item;
        }
        Forms.ToolStripItemCollection Child(Forms.ToolStripMenuItem parent)
        {
            parent.DropDown.Renderer = new DarkRenderer(Glass);
            parent.DropDown.Opacity=Glass ? .95 : 1;
            parent.DropDown.BackColor = DarkRenderer.Surface;
            parent.DropDown.Padding = new Forms.Padding(3,5,3,5);
            return parent.DropDownItems;
        }

        void FillMenu()
        {
            menu.Renderer=new DarkRenderer(Glass);
            menu.Opacity=Glass ? .95 : 1;
            var items = menu.Items;
            while (items.Count > 0) { var old = items[0]; items.RemoveAt(0); old.Dispose(); }
            Item(items, IsVisible && island.Expanded ? "Collapse" : "Open player", delegate {
                if (IsVisible && island.Expanded) island.Toggle(false);
                else Reveal();
            });
            var players = Child(Item(items, "Media source", null));
            Item(players, "Automatic", delegate { media.Pinned = null; Reveal(); }, media.Pinned == null);
            if (sources.Length > 0) players.Add(new Forms.ToolStripSeparator());
            foreach (var src in sources)
            {
                var choice = src;
                string label = src.Label;
                if (label.Length > 45) label = label.Substring(0, 44) + "…";
                Item(players, (src.Playing ? "▶  " : "") + label, delegate { media.Pinned = choice.Key; Reveal(); }, media.Pinned == choice.Key);
            }
            items.Add(new Forms.ToolStripSeparator());
            Item(items, "Settings…", OpenSettings);
            items.Add(new Forms.ToolStripSeparator());
            var displays = Child(Item(items, "Display", null));
            var all = Forms.Screen.AllScreens.OrderByDescending(s => s.Primary).ToArray();
            for (int j = 0; j < all.Length; j++)
            {
                var display = all[j];
                var b = display.Bounds;
                string text = "Display " + (j + 1) + "   " + b.Width + " × " + b.Height + (display.Primary ? "   Main" : "");
                Item(displays, text, delegate { screen = display.DeviceName; SaveLayout(); },
                    display.DeviceName == screen || (display.Primary && !all.Any(d => d.DeviceName == screen)));
            }
            AddGameMenu(items);
            items.Add(new Forms.ToolStripSeparator());
            Item(items, IsVisible ? "Hide island" : "Show island", delegate {
                if (IsVisible) { island.Toggle(false); Hide(); }
                else Reveal();
            });
            Item(items, "Exit Pulse Island", Close);
        }

        protected override void OnClosed(EventArgs e)
        {
            Updates.Stop();
            closing = true;
            StopClock();
            CloseLyrics();
            StopWatchingOrder();
            if (saveDelay.IsEnabled) WriteLayout();
            passTimer.Stop();
            island.CancelWeather();
            SystemEvents.DisplaySettingsChanged -= ScreensChanged;
            SystemEvents.PowerModeChanged -= PowerChanged;
            tray.Visible = false;
            tray.Dispose();
            menu.Dispose();
            media.Dispose();
            audio.Dispose();
            base.OnClosed(e);
        }
    }

    internal sealed class DarkRenderer : Forms.ToolStripProfessionalRenderer
    {
        internal static readonly Drawing.Color Surface = Drawing.Color.FromArgb(26,26,30);
        readonly bool glass;
        public DarkRenderer(bool useGlass=false) { glass=useGlass; RoundedEdges = useGlass; }
        protected override void OnRenderToolStripBackground(Forms.ToolStripRenderEventArgs e)
        {
            if (!glass) { e.Graphics.Clear(Surface); return; }
            var rect=e.ToolStrip.ClientRectangle;
            if (rect.IsEmpty) return;
            using (var b=new Drawing.Drawing2D.LinearGradientBrush(rect,Drawing.Color.FromArgb(54,77,105),
                Drawing.Color.FromArgb(29,31,54),68f)) e.Graphics.FillRectangle(b,rect);
        }
        protected override void OnRenderImageMargin(Forms.ToolStripRenderEventArgs e) { }
        protected override void OnRenderToolStripBorder(Forms.ToolStripRenderEventArgs e)
        {
            using (var p = new Drawing.Pen(glass ? Drawing.Color.LightSteelBlue : Drawing.Color.FromArgb(64,64,69)))
                e.Graphics.DrawRectangle(p,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);
        }
        protected override void OnRenderMenuItemBackground(Forms.ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected) return;
            if (glass)
            {
                using (var path=new Drawing.Drawing2D.GraphicsPath())
                using (var brush=new Drawing.SolidBrush(Drawing.Color.FromArgb(58,185,225,255)))
                {
                    int w=e.Item.Width,h=e.Item.Height;
                    path.AddArc(2,1,14,14,180,90);
                    path.AddArc(w-17,1,14,14,270,90);
                    path.AddArc(w-17,h-16,14,14,0,90);
                    path.AddArc(2,h-16,14,14,90,90);
                    path.CloseFigure();
                    e.Graphics.SmoothingMode=Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    e.Graphics.FillPath(brush,path);
                }
                return;
            }
            using (var b = new Drawing.SolidBrush(Drawing.Color.FromArgb(58,58,66)))
                e.Graphics.FillRectangle(b,0,0,e.Item.Width,e.Item.Height);
        }
        protected override void OnRenderItemCheck(Forms.ToolStripItemImageRenderEventArgs e)
        {
            int x = e.ImageRectangle.Left + e.ImageRectangle.Width / 2;
            int y = e.Item.Height / 2;
            using (var p = new Drawing.Pen(Drawing.Color.LightSkyBlue, 2))
                e.Graphics.DrawLines(p, new Drawing.Point[] { new Drawing.Point(x-5,y), new Drawing.Point(x-2,y+3), new Drawing.Point(x+5,y-4) });
        }
        protected override void OnRenderArrow(Forms.ToolStripArrowRenderEventArgs e) { e.ArrowColor = Drawing.Color.White; base.OnRenderArrow(e); }
        protected override void OnRenderSeparator(Forms.ToolStripSeparatorRenderEventArgs e)
        {
            using (var p = new Drawing.Pen(Drawing.Color.FromArgb(59,59,64))) e.Graphics.DrawLine(p,6,3,e.Item.Width-6,3);
        }
    }
}
