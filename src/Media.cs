using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Foundation;
using Windows.Media.Control;
using Windows.Storage.Streams;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Manager = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
using Status = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;

namespace PulseIsland
{
    internal static class Runtime
    {
        public static readonly Stopwatch Clock = Stopwatch.StartNew();
        public static double Now { get { return Clock.Elapsed.TotalSeconds; } }

        // Works with the split WinMetadata files shipped with Windows, without an SDK.
        public static async Task<T> Read<T>(IAsyncOperation<T> operation)
        {
            var result = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            operation.Completed = (op, status) => {
                try { result.TrySetResult(op.GetResults()); }
                catch (Exception ex) { result.TrySetException(ex); }
            };
            if (await Task.WhenAny(result.Task, Task.Delay(3500)).ConfigureAwait(false) != result.Task)
            {
                try { operation.Cancel(); } catch { }
                throw new TimeoutException();
            }
            return await result.Task.ConfigureAwait(false);
        }

        public static double Limit(double x, double max = 1.0)
        {
            return Double.IsNaN(x) ? 0 : Math.Max(0, Math.Min(max, x));
        }
    }

    internal sealed class Track
    {
        public string Key = "", App = "", Title = "", Artist = "", Album = "";
        public Session Player;
        public Windows.Media.MediaPlaybackType? MediaType;
        public bool Playing, CanSeek, CanPlay, CanPause, CanToggle, Next, Previous;
        public double Start, Duration, Position, Stamp, Rate = 1, SeekMin, SeekMax;
        public long ReportPosition, ReportTime;
        public BitmapSource Art;
        public Color Tint = Color.FromRgb(140, 180, 255);
        public string Identity { get { return Key + "\n" + Title + "\n" + Artist + "\n" + Album; } }
        public double At(double now)
        {
            return Runtime.Limit(Position + (Playing ? Math.Max(0, now - Stamp) * Rate : 0), Duration);
        }
        public Track Copy() { return (Track)MemberwiseClone(); }
    }

    internal sealed class Source
    {
        public string Key, Label;
        public bool Playing;
    }

    internal enum ActionType { Toggle, Previous, Next, Seek }

    // All session enumeration, metadata I/O and thumbnail decoding happen off the UI thread.
    internal sealed class MediaService : IDisposable
    {
        private Manager manager;
        private Session watched;
        private string watchKey;
        private readonly SemaphoreSlim wake = new SemaphoreSlim(0, 1);
        private volatile bool closed;
        private volatile string pinned;
        private Track last;
        private int refreshArt;
        private int refreshPlayer;
        private double coverRetry;
        private double lastEmpty;
        public event Action<Track, Source[], bool> Changed;
        public event Action<string> Notice;
        public string Pinned { get { return pinned; } set { pinned = value; Signal(); } }

        public void Start() { Task.Run((Func<Task>)Run); }
        public void Signal()
        {
            try { if (wake.CurrentCount == 0) wake.Release(); } catch (SemaphoreFullException) { }
        }
        private void PlayersChanged(Manager sender, SessionsChangedEventArgs args)
        {
            Interlocked.Exchange(ref refreshPlayer, 1);
            Signal();
        }
        private void CurrentChanged(Manager sender, CurrentSessionChangedEventArgs args) { Signal(); }
        private void StateChanged(Session sender, PlaybackInfoChangedEventArgs args) { Signal(); }
        private void TimelineChanged(Session sender, TimelinePropertiesChangedEventArgs args) { Signal(); }
        private void PropertiesChanged(Session sender, MediaPropertiesChangedEventArgs args)
        {
            Interlocked.Exchange(ref refreshArt, 1);
            Signal();
        }

        private void Watch(Session player, string key)
        {
            if (Interlocked.Exchange(ref refreshPlayer, 0) == 0 && watchKey == key) return;
            if (watched != null)
            {
                try { watched.PlaybackInfoChanged -= StateChanged; } catch { }
                try { watched.MediaPropertiesChanged -= PropertiesChanged; } catch { }
                try { watched.TimelinePropertiesChanged -= TimelineChanged; } catch { }
            }
            watched = player;
            watchKey = key;
            if (player == null) return;
            try { player.PlaybackInfoChanged += StateChanged; } catch { }
            try { player.MediaPropertiesChanged += PropertiesChanged; } catch { }
            try { player.TimelinePropertiesChanged += TimelineChanged; } catch { }
        }

