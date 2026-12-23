using System;
using System.Threading;
using System.Windows;
using System.Windows.Media;

namespace PulseIsland
{
    internal partial class Island
    {
        private readonly Spring weather = new Spring();
        internal WeatherSettings Forecast = new WeatherSettings();
        internal event Action PickCityRequested;
        internal bool WeatherOpen { get { return weather.Goal > 0; } }
        internal bool Idle { get { return !expanded && visible.X < .04 && weather.X < .04 && expand.X < .04 && (sourceFocused || song == null || !song.Playing); } }
        private City seenCity;
        private Conditions conditions;
        private CancellationTokenSource forecastRequest;
        private DateTime nextUpdate;
        private bool offline;
        private double cardChanged;

        internal void ClickBody()
        {
            if (!expanded && Forecast.Enabled && visible.X < .55 && (song == null || !song.Playing))
                OpenWeather();
            else Toggle(!expanded);
        }

        internal void CancelWeather()
        {
            if (forecastRequest != null)
            {
                forecastRequest.Cancel();
                forecastRequest = null;
            }
        }

        internal void OpenWeather()
        {
            if (!Forecast.Enabled || (song != null && song.Playing)) return;
            if (Forecast.Location == null)
            {
                if (PickCityRequested != null) PickCityRequested();
                return;
            }
            if (seenCity != Forecast.Location)
            {
                CancelWeather();
                seenCity = Forecast.Location;
                conditions = null;
                offline = false;
            }
            visible.Goal = expand.Goal = 0;
            expanded = true;
            weather.Goal = 1;
            leftHeld = Held(1); rightHeld = Held(2); escapeHeld = Held(27);
            leaveAt = 0;
            cardChanged = changedAt = Runtime.Now;
            if (conditions == null || offline || DateTime.UtcNow >= nextUpdate) RefreshWeather();
            Wake();
        }

        async void RefreshWeather()
        {
            if (!WeatherOpen || !Forecast.Enabled || forecastRequest != null || seenCity == null) return;
            var request = new CancellationTokenSource();
            forecastRequest = request;
            offline = false;
            try
            {
                var report = await WeatherApi.Fetch(seenCity, request.Token);
                if (request.IsCancellationRequested || !WeatherOpen) return;
                conditions = report;
                nextUpdate = report.Fetched.AddMinutes(10);
            }
            catch (Exception)
            {
                if (request.IsCancellationRequested) return;
                offline = true;
                nextUpdate = DateTime.UtcNow.AddMinutes(1);
                if (conditions != null && DateTime.UtcNow - conditions.Fetched > TimeSpan.FromHours(2)) conditions = null;
            }
            finally
            {
                if (forecastRequest == request)
                {
                    forecastRequest = null;
                    cardChanged = changedAt = Runtime.Now;
                    leaveAt = 0;
                    Wake();
                }
                request.Dispose();
            }
        }

        static readonly Geometry CloudShape = Shape("M -17,11 C -30,11 -33,-7 -20,-11 C -16,-28 8,-28 12,-13 C 31,-15 33,11 18,11 Z");
        static readonly Geometry Crescent = Shape("M 8,-16 C -15,-22 -23,11 -2,17 C 7,20 16,13 17,5 C 3,10 -5,-8 8,-16 Z");
        static readonly Geometry Bolt = Shape("M 1,-4 L -8,12 L -1,12 L -4,23 L 9,6 L 2,6 L 6,-4 Z");
        static readonly Brush Gold = Solid(255,201,91), Snow = Solid(214,237,255);
        static readonly Brush CloudFill = Frozen(new LinearGradientBrush(Color.FromRgb(255,255,255), Color.FromRgb(191,211,240), 82));
        static readonly Brush SunFill = Frozen(new LinearGradientBrush(Color.FromRgb(255,235,154), Color.FromRgb(254,165,55), 70));
        static readonly Pen DropPen = PenFor(Solid(120,186,255), 2.8);
        static readonly Pen FogPen = PenFor(Solid(189,206,227), 2.6);
        static readonly Pen BeamPen = PenFor(Gold, 2.9);
        static readonly Brush WeatherLight = Frozen(new RadialGradientBrush(Color.FromArgb(65,102,163,246),Color.FromArgb(0,102,163,246)));
        static readonly Brush SunLight = Frozen(new RadialGradientBrush(Color.FromArgb(55,255,178,69),Color.FromArgb(0,255,178,69)));

