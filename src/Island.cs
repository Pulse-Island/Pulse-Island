using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace PulseIsland
{
    internal partial class Island
    {
        readonly OutputVolume audio;
        readonly MediaService media;
        readonly DispatcherTimer timer;
        readonly Spring gameBlend = new Spring();
        readonly Spring gamePosition = new Spring();
        internal double GamePosition { get { return Runtime.Limit(gamePosition.X); } }
        internal event Action GamePositionChanged;
        readonly ScaleTransform gameScale = new ScaleTransform(1, 1, FrameW / 2, 1);
        internal const int DefaultGameSize = 70, DefaultGameTransparency = 60;
        internal int GameSize { get; private set; }
        internal int GameTransparency { get; private set; }
        bool gaming, passThrough;
        internal bool Gaming { get { return gaming; } }
        internal event Action GamingChanged;
        internal bool Glass;
        internal string IdleTime="";
        private Hit down, over;
        private double lastStep, lastVolumeRead = -99, leaveAt, idleAt, noticeUntil, acceptUntil, targetSeconds, pressAt;
        private bool expanded, online = true, leftHeld, escapeHeld, rightHeld;
        private string notice = "";
        internal bool MenuOpen;
        internal event Action MenuRequested;
        internal event Action IdleChanged;
        bool lastIdle;
        internal bool Expanded { get { return expanded; } }

        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        static bool Held(int key) { return (GetAsyncKeyState(key) & 0x8000) != 0; }

        internal Island(OutputVolume volume, MediaService service)
        {
            Width = FrameW;
            Height = FrameH;
            audio = volume;
            media = service;
            GameSize = DefaultGameSize;
            GameTransparency = DefaultGameTransparency;
            RenderTransform = gameScale;
            for (int i = 0; i < highlights.Length; i++) highlights[i] = new Spring();
            SetColor(Color.FromRgb(169, 190, 245));
            artIn.Snap(1); swap.Snap(1);
            RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.Grayscale);
            timer = new DispatcherTimer(DispatcherPriority.Render, Dispatcher);
            timer.Tick += delegate { Tick(); };
            IsVisibleChanged += delegate {
                if (IsVisible) Wake();
                else { timer.Stop(); if (IsMouseCaptured) ReleaseMouseCapture(); }
            };
        }

        internal void SetGaming(bool value)
        {
            if (gaming == value) return;
            gaming = value;
            if (GamingChanged!=null) GamingChanged();
            gamePosition.Goal = value ? 1 : 0;
            if (value && expanded && !IsMouseCaptured) Toggle(false);
            Wake();
        }

        internal void SetPassThrough(bool value)
        {
            passThrough = value;
            ApplyGameLook();
        }

        internal void SetGameAppearance(int size, int transparency)
        {
            GameSize = Math.Max(30, Math.Min(100, size));
            GameTransparency = Math.Max(0, Math.Min(95, transparency));
            ApplyGameLook();
            InvalidateVisual();
        }

        double GameOpacity { get { return 1 - GameTransparency / 100.0 * Runtime.Limit(gameBlend.X); } }

        void ApplyGameLook()
        {
            // Render around the painted edge, leaving the user's layout and hit testing intact.
            double blend = Runtime.Limit(gameBlend.X);
            // WPF composes the render transform after the user's layout scale.
            double factor = LayoutTransform.Value.M11;
            gameScale.CenterX = Width * .5 * factor;
            gameScale.CenterY = (bottom ? FrameH - 1 : 1) * factor;
            gameScale.ScaleX = gameScale.ScaleY = Mix(1, GameSize / 100.0 / factor, blend);
            Opacity = (passThrough ? .12 : 1) * GameOpacity;
        }

        internal void Update(Track fresh, bool connected)
        {
            online = connected;
            time = Runtime.Now;
            bool changed = (song == null) != (fresh == null) ||
                (song != null && fresh != null && song.Identity != fresh.Identity);
            if (changed)
            {
                if (IsMouseCaptured && (down == Hit.Seek || down == Hit.Play || down == Hit.Back || down == Hit.Forward)) ReleaseMouseCapture();
                acceptUntil = 0;
                outgoing = song;
                changedAt = time;
                swap.Snap(visible.X < .05 && expand.X < .05 ? 1 : 0);
                swap.Goal = 1;
                noticeUntil = 0;
            }
            if (fresh != null && fresh.Art != null && (song == null || fresh.Art != song.Art))
            {
                artIn.Snap(changed ? 1 : 0);
                artIn.Goal = 1;
            }
            if (fresh == null) idleAt = 0;
            else if (fresh.Playing || (song != null && song.Playing))
            {
                idleAt = time + (Forecast.Enabled ? 6 : 20);
                if (fresh.Playing && WeatherOpen) Toggle(false);
            }
            else if (changed && media != null && media.Pinned != null && !WeatherOpen) idleAt = time + 20;

            if (fresh != null && time < acceptUntil && Math.Abs(fresh.At(time) - targetSeconds) < 1.4) acceptUntil = 0;
            song = fresh;
            playback.Goal = song != null && song.Playing ? 1 : 0;
            SetColor(song == null ? Color.FromRgb(169,190,245) : song.Tint);
            Wake();
        }

        internal void ShowNotice(string message)
        {
            notice = message;
            noticeUntil = Runtime.Now + 1.8;
            acceptUntil = 0;
            Wake();
        }

        internal void Toggle(bool open)
        {
            CancelWeather();
            weather.Goal = 0;
            expanded = open;
            expand.Goal = open ? 1 : 0;
            if (open)
            {
                leftHeld = Held(1); rightHeld = Held(2); escapeHeld = Held(27);
                if (song != null) visible.Goal = 1;
                changedAt = Runtime.Now;
                ReadVolume();
            }
            leaveAt = 0;
            Wake();
        }

        internal void Wake()
        {
            if (!IsVisible) { InvalidateVisual(); return; }
            if (!timer.IsEnabled) lastStep = Runtime.Now;
            timer.Interval = TimeSpan.FromMilliseconds(15);
            timer.Start();
            InvalidateVisual();
        }

        void ReadVolume()
        {
            audio.Update();
            lastVolumeRead = Runtime.Now;
        }

        void Tick()
        {
            time = Runtime.Now;
            double dt = Math.Max(.001, Math.Min(.055, time - lastStep));
            lastStep = time;
            bool playing = song != null && song.Playing;
            bool show = !WeatherOpen && song != null && (playing || time < idleAt || expanded || (expand.X > .02 && visible.Goal == 1));
            if (!expanded && IsMouseOver && visible.Goal == 1 && song != null &&
                (!Forecast.Enabled || IsMouseCaptured || over == Hit.Play || over == Hit.Seek)) show = true;
            if (sourceFocused && !expanded && !IsMouseCaptured) show = false;
            visible.Goal = show ? 1 : 0;
            if (expanded)
            {
                if (WeatherOpen)
                {
                    if (DateTime.UtcNow >= nextUpdate && forecastRequest == null) RefreshWeather();
                }
                else if (time - lastVolumeRead > .24 && down != Hit.Volume) ReadVolume();
                bool left = Held(1), right = Held(2), esc = Held(27);
                if (!MenuOpen && !IsMouseCaptured)
                {
                    if ((esc && !escapeHeld) || (!IsMouseOver && ((left && !leftHeld) || (right && !rightHeld)))) Toggle(false);
                    else if (!IsMouseOver && forecastRequest == null)
                    {
                        if (leaveAt == 0) leaveAt = time;
                        if (time - leaveAt > 6) Toggle(false);
                    }
                    else leaveAt = 0;
                }
                else leaveAt = 0;
                leftHeld = left; rightHeld = right; escapeHeld = esc;
            }
            expand.Step(dt, 19, .79);
            // Opening the player restores full size, but keeps it at the game's edge offset.
            if (gamePosition.Moving)
            {
                gamePosition.Step(dt, 18, .90);
                if (GamePositionChanged != null) GamePositionChanged();
            }
            gameBlend.Goal = gaming && !expanded ? 1 : 0;
            if (gameBlend.Moving)
            {
                gameBlend.Step(dt, 18, .90);
                ApplyGameLook();
            }
            weather.Step(dt, 20, .79);
            visible.Step(dt, 23, .86);
            bool idleNow = !LyricsActive;
            if (lastIdle != idleNow)
            {
                lastIdle = idleNow;
                if (IdleChanged != null) IdleChanged();
            }
            hover.Step(dt, 24, .93);
            press.Step(dt, 38, .82);
            playback.Step(dt, 28, .96);
            swap.Step(dt, 19, .94);
            artIn.Step(dt, 22, .97);
            if (!swap.Moving) outgoing = null;
            bool moving = gamePosition.Moving || gameBlend.Moving || expand.Moving || weather.Moving || visible.Moving || hover.Moving || press.Moving || swap.Moving || playback.Moving || artIn.Moving;
            foreach (var s in highlights) { s.Step(dt, 29, .9); moving |= s.Moving; }
            if (IsMouseOver && !IsMouseCaptured && (expand.Moving || visible.Moving || gameBlend.Moving)) UpdatePointer(Mouse.GetPosition(this));
            bool active = moving || expanded || show || IsMouseOver;
            InvalidateVisual();
            if (!active) timer.Stop();
            else
            {
                int ms = moving || IsMouseCaptured ? 15 :
                    (playing && AnimateBars && SystemParameters.ClientAreaAnimation) || expanded || (IsMouseOver && show) ? 33 : 160;
                if ((int)timer.Interval.TotalMilliseconds != ms) timer.Interval = TimeSpan.FromMilliseconds(ms);
            }
        }

        Hit HitAt(Point p)
        {
            var l = MeasureIsland();
            double x = p.X - l.X, y = p.Y - l.Y;
            if (x < 0 || y < 0 || x > l.W || y > l.H) return Hit.None;
            if (WeatherOpen || weather.X > .08) return Hit.Body;
            if (expand.X > .92 && expanded)
            {
                if (Math.Abs(y - l.VolY) < 15 && audio.Available)
                {
                    if (x >= 132 && x < 166) return Hit.Speaker;
                    if (x >= 166 && x <= l.W - 75) return Hit.Volume;
                }
            }
            else if (visible.X < .9 || expand.X > .08) return Hit.Body;
            if (song == null) return Hit.Body;
            if (Math.Abs(y - l.BarY) < (expanded ? 12 : 8) && x >= l.Left - 6 && x <= l.Right + 6) return Hit.Seek;
            if (Math.Abs(y - l.ButtonY) <= (expanded ? 27 : 15))
            {
                double d = expanded ? 27 : 18;
                if (Math.Abs(x - l.Prev) <= d) return Hit.Back;
                if (Math.Abs(x - l.Center) <= d) return Hit.Play;
                if (Math.Abs(x - l.Next) <= d) return Hit.Forward;
            }
            return Hit.Body;
        }

        void SetOver(Hit hit)
        {
            if (hit == over) return;
            over = hit;
            for (int i = 0; i < highlights.Length; i++) highlights[i].Goal = i == (int)hit && i > 1 ? 1 : 0;
            Cursor = hit == Hit.Seek && (song == null || !song.CanSeek) ? Cursors.Arrow : Cursors.Hand;
            Wake();
        }

        void UpdatePointer(Point p) { SetOver(HitAt(p)); }
        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);
            hover.Goal = 1;
            leaveAt = 0;
            if (!expanded) changedAt = Runtime.Now;
            UpdatePointer(e.GetPosition(this));
            Wake();
        }
        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            hover.Goal = 0;
            if (!IsMouseCaptured) SetOver(Hit.None);
            leaveAt = Runtime.Now;
            Wake();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Point p = e.GetPosition(this);
            if (IsMouseCaptured) { if (down == Hit.Seek || down == Hit.Volume) Drag(p); }
            else UpdatePointer(p);
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            leftHeld = true;
            var p = e.GetPosition(this);
            down = HitAt(p);
            if (down == Hit.None) return;
            if (down == Hit.Seek && (song == null || !song.CanSeek)) { down = Hit.None; return; }
            SetOver(down);
            press.Goal = 1;
            pressAt = Runtime.Now;
            CaptureMouse();
            if (down == Hit.Volume || down == Hit.Seek) Drag(p);
            e.Handled = true;
            Wake();
        }

        void Drag(Point p)
        {
            var l = MeasureIsland();
            double x = p.X - l.X;
            if (down == Hit.Volume)
                audio.Set(Runtime.Limit((x - 174) / (l.W - 84 - 174)));
            if (down == Hit.Seek && song != null && song.CanSeek)
                targetSeconds = Runtime.Limit((x - l.Left) / (l.Right - l.Left)) * song.Duration;
            Wake();
        }

        double Position()
        {
            if (song == null) return 0;
            return down == Hit.Seek || time < acceptUntil ? targetSeconds : song.At(time);
        }

        void Seek(double seconds)
        {
            targetSeconds = seconds;
            acceptUntil = Runtime.Now + 1.2;
            media.Send(song, ActionType.Seek, seconds);
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            leftHeld = false;
            if (!IsMouseCaptured) return;
            var p = e.GetPosition(this);
            Hit released = HitAt(p);
            Hit clicked = down;
            if (clicked == Hit.Seek || clicked == Hit.Volume) Drag(p);
            ReleaseMouseCapture();
            if (released == clicked || clicked == Hit.Seek)
            {
                if (clicked == Hit.Body) ClickBody();
                else if (clicked == Hit.Speaker) audio.ToggleMute();
                else if (song != null)
                {
                    if (clicked == Hit.Play) media.Send(song, ActionType.Toggle, 0);
                    if (clicked == Hit.Back && song.Previous) media.Send(song, ActionType.Previous, 0);
                    else if (clicked == Hit.Back && song.CanSeek) Seek(0);
                    if (clicked == Hit.Forward && song.Next) media.Send(song, ActionType.Next, 0);
                    if (clicked == Hit.Seek && song.CanSeek) Seek(targetSeconds);
                }
            }
            UpdatePointer(p);
            e.Handled = true;
            Wake();
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            if (Runtime.Now - pressAt < .07) press.X = .78;
            down = Hit.None;
            press.Goal = 0;
            if (!IsMouseOver) SetOver(Hit.None);
            Wake();
        }

        protected override void OnMouseRightButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseRightButtonUp(e);
            if (MenuRequested != null) MenuRequested();
            e.Handled = true;
        }

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!expanded || WeatherOpen) return;
            ReadVolume();
            if (audio.Available) audio.Set(audio.Value + e.Delta / 120.0 * .02);
            e.Handled = true;
            Wake();
        }
    }
}
