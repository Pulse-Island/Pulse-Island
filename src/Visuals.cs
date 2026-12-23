using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PulseIsland
{
    internal sealed class Spring
    {
        public double X, Speed, Goal;
        public bool Moving { get { return X != Goal || Speed != 0; } }
        public void Snap(double value) { X = Goal = value; Speed = 0; }
        public void Step(double dt, double frequency, double damping)
        {
            if (!Moving) return;
            if (!SystemParameters.ClientAreaAnimation) { Snap(Goal); return; }
            int n = (int)Math.Ceiling(dt * 160) + 1;
            double h = dt / n;
            for (int i = 0; i < n; i++)
            {
                Speed += ((Goal - X) * frequency * frequency - 2 * damping * frequency * Speed) * h;
                X += Speed * h;
            }
            if (Math.Abs(X - Goal) < .0006 && Math.Abs(Speed) < .03) Snap(Goal);
        }
    }

    internal enum Hit { None, Body, Back, Play, Forward, Seek, Speaker, Volume }

    internal partial class Island : FrameworkElement
    {
        internal const double FrameW = 486, FrameH = 270;
        internal const double IdleW = 124, IdleH = 34, SmallW = 354, SmallH = 66, LargeW = 456, LargeH = 242;
        private readonly Spring expand = new Spring(), visible = new Spring(), hover = new Spring(),
            press = new Spring(), swap = new Spring(), artIn = new Spring(), playback = new Spring();
        readonly Spring[] highlights = new Spring[8];
        static readonly Brush White = Brushes.White;
        static readonly Brush GrayLabel = Solid(162, 162, 172);
        Brush Dim { get { return Glass ? Material.Mist : GrayLabel; } }
        static readonly Brush TrackBrush = Solid(70, 70, 77);
        static readonly Brush Ink = Solid(9, 9, 11);
        static readonly Brush Ghost = Solid(255, 255, 255, 26);
        static readonly Brush Panel = Solid(4, 4, 6);
        static readonly Pen LensEdge=PenFor(Material.Rim,1);
        static readonly Pen SoftEdge=PenFor(Material.Subtle,1);
        static readonly Brush ClockShadow=Solid(0,0,0,155);
        static readonly Pen BorderPen = PenFor(Solid(255, 255, 255, 38), 1);
        static readonly Pen SubtlePen = PenFor(Solid(21, 21, 25), 1);
        static readonly Typeface Bold = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
        static readonly Typeface Medium = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        static readonly Typeface Normal = new Typeface("Segoe UI");
        readonly Dictionary<string, FormattedText> labels = new Dictionary<string, FormattedText>();
        static readonly Geometry PlayPath = Shape("M -6.9,-9.2 Q -6.9,-12.1 -4.1,-10.55 L 10, -2.05 Q 13.1,0 10,2.05 L -4.1,10.55 Q -6.9,12.1 -6.9,9.2 Z");
        static readonly Geometry SkipPath = Shape("M -10.6,-8.25 Q -10.6,-10.7 -8.3,-9.35 L 5.7,-1.15 Q 7.45,0 5.7,1.15 L -8.3,9.35 Q -10.6,10.7 -10.6,8.25 Z");
        static readonly Geometry SpeakerPath = Shape("M -10,-3 Q -10,-4 -9,-4 L -6,-4 L -1.2,-8 Q .5,-9 .5,-7 L .5,7 Q .5,9 -1.2,8 L -6,4 L -9,4 Q -10,4 -10,3 Z");
        static readonly Geometry Wave1 = Shape("M 3.8,-3.6 Q 7,0 3.8,3.6");
        static readonly Geometry Wave2 = Shape("M 6.7,-6.8 Q 12.3,0 6.7,6.8");
        static readonly Geometry Note = Shape("M -7,-9 L 9,-12 Q 11,-12.4 11,-10 L 11,5 C 11,11 1,13 1,7 Q 1,3 8,3 L 8,-6 L -5,-3 L -5,9 C -5,14 -15,16 -15,10 Q -15,6 -8,6 L -8,-7 Q -8,-8.8 -7,-9 Z");
        static readonly Pen WavePen = PenFor(White, 1.8);
        readonly Dictionary<int,Brush> masks = new Dictionary<int,Brush>();
        Brush FadeEdges(int width, bool first, bool last)
        {
            int key = width * 4 + (first ? 2 : 0) + (last ? 1 : 0);
            Brush mask;
            if (!masks.TryGetValue(key, out mask))
            {
                var gradient = new LinearGradientBrush(new GradientStopCollection {
                    new GradientStop(first ? Colors.Black : Colors.Transparent, 0), new GradientStop(Colors.Black, .055),
                    new GradientStop(Colors.Black, .929), new GradientStop(last ? Colors.Black : Colors.Transparent, 1)
                }, new Point(0,0), new Point(width,0)) { MappingMode = BrushMappingMode.Absolute };
                mask = masks[key] = Frozen(gradient);
            }
            return mask;
        }
        private Color accent;
        private Brush tint, glow;
        private Track song, outgoing;
        private double changedAt;
        private double time;
        private bool bottom;
        private int idleTransparency = 44;
        internal int IdleTransparency
        {
            get { return idleTransparency; }
            set { idleTransparency = Math.Max(0, Math.Min(95, value)); InvalidateVisual(); }
        }
        public bool Bottom { get { return bottom; } set { bottom = value; ApplyGameLook(); InvalidateVisual(); } }

        static T Frozen<T>(T value) where T : Freezable { value.Freeze(); return value; }
        static Brush Solid(byte r, byte g, byte b, byte a = 255)
        {
            return Frozen(new SolidColorBrush(Color.FromArgb(a, r, g, b)));
        }
        static Pen PenFor(Brush brush, double width)
        {
            return Frozen(new Pen(brush, width) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
        }
        static Geometry Shape(string path) { return Frozen(Geometry.Parse(path)); }
        static double Mix(double a, double b, double x) { return a + (b - a) * x; }
        static double Ease(double x) { x = Runtime.Limit(x); return x * x * (3 - 2 * x); }

        void SetColor(Color color)
        {
            if (accent == color && tint != null) return;
            accent = color;
            tint = Frozen(new SolidColorBrush(color));
            var g = new RadialGradientBrush(Color.FromArgb(49, color.R, color.G, color.B), Color.FromArgb(0, color.R, color.G, color.B));
            g.Center = g.GradientOrigin = new Point(.12, .09);
            g.RadiusX = .65; g.RadiusY = .90;
            glow = Frozen(g);
        }

        FormattedText Label(string text, double size, Typeface face, Brush brush)
        {
            size = Math.Round(size * 4) / 4;
            string key = size.ToString(CultureInfo.InvariantCulture) + ":" + face.GetHashCode() + ":" + brush.GetHashCode() + ":" + text;
            FormattedText f;
            if (!labels.TryGetValue(key, out f))
            {
                if (labels.Count >= 220) labels.Clear();
                f = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, face, size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
                labels[key] = f;
            }
            return f;
        }
        void TextAt(DrawingContext dc, string text, double rightOrLeft, double midY, double size,
            Typeface face, Brush brush, int align = 0)
        {
            var f = Label(text, size, face, brush);
            dc.DrawText(f, new Point(Math.Round(rightOrLeft - f.Width * align * .5), Math.Round(midY - f.Height / 2)));
        }

        void Fit(DrawingContext dc, string text, double x, double y, double width, double size, Typeface face, Brush brush, bool scroll)
        {
            var f = Label(text, size, face, brush);
            x = Math.Round(x); y = Math.Round(y - f.Height / 2);
            if (f.Width <= width)
            {
                dc.DrawText(f, new Point(x, y));
                return;
            }
            if (scroll && SystemParameters.ClientAreaAnimation)
            {
                double d = f.Width - width + 12;
                double cycle = d / 31 + 4.2;
                double offset = (time - changedAt) % cycle;
                double pos = Math.Max(0, Math.Min((offset - 1.8) * 31, d));
                if (offset > cycle - .6) pos = d * Ease((cycle - offset) / .6);
                dc.PushTransform(new TranslateTransform(x, y));
                dc.PushClip(new RectangleGeometry(new Rect(-1, -3, width + 1, f.Height + 7)));
                dc.PushOpacityMask(FadeEdges((int)width, pos < 1, pos > d - 1));
                dc.DrawText(f, new Point(-pos, 0));
                dc.Pop();
                dc.Pop();
                dc.Pop();
                return;
            }
            var shortLabel = Label(text, size, face, brush);
            shortLabel.MaxTextWidth = Math.Max(1, width);
            shortLabel.MaxLineCount = 1;
            shortLabel.Trimming = TextTrimming.CharacterEllipsis;
            dc.DrawText(shortLabel, new Point(x, y));
            shortLabel.MaxTextWidth = 0;
            shortLabel.Trimming = TextTrimming.None;
        }

        static string ClockText(double seconds)
        {
            int value = (int)Math.Max(0, Math.Floor(seconds));
            if (value >= 3600) return (value / 3600) + ":" + (value / 60 % 60).ToString("00") + ":" + (value % 60).ToString("00");
            return (value / 60) + ":" + (value % 60).ToString("00");
        }
        static void Round(DrawingContext dc, Brush brush, double x, double y, double width, double height, double radius)
        {
            dc.DrawRoundedRectangle(brush, null, new Rect(x, y, width, height), radius, radius);
        }

        struct Layout
        {
            public double W, H, X, Y, Radius, ArtX, ArtY, ArtSize, Left, Right, BarY, Prev, Center, Next, ButtonY, VolY;
        }
        Layout MeasureIsland()
        {
            double e = expand.X;
            double v = visible.X;
            double h = hover.X;
            double push = down == Hit.Body ? press.X : 0;
            var l = new Layout();
            double smallW = Mix(IdleW, SmallW, v), smallH = Mix(IdleH, SmallH, v);
            l.W = Mix(smallW, LargeW, e) + h * Mix(9, 3, v) * (1 - e) - 5 * push;
            l.H = Mix(smallH, LargeH, e) + h * 2 * (1 - e) - 2 * push;
            l.W = Mix(l.W, 334 - 4 * push, weather.X);
            l.H = Mix(l.H, 88 - 2 * push, weather.X);
            // Reflow the text and control positions at the selected width. Keep artwork square.
            l.W *= Mix(WidthPercent, GameWidthPercent, Runtime.Limit(gameBlend.X)) / 100.0;
            l.X = (Width - l.W) * .5;
            l.Y = bottom ? FrameH - l.H - 1 : 1;
            l.Radius = Mix(Mix(smallH * .5, 38, e), 44, weather.X);
            l.ArtX = Mix(11, 24, e); l.ArtY = Mix(11, 23, e); l.ArtSize = Mix(44, 96, e);
            l.Left = Mix(l.W - 127, 27, e); l.Right = l.W - Mix(24, 27, e);
            l.BarY = Mix(48, 145, e);
            l.Center = Mix(l.W - 76, l.W * .5, Ease((e - .15) / .85));
            l.Prev = l.Center - Mix(41, 73, e);
            l.Next = l.Center + Mix(41, 73, e);
            l.ButtonY = Mix(26, 196, e) + 43 * e * (1 - e);
            l.VolY = 103;
            return l;
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            var l = MeasureIsland();
            double e = Runtime.Limit(expand.X);
            double content = Ease((Math.Max(visible.X, e) - .64) / .36) * (1 - Ease(weather.X / .45));
            double detail = Ease((e - .69) / .29);
            var box = new Rect(0, 0, l.W, l.H);
            dc.PushTransform(new TranslateTransform(l.X, l.Y));
            double footprint = Math.Max(Math.Max(e, visible.X), weather.X);
            double idleOpacity = 1 - idleTransparency / 100.0;
            double hoverOpacity = Math.Min(1, idleOpacity + .10 * Runtime.Limit(hover.X));
            // Interpolate the final alpha, so desktop transparency never compounds with game opacity.
            double normal = Mix(hoverOpacity, 1, Ease(footprint / .83));
            double blend = Runtime.Limit(gameBlend.X);
            double panelOpacity = Runtime.Limit(1 - (1 - normal) * (1 - blend) / GameOpacity);
            double mutedEdge = Ease((Mix(idleTransparency*(1-Ease(footprint/.83)), GameTransparency, blend)-35)/15);
            var rim = new Rect(.5,.5,l.W - 1,l.H - 1);
            dc.PushOpacity(panelOpacity);
            dc.DrawRoundedRectangle(Glass ? Material.Lens : Panel, null, box, l.Radius, l.Radius);
            if (Glass)
            {
                dc.DrawRoundedRectangle(Material.Reflection,null,box,l.Radius,l.Radius);
                if (IsMouseOver && hover.X>0)
                {
                    Point p=System.Windows.Input.Mouse.GetPosition(this);
                    dc.PushClip(new RectangleGeometry(box,l.Radius,l.Radius));
                    dc.PushOpacity(.58*Runtime.Limit(hover.X));
                    dc.DrawEllipse(WeatherLight,null,new Point(p.X-l.X,p.Y-l.Y),124,78);
                    dc.Pop();
                    dc.Pop();
                }
            }
            if (mutedEdge>0)
            {
                dc.PushOpacity(mutedEdge);
                dc.DrawRoundedRectangle(null, Glass ? SoftEdge : SubtlePen, rim, l.Radius, l.Radius);
                dc.Pop();
            }
            dc.Pop();
            if (!String.IsNullOrEmpty(IdleTime) && footprint<.36)
            {
                dc.PushOpacity(1-Ease(footprint/.36));
                TextAt(dc,IdleTime,l.W*.5,l.H*.5+1,15,Medium,ClockShadow,1);
                TextAt(dc,IdleTime,l.W*.5,l.H*.5,15,Medium,White,1);
                dc.Pop();
            }
            if (weather.X > .01) DrawWeather(dc, l);
            if (content > 0)
            {
                dc.PushClip(new RectangleGeometry(box, l.Radius, l.Radius));
                dc.PushOpacity(content);
                if (detail > 0)
                {
                    dc.PushOpacity(detail);
                    dc.DrawRectangle(glow, null, box);
                    dc.Pop();
                }
                RenderTrack(dc, l, e, detail);
                if (song != null) DrawPlayer(dc, l, e, detail);
                else if (detail > 0)
                {
                    dc.PushOpacity(detail);
                    Round(dc, Ghost, 25, 144, l.W - 50, 72, 22);
                    TextAt(dc, online ? "Start playing to see controls here" : "Waiting for Windows media controls", l.W * .5, 169, 15, Medium, White, 1);
                    TextAt(dc, online ? "Spotify, YouTube, SoundCloud and more" : "Pulse Island will reconnect automatically", l.W * .5, 191, 13, Normal, Dim, 1);
                    dc.Pop();
                }
                if (detail > 0) DrawVolume(dc, l, detail);
                dc.Pop();
                dc.Pop();
            }
            if (mutedEdge<1)
            {
                dc.PushOpacity((1-mutedEdge)*panelOpacity);
                dc.DrawRoundedRectangle(null, Glass ? LensEdge : BorderPen, rim, l.Radius, l.Radius);
                dc.Pop();
            }
            dc.Pop();
        }

        void RenderTrack(DrawingContext dc, Layout l, double e, double detail)
        {
            double blend = Runtime.Limit(swap.X);
            if (outgoing != null && blend < .999)
            {
                dc.PushOpacity(1 - blend);
                dc.PushTransform(new TranslateTransform(0, -6 * blend));
                DrawCover(dc, outgoing, l, e);
                DrawLabels(dc, outgoing, l, e, false);
                dc.Pop();
                dc.Pop();
            }
            dc.PushOpacity(blend);
            dc.PushTransform(new TranslateTransform(0, 6 * (1 - blend)));
            DrawCover(dc, song, l, e);
            DrawLabels(dc, song, l, e, e > .99 || hover.X > .98);
            dc.Pop();
            dc.Pop();
            if (song != null)
            {
                if (detail > 0)
                {
                    dc.PushOpacity(detail);
                    DrawWave(dc, l.W - 42, 44, 1);
                    dc.Pop();
                }
                if (e < .35)
                {
                    dc.PushOpacity(1 - Ease(e / .35));
                    DrawWave(dc, 76, 43, .56);
                    dc.Pop();
                }
            }
        }

        void DrawLabels(DrawingContext dc, Track t, Layout l, double e, bool scroll)
        {
            double x = Mix(67, 140, e);
            double titleY = Mix(22, 43, e);
            double artistY = Mix(43, 71, e);
            double w = Mix(l.W - 209, l.W - 213, e);
            Fit(dc, t == null ? "Nothing playing" : t.Title, x, titleY, Math.Max(45,w), Mix(15.6,23,e), Bold, White, scroll);
            double inset = (t == null ? 0 : 24 * (1 - Ease(e / .45)));
            Fit(dc, t == null ? "System volume" : t.Artist, x + inset, artistY,
                Math.Max(35, w + e * 40 - inset), Mix(12.5,15.2,e), Medium, Dim, scroll);
        }

        void DrawCover(DrawingContext dc, Track t, Layout l, double e)
        {
            double s = l.ArtSize, r = Mix(13, 20, e);
            var b = new Rect(l.ArtX, l.ArtY, s, s);
            var image = t == null ? null : t.Art;
            double a = t == song ? Runtime.Limit(artIn.X) : 1;
            dc.PushClip(new RectangleGeometry(b, r, r));
            if (image == null || a < 1)
            {
                dc.DrawRectangle(TrackBrush, null, b);
                dc.PushTransform(new TranslateTransform(b.X + s / 2, b.Y + s / 2));
                dc.DrawEllipse(Ink, null, new Point(), s * .415, s * .415);
                dc.DrawEllipse(Ghost, null, new Point(), s * .33, s * .33);
                dc.PushTransform(new ScaleTransform(s / 80, s / 80));
                dc.DrawGeometry(tint, null, Note);
                dc.Pop();
                dc.Pop();
            }
            if (image != null)
            {
                double scale = s / Math.Min(image.PixelWidth, image.PixelHeight) * (1.0 + .04 * (1 - a));
                double width = image.PixelWidth * scale, height = image.PixelHeight * scale;
                dc.PushOpacity(a);
                dc.DrawImage(image, new Rect(b.X + (s - width) / 2, b.Y + (s - height) / 2, width, height));
                dc.Pop();
            }
            dc.Pop();
            dc.DrawRoundedRectangle(null, BorderPen, b, r, r);
        }

        void DrawWave(DrawingContext dc, double x, double y, double scale)
        {
            double phase = AnimateBars && SystemParameters.ClientAreaAnimation ? Motion.Phase(time) : 0;
            for (int i = 0; i < 5; i++)
            {
                double h = EqualizerMotion.Height(i,phase,AnimateBars ? Runtime.Limit(playback.X) : 1)*scale;
                double w = 3.6 * scale;
                Round(dc, tint, x + (i - 2) * 6.2 * scale - w / 2, y - h / 2, w, h, w / 2);
            }
        }

        void DrawPlayer(DrawingContext dc, Layout l, double e, double detail)
        {
            double seconds = Position();
            double amount = song.Duration > 0 ? seconds / song.Duration : .0;
            double hot = song.CanSeek ? highlights[(int)Hit.Seek].X : 0;
            dc.PushOpacity(1 - Ease(e / .095) + Ease((e - .54) / .34));
            DrawLine(dc, l.Left, l.Right, l.BarY, amount, Mix(3.2, 5, e), hot, White);
            dc.Pop();
            if (detail > 0)
            {
                dc.PushOpacity(detail);
                if (time < noticeUntil)
                    TextAt(dc, notice, l.W * .5, l.BarY + 17, 12, Medium, tint, 1);
                if (song.Duration > 0)
                {
                    TextAt(dc, ClockText(seconds), l.Left, l.BarY + 17, 12.5, Medium, Dim);
                    TextAt(dc, ClockText(song.Duration), l.Right, l.BarY + 17, 12.5, Medium, Dim, 2);
                }
                else if (time >= noticeUntil)
                    TextAt(dc, song.Playing ? "Playing" : "Paused", l.Left, l.BarY + 17, 12.5, Medium, Dim);
                dc.Pop();
            }
            DrawButton(dc, l.Prev, l.ButtonY, Hit.Back, e, song.Previous || song.CanSeek);
            DrawButton(dc, l.Center, l.ButtonY, Hit.Play, e, song.CanToggle || (song.Playing ? song.CanPause : song.CanPlay));
            DrawButton(dc, l.Next, l.ButtonY, Hit.Forward, e, song.Next);
        }

        void DrawButton(DrawingContext dc, double x, double y, Hit id, double e, bool enabled)
        {
            double hot = enabled ? Runtime.Limit(highlights[(int)id].X) : 0;
            double scale = 1 + .07 * hot - .13 * (down == id ? press.X : 0);
            dc.PushTransform(new TranslateTransform(x, y));
            dc.PushTransform(new ScaleTransform(scale, scale));
            if (!enabled) dc.PushOpacity(.35);
            if (hot > 0)
            {
                dc.PushOpacity(hot);
                double r = Mix(15, 23, e);
                dc.DrawEllipse(Ghost, null, new Point(), r, r);
                dc.Pop();
            }
            if (id == Hit.Play)
            {
                double k = Ease((e - .1) / .8);
                if (k > 0)
                {
                    dc.PushOpacity(k);
                    dc.DrawEllipse(Glass ? Material.Pearl : White, Glass ? LensEdge : null, new Point(), 26 * k, 26 * k);
                    dc.Pop();
                }
                var fg = k > .52 ? Ink : White;
                double a = Runtime.Limit(playback.X);
                double size = Mix(.83, 1, e);
                dc.PushTransform(new ScaleTransform(size, size));
                if (a < 1)
                {
                    dc.PushOpacity(1 - a);
                    dc.DrawGeometry(fg, null, PlayPath);
                    dc.Pop();
                }
                if (a > 0)
                {
                    dc.PushOpacity(a);
                    double distance = 3.2 + 1.5 * a;
                    Round(dc, fg, -distance - 2.9, -10.5, 5.8, 21, 2.1);
                    Round(dc, fg, distance - 2.9, -10.5, 5.8, 21, 2.1);
                    dc.Pop();
                }
                dc.Pop();
            }
            else
            {
                double size = Mix(.74, 1.05, e);
                dc.PushTransform(new ScaleTransform(id == Hit.Back ? -size : size, size));
                dc.DrawGeometry(White, null, SkipPath);
                Round(dc, White, 6.1, -9.5, 4, 19, 1.8);
                dc.Pop();
            }
            if (!enabled) dc.Pop();
            dc.Pop();
            dc.Pop();
        }

        void DrawLine(DrawingContext dc, double x, double right, double y, double value, double h, double hot, Brush brush)
        {
            hot = Runtime.Limit(hot);
            h += 2.2 * hot;
            double width = Math.Max(1, right - x);
            double fill = Runtime.Limit(value) * width;
            Round(dc, Glass ? Material.Rail : TrackBrush, x, y - h / 2, width, h, h / 2);
            if (fill > 0) Round(dc, brush, x, y - h / 2, fill, h, h / 2);
            if (hot > 0) dc.DrawEllipse(White, null, new Point(x + fill, y), 6.2 * hot, 6.2 * hot);
        }

        void DrawVolume(DrawingContext dc, Layout l, double detail)
        {
            dc.PushOpacity(detail * (audio.Available ? 1 : .4));
            dc.PushTransform(new TranslateTransform(150, l.VolY));
            var z = .92 + highlights[(int)Hit.Speaker].X * .09;
            dc.PushTransform(new ScaleTransform(z, z));
            dc.DrawGeometry(White, null, SpeakerPath);
            if (audio.Muted || audio.Value <= 0)
            {
                dc.DrawLine(WavePen, new Point(4,-2.5), new Point(9,2.5));
                dc.DrawLine(WavePen, new Point(4,2.5), new Point(9,-2.5));
            }
            else
            {
                dc.DrawGeometry(null, WavePen, Wave1);
                if (audio.Value > .33) dc.DrawGeometry(null, WavePen, Wave2);
            }
            dc.Pop();
            dc.Pop();
            DrawLine(dc, 174, l.W - 84, l.VolY, audio.Muted ? 0 : audio.Value, 4.5, highlights[(int)Hit.Volume].X, White);
            var label = !audio.Available ? "–" : audio.Muted ? "Muted" : Math.Round(audio.Value * 100) + "%";
            TextAt(dc, label, l.W - 27, l.VolY, 13, Medium, Dim, 2);
            dc.Pop();
        }
    }
}