        void SkyIcon(DrawingContext dc, int code, bool day, double t)
        {
            bool snow = (code >= 71 && code <= 77) || code == 85 || code == 86;
            bool wet = (code >= 51 && code <= 67) || (code >= 80 && code <= 82);
            bool fog = code == 45 || code == 48;
            bool lightning = code >= 95;
            bool mixed = code == 1 || code == 2;
            if (code == 0 || mixed)
            {
                dc.PushTransform(new TranslateTransform(mixed ? 10 : 0, mixed ? -10 : 0));
                if (mixed) dc.PushTransform(new ScaleTransform(.76,.76));
                if (day)
                {
                    dc.PushTransform(new RotateTransform((t * 5) % 360));
                    dc.DrawEllipse(SunFill, null, new Point(), 15.5, 15.5);
                    for (int i = 0; i < 10; i++)
                    {
                        double u = .2 * i * Math.PI;
                        dc.DrawLine(BeamPen,new Point(20 * Math.Cos(u),20 * Math.Sin(u)),new Point(24.5 * Math.Cos(u),24.5 * Math.Sin(u)));
                    }
                    dc.Pop();
                }
                else
                {
                    dc.DrawGeometry(Snow, null, Crescent);
                    dc.DrawEllipse(White, null, new Point(14,-9), 1.7,1.7);
                    dc.DrawEllipse(White, null, new Point(6,-4), 1,1);
                }
                if (mixed) dc.Pop();
                dc.Pop();
            }
            if (code == 0) return;
            dc.PushTransform(new TranslateTransform(Math.Sin(t * 1.65) * 1.5 - (mixed ? 3 : 0),
                (mixed ? 11 : (wet || snow || lightning || fog) ? -3 : 6) + Math.Cos(t * 1.5) * 1.25));
            if (mixed) dc.PushTransform(new ScaleTransform(.84,.84));
            dc.DrawGeometry(CloudFill, null, CloudShape);
            if (mixed) dc.Pop();
            dc.Pop();
            if (fog)
            {
                dc.DrawLine(FogPen, new Point(-18,14), new Point(12,14));
                dc.DrawLine(FogPen, new Point(-10,20), new Point(20,20));
            }
            if (lightning) dc.DrawGeometry(Gold, null, Bolt);
            if (wet || snow)
            {
                for (int i = -1; i <= 1; i++)
                {
                    double p = (t * (snow ? .68 : 1.3) + .55 + i * .29) % 1;
                    double y = 10 + p * 10, x = i * 12 - (wet ? p * 3 : Math.Sin(5 * p));
                    dc.PushOpacity(.4 + .6 * Math.Sin(Math.PI * p));
                    if (wet) dc.DrawLine(DropPen, new Point(x,y),new Point(x-2,y+4.4));
                    else dc.DrawEllipse(Snow,null,new Point(x,y),2.1,2.1);
                    dc.Pop();
                }
            }
        }

        void DrawWeather(DrawingContext dc, Layout l)
        {
            double progress = Runtime.Limit(weather.X);
            double alpha = Ease((progress - .54) / .46);
            if (alpha <= 0 || seenCity == null) return;
            double t = SystemParameters.ClientAreaAnimation ? time : 0;
            bool day = conditions == null || conditions.Day;
            int code = conditions == null ? 2 : conditions.Code;
            string detail = seenCity.Label;
            string title = conditions == null ? (offline ? "Weather unavailable" : "Checking weather…") : conditions.Description;
            if (offline) detail = conditions == null ? "Click to close, then reopen to retry" :
                detail + "   ·   " + conditions.Fetched.ToLocalTime().ToString("HH:mm");
            double reveal = SystemParameters.ClientAreaAnimation ? Ease((time - cardChanged) * 4.5) : 1;
            dc.PushClip(new RectangleGeometry(new Rect(0,0,l.W,l.H),l.Radius,l.Radius));
            dc.PushOpacity(alpha);
            dc.DrawEllipse(day && code == 0 ? SunLight : WeatherLight, null, new Point(54,l.H/2), 126,93);
            dc.PushTransform(new TranslateTransform(54,l.H * .5));
            dc.PushTransform(new ScaleTransform(.84 + progress * .16, .84 + progress * .16));
            SkyIcon(dc,code,day,t);
            dc.Pop();
            dc.Pop();
            dc.PushOpacity(.4 + .6 * reveal);
            dc.PushTransform(new TranslateTransform(0, 3 * (1 - reveal)));
            double first = l.H * .5 - 11.5;
            string value = conditions == null ? "" : conditions.Temperature + "°C";
            double size = 21;
            double space = l.W - 122;
            while (size > 16 && Label(title,size,Bold,White).Width + 8 + Label(value,size,Medium,White).Width > space) size--;
            double tempSize = Label(value,size,Medium,White).Width;
            Fit(dc,title,100,first,Math.Max(20,space - tempSize - 7),size,Bold,White,false);
            if (conditions != null)
                TextAt(dc,value,Math.Min(108 + Label(title,size,Bold,White).Width, 100 + space - tempSize),first,size,Medium,White);
            Fit(dc,detail,100,first + 25,Math.Max(35, space - 3),14,Medium,Dim,progress > .99);
            dc.Pop();
            dc.Pop();
            dc.Pop();
            dc.Pop();
        }
    }
}
