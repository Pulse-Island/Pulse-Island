using System;
using System.Globalization;
using System.Threading;
using System.Windows.Threading;

namespace PulseIsland
{
    internal sealed partial class Overlay
    {
        internal bool ShowTime, TwelveHour;
        internal string ClockPreview { get { return island.IdleTime; } }
        readonly DispatcherTimer clockTimer = new DispatcherTimer(DispatcherPriority.Background);
        CancellationTokenSource zoneLookup;
        City resolving;
        DateTime retryZoneAt;

        // Windows.Globalization accepts the IANA zone from city search and follows daylight saving.
        internal static string CityTime(DateTimeOffset utc, City city, bool twelveHour)
        {
            DateTime wall=utc.LocalDateTime;
            if (city!=null)
            {
                if (String.IsNullOrEmpty(city.TimeZone)) return null;
                try
                {
                    var clock=new Windows.Globalization.Calendar();
                    clock.ChangeClock("24HourClock");
                    clock.ChangeTimeZone(city.TimeZone);
                    clock.SetDateTime(utc);
                    wall=new DateTime(2000,1,1,clock.Hour,clock.Minute,0);
                }
                catch (Exception) { return null; }
            }
            return wall.ToString(twelveHour ? "h:mm tt" : "HH:mm",CultureInfo.InvariantCulture);
        }

        internal void SetClock(bool show, bool twelveHour)
        {
            ShowTime=show;
            TwelveHour=twelveHour;
            RefreshClock();
            QueueSave();
        }

        void StopClock()
        {
            clockTimer.Stop();
            if (zoneLookup!=null) zoneLookup.Cancel();
            zoneLookup=null;
            resolving=null;
        }

        void RefreshClock()
        {
            var city=island.Forecast.Location;
            if (!ShowTime || resolving!=city) { StopClock(); retryZoneAt=DateTime.MinValue; }
            resolving=city;
            var now=DateTimeOffset.UtcNow;
            string value=ShowTime ? CityTime(now,city,TwelveHour) : "";
            island.IdleTime=value ?? "--:--";
            if (settings!=null) settings.UpdateClockPreview(island.IdleTime);
            island.InvalidateVisual();
            if (!ShowTime || closing) return;
            clockTimer.Stop();
            clockTimer.Interval=TimeSpan.FromMilliseconds(60040-now.Second*1000-now.Millisecond);
            clockTimer.Start();
            if (value==null && city!=null && zoneLookup==null && now.UtcDateTime>=retryZoneAt)
                LookupZone(city);
        }

        async void LookupZone(City city)
        {
            using (var request=new CancellationTokenSource())
            {
                zoneLookup=request;
                retryZoneAt=DateTime.UtcNow.AddMinutes(10);
                try
                {
                    string zone=await WeatherApi.ResolveZone(city,request.Token);
                    if (closing || request!=zoneLookup || city!=island.Forecast.Location ||
                        CityTime(DateTimeOffset.UtcNow,new City { TimeZone=zone },false)==null) return;
                    city.TimeZone=zone;
                    SaveWeather();
                    RefreshClock();
                }
                catch (Exception) { /* Offline. Keep the placeholder until a retry succeeds. */ }
                finally { if (zoneLookup==request) zoneLookup=null; }
            }
        }
    }
}