        private void Disconnect()
        {
            Watch(null, null);
            if (manager != null)
            {
                try { manager.SessionsChanged -= PlayersChanged; } catch { }
                try { manager.CurrentSessionChanged -= CurrentChanged; } catch { }
                manager = null;
            }
        }

        async Task Run()
        {
            int failures = 0;
            while (!closed)
            {
                try
                {
                    if (manager == null)
                    {
                        manager = await Runtime.Read(Manager.RequestAsync());
                        manager.SessionsChanged += PlayersChanged;
                        manager.CurrentSessionChanged += CurrentChanged;
                    }
                    await Update();
                    failures = 0;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex);
                    Disconnect();
                    if (++failures > 1 || last == null)
                        Publish(null, new Source[0], false);
                }
                // Coalesce bursts of property events. Periodic reads also catch browser
                // players that publish sparse or incomplete notifications.
                await wake.WaitAsync(failures > 0 ? 3200 : last == null ? 2500 : 1350);
                if (!closed) await Task.Delay(65);
            }
            Disconnect();
        }

        private class Item
        {
            public string AppId, Key;
            public Session Player;
            public GlobalSystemMediaTransportControlsSessionPlaybackInfo Info;
            public GlobalSystemMediaTransportControlsSessionMediaProperties Data;
            public bool Active { get { return Info.PlaybackStatus == Status.Playing; } }
        }

        static string PrettyName(string id)
        {
            string s = id.ToLowerInvariant();
            if (s.Contains("spotify")) return "Spotify";
            if (s.Contains("soundcloud")) return "SoundCloud";
            if (s.Contains("youtube")) return "YouTube";
            if (s.Contains("firefox")) return "Firefox";
            if (s.Contains("brave")) return "Brave";
            if (s.Contains("chrome")) return "Chrome";
            if (s.Contains("msedge") || s.Contains("microsoftedge")) return "Edge";
            if (s.Contains("music")) return "Music";
            return "Media player";
        }

        static string Text(string value)
        {
            if (String.IsNullOrWhiteSpace(value)) return "";
            value = value.Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ').Trim();
            return value.Length > 512 ? value.Substring(0, 512) : value;
        }

        static async Task ReadData(Item item)
        {
            try { item.Data = await Runtime.Read(item.Player.TryGetMediaPropertiesAsync()); }
            catch { }
        }

