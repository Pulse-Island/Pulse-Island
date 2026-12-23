using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace PulseIsland
{
    internal sealed class City
    {
        public string Name { get; set; }
        public string TimeZone { get; set; }
        public string Region { get; set; }
        public string Country { get; set; }
        public double Lat { get; set; }
        public double Lon { get; set; }
        [ScriptIgnore] public string Label { get { return String.IsNullOrEmpty(Country) ? Name : Name + ", " + Country; } }
        [ScriptIgnore] public string Area { get { return String.IsNullOrEmpty(Region) || Name == Region || Region == Country ? Country : Region + ", " + Country; } }
        [ScriptIgnore] public bool Valid { get { return !String.IsNullOrWhiteSpace(Name) && Math.Abs(Lat) <= 90 && Math.Abs(Lon) <= 180; } }
    }

    internal sealed class WeatherSettings
    {
        public bool Enabled { get; set; }
        public City Location { get; set; }
        public WeatherSettings() { Enabled = true; }

        public static WeatherSettings Load(string file)
        {
            try
            {
                if (File.Exists(file))
                {
                    var value = new JavaScriptSerializer().Deserialize<WeatherSettings>(File.ReadAllText(file));
                    if (value.Location != null && !value.Location.Valid) value.Location = null;
                    return value;
                }
            }
            catch { }
            return new WeatherSettings();
        }
        public bool Save(string file)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(file, new JavaScriptSerializer().Serialize(this));
                return true;
            }
            catch { return false; }
        }
    }

    internal class Conditions
    {
        public int Temperature, Code;
        public bool Day;
        public DateTime Fetched;
        public string Description
        {
            get
            {
                switch (Code)
                {
                    case 0: return Day ? "Sunny" : "Clear";
                    case 1: return Day ? "Mostly sunny" : "Mostly clear";
                    case 2: return "Partly cloudy";
                    case 3: return "Cloudy";
                    case 45: case 48: return "Foggy";
                    case 51: case 53: case 55: return "Drizzle";
                    case 56: case 57: case 66: case 67: return "Freezing rain";
                    case 61: return "Light rain";
                    case 63: return "Rain";
                    case 65: return "Heavy rain";
                    case 71: return "Light snow";
                    case 73: case 77: return "Snow";
                    case 75: return "Heavy snow";
                    case 80: case 81: case 82: return "Showers";
                    case 85: case 86: return "Snow showers";
                    case 95: case 96: case 99: return "Thunderstorm";
                    default: return "Temperature";
                }
            }
        }
    }

    // Only explicit city searches and requests for the selected city's weather go online.
    internal static class WeatherApi
    {
        private static readonly HttpClient http = new HttpClient {
            Timeout = TimeSpan.FromSeconds(9), MaxResponseContentBufferSize = 512 * 1024
        };
        private sealed class Places { public Place[] results { get; set; } }
        private sealed class Place
        {
            public string name { get; set; }
            public string timezone { get; set; }
            public string admin1 { get; set; }
            public string country { get; set; }
            public double? latitude { get; set; }
            public double? longitude { get; set; }
        }
        private sealed class Report { public string timezone { get; set; } public Sample current { get; set; } }
        private sealed class Sample
        {
            public double? temperature_2m { get; set; }
            public int? weather_code { get; set; }
            public int? is_day { get; set; }
        }

        static async Task<T> Get<T>(string url, CancellationToken token)
        {
            using (var response = await http.GetAsync(url, token).ConfigureAwait(false))
            {
                response.EnsureSuccessStatusCode();
                var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
                return new JavaScriptSerializer().Deserialize<T>(json);
            }
        }

        internal static async Task<List<City>> Search(string name, CancellationToken token)
        {
            string url = "https://geocoding-api.open-meteo.com/v1/search?name=" +
                Uri.EscapeDataString(name.Trim()) + "&count=8&language=en&format=json";
            var found = await Get<Places>(url, token).ConfigureAwait(false);
            return (found.results ?? new Place[0]).Where(p => p.latitude.HasValue && p.longitude.HasValue)
                .Select(p => new City { Name = p.name, TimeZone = p.timezone, Region = p.admin1, Country = p.country,
                    Lat = p.latitude.Value, Lon = p.longitude.Value }).Where(c => c.Valid)
                .GroupBy(c => c.Name + "\n" + c.Area).Select(g => g.First()).Take(5).ToList();
        }

        // Old saved cities predate the timeZone field. Resolve once when the clock is enabled.
        internal static async Task<string> ResolveZone(City city, CancellationToken token)
        {
            string url = String.Format(CultureInfo.InvariantCulture,
                "https://api.open-meteo.com/v1/forecast?latitude={0:F4}&longitude={1:F4}&timezone=auto&forecast_days=1&current=temperature_2m",
                city.Lat, city.Lon);
            return (await Get<Report>(url,token).ConfigureAwait(false)).timezone;
        }

        internal static async Task<Conditions> Fetch(City city, CancellationToken token)
        {
            string url = String.Format(CultureInfo.InvariantCulture,
                "https://api.open-meteo.com/v1/forecast?latitude={0:F4}&longitude={1:F4}&current=temperature_2m,weather_code,is_day&forecast_days=1",
                city.Lat, city.Lon);
            var report = await Get<Report>(url, token).ConfigureAwait(false);
            var sample = report.current;
            if (sample == null || !sample.temperature_2m.HasValue || !sample.weather_code.HasValue || !sample.is_day.HasValue)
                throw new InvalidDataException("Missing conditions.");
            return new Conditions { Temperature = (int)Math.Round(sample.temperature_2m.Value, MidpointRounding.AwayFromZero),
                Code = sample.weather_code.Value, Day = sample.is_day == 1, Fetched = DateTime.UtcNow };
        }
    }
}
