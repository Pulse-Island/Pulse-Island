using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace PulseIsland
{
    internal sealed class LyricCard : Border
    {
        readonly StackPanel rows = new StackPanel();
        readonly StackPanel header = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0,0,0,4) };
        readonly TextBlock label = new TextBlock { FontSize = 11,
            FontWeight = FontWeights.Bold, Margin = new Thickness(6,0,0,0) };
        readonly Grid viewport = new Grid { ClipToBounds = true };
        readonly StackPanel textRows = new StackPanel();
        readonly TranslateTransform shift = new TranslateTransform();
        readonly SolidColorBrush accent = new SolidColorBrush(Color.FromRgb(169,199,255));
        readonly SolidColorBrush upcoming = new SolidColorBrush(Color.FromRgb(209,222,255));
        internal readonly EqualizerView Wave;

        internal LyricCard(EqualizerMotion motion = null)
        {
            SetSurface(Overlay.DefaultLyricTransparency,false,false);
            BorderThickness = new Thickness(1);
            CornerRadius = new CornerRadius(18);
            Padding = new Thickness(17,12,17,14);
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            Wave = new EqualizerView(motion ?? new EqualizerMotion(),accent);
            header.Children.Add(Wave);
            label.Foreground=accent;
            header.Children.Add(label);
            rows.Children.Add(header);
            textRows.RenderTransform = shift;
            viewport.Children.Add(textRows);
            rows.Children.Add(viewport);
            Child = rows;
        }

        internal void SetSurface(int transparency,bool game,bool glass)
        {
            header.Visibility=game ? Visibility.Collapsed : Visibility.Visible;
            double opacity=game ? 0 : 1-transparency/100.0;
            // Keep the text independent of both surface brushes, including at the endpoints.
            Brush fill=glass ? Material.OpaqueLens.Clone() : new SolidColorBrush(Color.FromRgb(12,14,21));
            Brush edge=transparency>=50 ? new SolidColorBrush(glass ? Color.FromRgb(67,79,103) : Color.FromRgb(30,33,42))
                : glass ? (Brush)Material.Rim.Clone() : new SolidColorBrush(Color.FromArgb(44,255,255,255));
            fill.Opacity=edge.Opacity=opacity;
            Background=game ? null : fill;
            BorderBrush=game ? null : edge;
            rows.Effect=opacity<.65 || glass ? Material.Shadow : null;
        }

        internal void SetBars(bool enabled) { Wave.SetBars(enabled); }

        internal void SetAccent(Color color)
        {
            // The cover can arrive after the lyrics. Update the shared brushes in place.
            if (accent.Color==color) return;
            accent.Color=color;
            upcoming.Color=Color.FromRgb((byte)((color.R+255)/2),(byte)((color.G+255)/2),(byte)((color.B+255)/2));
        }

        internal void RenderLines(IEnumerable<string> lines, int size, bool estimate, bool animate)
        {
            // Keep the header fixed. Scroll the outgoing line and the new rows as a single unit.
            label.Text = estimate ? "LYRICS   ·   APPROXIMATE" : "LYRICS";
            var prior = textRows.Children.Count == 0 ? null : (TextBlock)textRows.Children[0];
            bool scroll = animate && IsVisible && SystemParameters.ClientAreaAnimation && prior != null;
            double travel = scroll ? Math.Max(1,prior.ActualHeight + prior.Margin.Top) : 0;
            textRows.Children.Clear();
            if (viewport.Children.Count > 1) viewport.Children.RemoveAt(1);
            shift.BeginAnimation(TranslateTransform.YProperty,null);
            textRows.BeginAnimation(OpacityProperty,null);
            int i = 0;
            foreach (string text in lines)
            {
                double font = i == 0 ? size : Math.Round(size * .87);
                double height = Math.Ceiling(font * 1.37);
                textRows.Children.Add(new TextBlock { Text = text, FontSize = font, FontFamily = new FontFamily("Segoe UI"),
                    FontWeight = i == 0 ? FontWeights.SemiBold : FontWeights.Normal, Foreground = i==0 ? accent : upcoming,
                    Opacity = i == 0 ? 1 : .75 - (i-1)*.08, Margin = new Thickness(0,3,0,0),
                    TextWrapping = TextWrapping.Wrap, LineHeight = height, LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                    MaxHeight = height * 2, TextTrimming = TextTrimming.CharacterEllipsis });
                i++;
            }
            if (!scroll) return;
            var outgoing = new Canvas { RenderTransform = shift, IsHitTestVisible = false };
            prior.Width = Math.Max(1,prior.ActualWidth);
            Canvas.SetTop(prior,-travel);
            outgoing.Children.Add(prior);
            viewport.Children.Add(outgoing);
            var slide = new DoubleAnimation(travel,0,TimeSpan.FromMilliseconds(310)) {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }, FillBehavior = FillBehavior.Stop };
            slide.Completed += delegate { viewport.Children.Remove(outgoing); };
            shift.BeginAnimation(TranslateTransform.YProperty,slide);
            outgoing.BeginAnimation(OpacityProperty,new DoubleAnimation(1,0,TimeSpan.FromMilliseconds(205)));
            textRows.BeginAnimation(OpacityProperty,new DoubleAnimation(.63,1,TimeSpan.FromMilliseconds(260)) {
                FillBehavior = FillBehavior.Stop });
        }
    }

    internal sealed partial class Overlay
    {
        readonly DispatcherTimer lyricClock = new DispatcherTimer(DispatcherPriority.Background) {
            Interval = TimeSpan.FromMilliseconds(120) };
        CancellationTokenSource lyricRequest;
        string lyricQuery;
        LyricSheet sheet;
        double retryAfter;
        Window lyricWindow;
        LyricCard lyricCard;
        IntPtr lyricHandle;
        const int NotRendered = -2, MusicBreak = -1;
        int renderedLine = NotRendered, renderedSize, renderedCount;
        bool renderedEstimate;
        bool placedForExpanded;
        internal string LyricStatus { get; private set; }

        void InitLyrics()
        {
            lyricClock.Tick += delegate { DrawLyrics(); };
            island.IdleChanged += UpdateLyrics;
            island.GamingChanged += RefreshLyricSurface;
            IsVisibleChanged += delegate { UpdateLyrics(); };
            SetLyricStatus(LyricsEnabled ? "Waiting for playback" : "Lyrics are off");
        }

        void SetLyricStatus(string status)
        {
            if (status == LyricStatus) return;
            LyricStatus = status;
            if (settings != null) settings.SetLyricStatus(status);
        }

        void HideLyrics()
        {
            if (lyricWindow != null && lyricWindow.IsVisible) lyricWindow.Hide();
            renderedLine = NotRendered;
        }

        void CancelLyrics(bool hide = true)
        {
            if (lyricRequest != null)
            {
                lyricRequest.Cancel();
                lyricRequest = null;
            }
            lyricClock.Stop();
            if (hide) HideLyrics();
        }

        void CloseLyrics()
        {
            CancelLyrics();
            if (lyricWindow != null) lyricWindow.Close();
            lyricWindow = null;
        }

        void RefreshLyricSurface()
        {
            if (lyricCard==null) return;
            lyricCard.SetSurface(LyricTransparency,island.Gaming,Glass);
            PlaceLyrics();
        }

        void FadeLyrics(bool held)
        {
            if (lyricWindow!=null && lyricWindow.IsVisible)
                lyricWindow.Opacity=held ? .12 : 1;
        }

        void RefreshLyricBars()
        {
            if (lyricCard == null) return;
            lyricCard.SetAccent(PlayerTint);
            lyricCard.SetBars(AnimateBars && island.CurrentTrack != null && island.CurrentTrack.Playing);
        }

        void UpdateLyrics()
        {
            if (closing) return;
            var track = island.CurrentTrack;
            if (settings!=null) settings.SetAccent(PlayerTint);
            bool video = LyricLookup.IsVideo(track);
            bool enabled = LyricsEnabled && IsVisible && track!=null && !video;
            var key = enabled ? LyricLookup.Query(track) : null;
            bool music = enabled && LyricLookup.IsMusic(track);
            if (key != lyricQuery)
            {
                CancelLyrics(!music);
                lyricQuery = key;
                sheet = null;
                retryAfter = 0;
            }
            if (!enabled || !island.LyricsActive)
            {
                CancelLyrics();
                SetLyricStatus(!LyricsEnabled ? "Lyrics are off" : video ? "Video playback" :
                    track==null || !IsVisible ? "Waiting for playback" : "Hidden while the island is idle");
                return;
            }
            if (!track.Playing)
            {
                lyricClock.Stop();
                SetLyricStatus("Playback paused");
            }
            else if (key==null) SetLyricStatus("Waiting for a title, artist and duration");
            else if (sheet!=null) SetLyricStatus(sheet.Status);
            else if (Runtime.Now < retryAfter) SetLyricStatus("LRCLIB unavailable · will retry");
            else if (lyricRequest==null) LoadLyrics(key,track.Duration);
            if (!music && (sheet==null || !sheet.Matched)) { HideLyrics(); return; }
            if (track.Playing && sheet!=null && sheet.Lines.Length>0 && !lyricClock.IsEnabled) lyricClock.Start();
            RefreshLyricBars();
            DrawLyrics();
        }

        async void LoadLyrics(string key, double duration)
        {
            using (var request = new CancellationTokenSource())
            {
                lyricRequest = request;
                SetLyricStatus("Searching LRCLIB…");
                try
                {
                    // Ignore brief Windows metadata changes and fast skips.
                    await Task.Delay(600,request.Token);
                    var result = await LyricLookup.Find(key,duration,request.Token);
                    if (request != lyricRequest || closing) return;
                    sheet = result;
                    UpdateLyrics();
                }
                catch (Exception)
                {
                    if (request != lyricRequest || request.IsCancellationRequested || closing) return;
                    retryAfter = Runtime.Now + 120;
                    SetLyricStatus("LRCLIB unavailable · will retry");
                }
                finally { if (lyricRequest == request) lyricRequest = null; }
            }
        }

        void DrawLyrics()
        {
            if (closing || !IsVisible || !LyricsEnabled || !island.LyricsActive) return;
            int index = sheet==null ? MusicBreak : sheet.Current(island.PlaybackSeconds);
            bool estimated = sheet!=null && sheet.Estimated;
            if (index == renderedLine && renderedCount == LyricLines && renderedSize == LyricSize && estimated == renderedEstimate)
            {
                if (placedForExpanded != island.Expanded) PlaceLyrics();
                return;
            }
            if (lyricWindow == null)
            {
                lyricCard = new LyricCard(Motion);
                RefreshLyricSurface();
                RefreshLyricBars();
                lyricWindow = new Window { Title = "Pulse Island lyrics", Owner = this, ShowActivated = false,
                    WindowStyle = WindowStyle.None, ShowInTaskbar = false, ResizeMode = ResizeMode.NoResize,
                    Topmost = true, Focusable = false, IsHitTestVisible = false, AllowsTransparency = true,
                    Background = Brushes.Transparent, Content = lyricCard,
                    WindowStartupLocation = WindowStartupLocation.Manual, Left = Left, Top = Top, Width = 380 };
                lyricHandle = new WindowInteropHelper(lyricWindow).EnsureHandle();
                const int clickThrough = 0x20;
                SetWindowLong(lyricHandle, ExtendedStyle,
                    (GetWindowLong(lyricHandle,ExtendedStyle) | ToolWindow | NoActivate | clickThrough) & ~AppWindow);
                lyricWindow.DpiChanged += delegate { OnUi(PlaceLyrics); };
            }
            IEnumerable<string> lines = index==MusicBreak ? new [] { "♫" } :
                sheet.Lines.Skip(index).TakeWhile(l => l.Text.Length > 0).Take(LyricLines).Select(l => l.Text);
            lyricCard.RenderLines(lines,LyricSize,estimated,index!=renderedLine && renderedLine!=NotRendered);
            renderedLine = index;
            renderedEstimate = estimated;
            renderedSize = LyricSize;
            renderedCount = LyricLines;
            PlaceLyrics();
            if (!lyricWindow.IsVisible)
            {
                lyricWindow.Opacity=(GetAsyncKeyState(0x12) & 0x8000)!=0 ? .12 : 1;
                lyricWindow.Show();
                passTimer.Start();
                PlaceLyrics();
            }
        }

        void PlaceLyrics()
        {
            if (lyricWindow == null || closing || renderedLine == NotRendered) return;
            var display = Display();
            if (display == null) return;
            var area = display.WorkingArea;
            double dpi = DisplayScale();
            int margin = (int)Math.Round(18*dpi);
            int column = LyricSlot % 3;
            bool lower = LyricSlot >= 3;
            placedForExpanded = island.Expanded;
            int center = area.Left + area.Width / 2;
            int gap = CurrentDistance(display);
            double scaleNow = Math.Max(PixelScale(), island.GameSize*dpi/100.0);
            int islandHalf = (int)Math.Ceiling(Island.LargeW*.5*scaleNow*Math.Max(NormalWidth,GameWidth)/100);
            int islandHeight = (int)Math.Ceiling((placedForExpanded ? Island.LargeH : Island.SmallH)*scaleNow);
            int islandTop = bottom ? area.Bottom - gap - islandHeight : display.Bounds.Top + gap;
            int islandBottom = islandTop + islandHeight;
            double sideSpace = area.Width*.5 - 2*margin - islandHalf;
            double width = Math.Min(500,198+10*LyricSize);
            if (column!=1 && bottom==lower && sideSpace>=250*dpi) width = Math.Min(width,Math.Floor(sideSpace/dpi));
            width = Math.Min(width, Math.Max(1,(area.Width-2*margin)/dpi));

            // Measure after wrapping so that extra lines grow upward at the bottom edge.
            double limit = Math.Max(1,(area.Height-2*margin)/dpi);
            lyricCard.Measure(new Size(width,limit));
            double height = Math.Min(limit,Math.Ceiling(lyricCard.DesiredSize.Height));
            int w = (int)Math.Round(width*dpi), h = (int)Math.Round(height*dpi);
            int x = column==0 ? area.Left+margin : column==1 ? center-w/2 : area.Right-margin-w;
            int y = lower ? area.Bottom-margin-h : area.Top+margin;
            // Keep the card clear of an expanded player or a large custom edge offset.
            if (x < center+islandHalf+margin && x+w > center-islandHalf-margin &&
                y < islandBottom+margin && y+h > islandTop-margin)
            {
                int above = islandTop-margin-h, below = islandBottom+margin;
                if (above>=area.Top+margin && (lower || below+h>area.Bottom-margin)) y=above;
                else if (below+h<=area.Bottom-margin) y=below;
            }
            lyricWindow.Width = width;
            lyricWindow.Height = height;
            IntPtr after = settings != null && settings.IsVisible ? new WindowInteropHelper(settings).Handle : Above;
            SetWindowPos(lyricHandle,after,x,y,0,0,NoSize|NoActivatePosition|NoOwnerOrder);
        }
    }
}