        private async Task Update()
        {
            var current = manager.GetCurrentSession();
            string currentId = current == null ? "" : current.SourceAppUserModelId;
            var items = new List<Item>();
            foreach (var player in manager.GetSessions())
            {
                try
                {
                    string id = player.SourceAppUserModelId;
                    var info = player.GetPlaybackInfo();
                    if (info == null || info.PlaybackStatus == Status.Closed) continue;
                    string key = id + "#" + items.Count(i => i.AppId == id);
                    items.Add(new Item { AppId = id, Key = key, Player = player, Info = info });
                }
                catch { }
            }
            if (items.Count == 0)
            {
                Watch(null, null);
                if (last != null && Runtime.Now - lastEmpty > 2.5) { lastEmpty = Runtime.Now; Signal(); return; }
                Publish(null, new Source[0], true);
                return;
            }
            var matches = items.Where(i => i.AppId == currentId).ToArray();
            Item focused = matches.FirstOrDefault();
            Item extra = matches.Length > 1 ? new Item { Player = current } : null;
            var tasks = items.Select(ReadData).ToList();
            if (extra != null) tasks.Add(ReadData(extra));
            await Task.WhenAll(tasks);
            if (extra != null && extra.Data != null)
                focused = matches.FirstOrDefault(i => i.Data != null && i.Data.Title == extra.Data.Title && i.Data.Artist == extra.Data.Artist) ?? focused;

            var selected = items.FirstOrDefault(i => i.Key == pinned);
            if (selected == null)
            {
                pinned = null;
                selected = items.OrderByDescending(i => i.Active)
                    .ThenByDescending(i => i == focused)
                    .ThenByDescending(i => last != null && i.Key == last.Key)
                    .ThenByDescending(i => i.Info.PlaybackStatus == Status.Paused)
                    .First();
            }
            var sources = items.Select(i => new Source {
                Key = i.Key, Playing = i.Active,
                Label = PrettyName(i.AppId) + (i.Data == null || Text(i.Data.Title) == "" ? "" : "  ·  " + Text(i.Data.Title))
            }).ToArray();

            Watch(selected.Player, selected.Key);
            var data = selected.Data;
            if (data == null && last != null && last.Key == selected.Key)
            {
                Publish(last, sources, true);
                return;
            }
            var infoNow = selected.Info;
            var c = infoNow.Controls;
            var t = new Track {
                Player = selected.Player, Key = selected.Key, App = PrettyName(selected.AppId),
                Title = data == null ? "" : Text(data.Title),
                Artist = data == null ? "" : Text(data.Artist),
                Album = data == null ? "" : Text(data.AlbumTitle),
                Playing = selected.Active, CanPlay = c.IsPlayEnabled, CanPause = c.IsPauseEnabled,
                CanToggle = c.IsPlayPauseToggleEnabled, Previous = c.IsPreviousEnabled, Next = c.IsNextEnabled,
                Rate = infoNow.PlaybackRate.GetValueOrDefault(1.0)
            };
            if (t.Rate <= 0 || t.Rate > 32 || Double.IsNaN(t.Rate)) t.Rate = 1;
            try { t.MediaType = infoNow.PlaybackType ?? (data == null ? null : data.PlaybackType); }
            catch { } // Some players publish no type.
            if (t.Artist == "" && data != null) t.Artist = Text(data.AlbumArtist);
            if (t.Artist == "" && data != null) t.Artist = Text(data.Subtitle);
            if (t.Title == "") t.Title = t.App;
            if (t.Artist == "") t.Artist = t.Title == t.App ? (t.Playing ? "Playing" : "Paused") : t.App;
            bool same = last != null && t.Identity == last.Identity;
            t.Stamp = Runtime.Now;
            try
            {
                var line = t.Player.GetTimelineProperties();
                t.Start = line.StartTime.TotalSeconds;
                t.Duration = (line.EndTime - line.StartTime).TotalSeconds;
                if (t.Duration < 0 || t.Duration > 60 * 60 * 24 * 30) t.Duration = 0;
                t.SeekMin = Runtime.Limit(line.MinSeekTime.TotalSeconds - t.Start, t.Duration);
                t.SeekMax = Runtime.Limit(line.MaxSeekTime.TotalSeconds - t.Start, t.Duration);
                if (t.SeekMax <= t.SeekMin) { t.SeekMin = 0; t.SeekMax = t.Duration; }
                t.CanSeek = c.IsPlaybackPositionEnabled && t.Duration > 0;
                t.ReportTime = line.LastUpdatedTime.Ticks;
                t.ReportPosition = line.Position.Ticks;
                double age = (DateTimeOffset.UtcNow - line.LastUpdatedTime).TotalSeconds;
                double elapsed = age >= 0 && age < 86400 && t.Playing ? age * t.Rate : 0;
                t.Position = Runtime.Limit(line.Position.TotalSeconds - t.Start + elapsed, t.Duration);
                if (same && last.ReportPosition == t.ReportPosition && last.ReportTime == t.ReportTime)
                    t.Position = last.At(t.Stamp);
            }
            catch { }
            bool force = Interlocked.Exchange(ref refreshArt, 0) == 1;
            if (same) { t.Art = last.Art; t.Tint = last.Tint; }
            bool read = data != null && data.Thumbnail != null &&
                (!same || force || (t.Art == null && Runtime.Now >= coverRetry));
            Publish(t, sources, true);
            if (read)
            {
                coverRetry = Runtime.Now + 10;
                try
                {
                    var image = await ReadImage(data.Thumbnail);
                    if (image != null)
                    {
                        var withArt = t.Copy();
                        withArt.Art = image;
                        withArt.Tint = Accent(image);
                        Publish(withArt, sources, true);
                    }
                }
                catch (Exception ex) { Debug.WriteLine(ex); }
            }
        }

