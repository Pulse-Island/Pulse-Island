using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace PulseIsland
{
    internal sealed class LyricSheet
    {
        internal sealed class Line
        {
            public double At;
            public string Text;
        }

        static readonly Regex Stamp = new Regex(@"\[(\d{1,3}):([0-5]\d)(?:[.:](\d{1,3}))?\]");
        internal Line[] Lines = new Line[0];
        internal string Status;
        internal bool Estimated, Instrumental;
        internal bool Matched { get { return Instrumental || Lines.Length!=0; } }
        static readonly Regex BreakTag = new Regex(@"(?i)^\s*[\[(]?\s*(?:instrumental(?: break| interlude)?|music|interlude|solo|guitar solo|[♪♫♬♩\s]+)\s*[\])]?\s*$");

        static string Normalize(string text)
        {
            return BreakTag.IsMatch(text) ? "" : text;
        }

        internal static LyricSheet Parse(string timed, string plain, double duration)
        {
            var lines = new List<Line>();
            if (!String.IsNullOrWhiteSpace(timed))
            {
                int offset;
                Int32.TryParse(Regex.Match(timed, @"(?i)\[offset:\s*([+-]?\d+)\]").Groups[1].Value, out offset);
                foreach (string row in timed.Split('\n'))
                {
                    var stamps = Stamp.Matches(row);
                    if (stamps.Count == 0) continue;
                    string text = Normalize(Stamp.Replace(row, "").Trim());
                    foreach (Match stamp in stamps)
                    {
                        double seconds = 60 * Int32.Parse(stamp.Groups[1].Value) + Int32.Parse(stamp.Groups[2].Value)
                            + (Int32.Parse(stamp.Groups[3].Value.PadRight(3,'0')) - (double)offset) / 1000;
                        lines.Add(new Line { At = seconds, Text = text });
                    }
                }
            }
            if (lines.Count>0 && lines.All(l => l.Text.Length==0) && String.IsNullOrWhiteSpace(plain))
                return new LyricSheet { Status = "Instrumental track", Instrumental = true };
            if (lines.Any(l => l.Text.Length > 0))
            {
                // Some recordings put the backing vocal on a second row at the same time.
                return new LyricSheet { Status = "Synced with playback", Lines = lines.GroupBy(l => l.At)
                    .OrderBy(g => g.Key).Select(g => new Line { At = g.Key,
                        Text = String.Join("  ", g.Select(l => l.Text).Where(s => s.Length > 0).Distinct()) }).ToArray() };
            }
            var words = (plain ?? "").Split('\n').Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();
            if (words.Length == 0) return new LyricSheet { Status = "No lyrics found for this track" };
            return new LyricSheet { Status = "Plain lyrics · approximate timing", Estimated = true,
                Lines = words.Select((s,i) => new Line { At = i * duration / words.Length, Text = Normalize(s) }).ToArray() };
        }

        internal int Current(double seconds)
        {
            int left = 0, right = Lines.Length;
            while (left < right)
            {
                int mid = (left + right) / 2;
                if (Lines[mid].At <= seconds) left = mid + 1;
                else right = mid;
            }
            if (left==0 || Lines[left-1].Text.Length==0) return -1;
            // Some timed files omit blank cues during a long instrumental section.
            if (!Estimated && seconds-Lines[left-1].At >= 8 &&
                (left==Lines.Length || Lines[left].At-Lines[left-1].At>=12)) return -1;
            return left - 1;
        }
    }

    internal static class LyricLookup
    {
        static readonly Regex Browser = new Regex(@"(?i)chrome|firefox|edge|brave|opera|vivaldi|youtube|browser|308046b0af4a39cb");
        static readonly Regex MusicLabel = new Regex(@"(?i)(?:\bofficial (?:music video|audio|lyric video|visuali[sz]er)\b|\b(?:lyrics?|music video|lyric video|instrumental)\s*[\])]\s*$)");

        // A browser can label both a regular video and a music video as video.
        // Require a music-specific signal or a catalog match before showing notes.
        internal static bool IsMusic(Track track)
        {
            if (track==null) return false;
            string app = track.App+" "+track.Key;
            if (track.MediaType==Windows.Media.MediaPlaybackType.Image) return false;
            if (track.MediaType!=Windows.Media.MediaPlaybackType.Video &&
                Regex.IsMatch(app,@"(?i)spotify|soundcloud|youtube music|youtubemusic|deezer|tidal|applemusic")) return true;
            if (Browser.IsMatch(app))
                return MusicLabel.IsMatch(track.Title) || Regex.IsMatch(track.Artist,@"(?i)(?: - Topic|VEVO)$") ||
                    (track.MediaType==Windows.Media.MediaPlaybackType.Music && !String.IsNullOrEmpty(track.Album));
            return track.MediaType==Windows.Media.MediaPlaybackType.Music;
        }

        internal static bool IsVideo(Track track)
        {
            return track!=null && (track.MediaType==Windows.Media.MediaPlaybackType.Image ||
                (track.MediaType==Windows.Media.MediaPlaybackType.Video && !Browser.IsMatch(track.App+" "+track.Key)));
        }

        static readonly HttpClient Client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false,
            UseCookies = false }) { Timeout = TimeSpan.FromSeconds(12), MaxResponseContentBufferSize = 1024 * 1024 };

        static LyricLookup()
        {
            Client.DefaultRequestHeaders.UserAgent.ParseAdd("PulseIsland/" + typeof(App).Assembly.GetName().Version.ToString(3)
                + " (https://github.com/Jofniy/Pulse-Island)");
        }

        sealed class Record
        {
            public string syncedLyrics { get; set; }
            public string plainLyrics { get; set; }
            public bool instrumental { get; set; }
        }

        internal static string Query(Track track)
        {
            if (track == null || !(track.Duration >= 1 && track.Duration <= 3600) ||
                String.IsNullOrWhiteSpace(track.Title) || track.Title == track.App) return null;
            string title = track.Title.Trim(), artist = (track.Artist ?? "").Trim();
            // Video sessions often list the uploader instead of the performer.
            string app = (track.App + " " + track.Key).ToLowerInvariant();
            if (Browser.IsMatch(app) || app.Contains("soundcloud"))
            {
                title = Regex.Replace(title, @"(?i)\s*[\[(]\s*(?:official\s+)?(?:(?:music|lyric|lyrics)\s+)?(?:video|audio|lyrics?|visuali[sz]er)(?:\s+HD)?\s*[\])]\s*$", "").Trim();
                var parts = Regex.Split(title, @"\s+[-–—]\s+");
                if (parts.Length == 2) { artist = parts[0].Trim(); title = parts[1].Trim(); }
                artist = Regex.Replace(artist, @"(?i)(?:\s+-\s+Topic|\s*VEVO)$", "").Trim();
            }
            if (title.Length == 0 || artist.Length == 0 || artist == track.App || title.Length > 300 || artist.Length > 200)
                return null;
            return "track_name=" + Uri.EscapeDataString(title) + "&artist_name=" + Uri.EscapeDataString(artist)
                + "&duration=" + Math.Round(track.Duration).ToString(CultureInfo.InvariantCulture);
        }

        internal static async Task<LyricSheet> Find(string query, double duration, CancellationToken token)
        {
            using (var response = await Client.GetAsync("https://lrclib.net/api/get?" + query,token).ConfigureAwait(false))
            {
                if (response.StatusCode == HttpStatusCode.NotFound)
                    return new LyricSheet { Status = "No lyrics found for this track" };
                response.EnsureSuccessStatusCode();
                var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
                var record = new JavaScriptSerializer().Deserialize<Record>(json);
                if (record.instrumental) return new LyricSheet { Status = "Instrumental track", Instrumental = true };
                return LyricSheet.Parse(record.syncedLyrics, record.plainLyrics, duration);
            }
        }
    }
}
