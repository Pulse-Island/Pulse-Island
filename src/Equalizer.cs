using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace PulseIsland
{
    // One phase for the player, lyrics and both previews. Changing speed never jumps to another frame.
    internal sealed class EqualizerMotion
    {
        double baseTime, basePhase;
        int speed = 100;
        internal int Speed { get { return speed; } }
        internal double Phase(double now) { return basePhase + (now - baseTime)*speed/100.0; }

        internal void SetSpeed(int percent)
        {
            double now = Runtime.Now;
            basePhase = Phase(now);
            baseTime = now;
            speed = Math.Max(25,Math.Min(200,percent));
        }

        internal static double Height(int i,double phase,double playback)
        {
            return 4 + playback * (4 + 8*(.5+.5*Math.Sin(phase*8+i*1.6)) +
                7*(.5+.5*Math.Sin(phase*12-i*2.8)));
        }
    }

    internal sealed class EqualizerView : FrameworkElement
    {
        readonly EqualizerMotion motion;
        readonly DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Render)
            { Interval = TimeSpan.FromMilliseconds(33) };
        readonly SolidColorBrush brush;
        bool enabled;
        internal bool Running { get { return timer.IsEnabled; } }

        internal EqualizerView(EqualizerMotion source, SolidColorBrush color)
        {
            motion=source;
            brush=color;
            Width=20; Height=14;
            VerticalAlignment=VerticalAlignment.Center;
            IsHitTestVisible=false;
            timer.Tick += delegate { InvalidateVisual(); };
            IsVisibleChanged += delegate { Refresh(); };
            Unloaded += delegate { timer.Stop(); };
            Loaded += delegate { Refresh(); };
        }

        internal void SetBars(bool value)
        {
            enabled=value;
            Refresh();
        }

        void Refresh()
        {
            bool active = enabled && IsVisible && SystemParameters.ClientAreaAnimation;
            if (active == timer.IsEnabled) return;
            timer.IsEnabled=active;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            var phase = Running && SystemParameters.ClientAreaAnimation ? motion.Phase(Runtime.Now) : 0;
            double unit=ActualWidth/5, w=unit*.53;
            for (int i=0;i<5;i++)
            {
                double h=EqualizerMotion.Height(i,phase,1)*ActualHeight/23;
                dc.DrawRoundedRectangle(brush,null,new Rect((i+.5)*unit-w*.5,(ActualHeight-h)/2,w,h),w/2,w/2);
            }
        }
    }
}