        private void Publish(Track track, Source[] sources, bool online)
        {
            last = track;
            if (!closed && Changed != null) Changed(track, sources, online);
        }

        private static async Task<BitmapSource> ReadImage(IRandomAccessStreamReference reference)
        {
            using (var stream = await Runtime.Read(reference.OpenReadAsync()))
            {
                if (stream.Size == 0 || stream.Size > 16 * 1024 * 1024) return null;
                using (var reader = new DataReader(stream.GetInputStreamAt(0)))
                {
                    var length = await Runtime.Read((IAsyncOperation<uint>)reader.LoadAsync((uint)stream.Size));
                    var bytes = new byte[length];
                    reader.ReadBytes(bytes);
                    using (var buffer = new MemoryStream(bytes, false))
                    {
                        var image = new BitmapImage();
                        image.BeginInit();
                        image.StreamSource = buffer;
                        image.CacheOption = BitmapCacheOption.OnLoad;
                        image.DecodePixelWidth = 320;
                        image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                        image.EndInit();
                        image.Freeze();
                        return image;
                    }
                }
            }
        }

        // Pick a soft accent from the most saturated, well-lit parts of the cover.
        private static Color Accent(BitmapSource image)
        {
            var tiny = new TransformedBitmap(image, new ScaleTransform(18.0 / image.PixelWidth, 18.0 / image.PixelHeight));
            var rgb = new FormatConvertedBitmap(tiny, PixelFormats.Bgra32, null, 0);
            byte[] data = new byte[rgb.PixelWidth * rgb.PixelHeight * 4];
            rgb.CopyPixels(data, rgb.PixelWidth * 4, 0);
            double best = 0, red = 0, green = 0, blue = 0;
            for (int i = 0; i < data.Length; i += 4)
            {
                double r = data[i + 2], g = data[i + 1], b = data[i];
                double high = Math.Max(r, Math.Max(g, b));
                double diff = high - Math.Min(r, Math.Min(g, b));
                double weight = diff * high * data[i + 3];
                if (weight <= best) continue;
                best = weight;
                red = r / high; green = g / high; blue = b / high;
            }
            if (best < 200000) return Color.FromRgb(170, 192, 233);
            return Color.FromRgb((byte)(110 + red * 145), (byte)(110 + green * 145), (byte)(110 + blue * 145));
        }

        public void Send(Track track, ActionType type, double target)
        {
            if (track == null || track.Player == null) return;
            Task.Run(async delegate {
                try
                {
                    bool ok;
                    var player = track.Player;
                    switch (type)
                    {
                        case ActionType.Previous: ok = await Runtime.Read(player.TrySkipPreviousAsync()); break;
                        case ActionType.Next: ok = await Runtime.Read(player.TrySkipNextAsync()); break;
                        case ActionType.Seek:
                            long ticks = TimeSpan.FromSeconds(track.Start + Math.Max(track.SeekMin, Math.Min(track.SeekMax, target))).Ticks;
                            ok = await Runtime.Read(player.TryChangePlaybackPositionAsync(ticks));
                            break;
                        default:
                            ok = track.CanToggle ? await Runtime.Read(player.TryTogglePlayPauseAsync()) :
                                track.Playing ? await Runtime.Read(player.TryPauseAsync()) : await Runtime.Read(player.TryPlayAsync());
                            break;
                    }
                    if (!ok && Notice != null) Notice("Unavailable in this player");
                }
                catch { if (Notice != null) Notice("Player unavailable"); }
                await Task.Delay(110);
                Signal();
            });
        }
        public void Dispose() { closed = true; Signal(); }
    }
}
