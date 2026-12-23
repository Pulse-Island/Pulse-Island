using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace PulseIsland
{
    internal sealed partial class GameDetector
    {
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern int GetApplicationUserModelId(IntPtr process, ref int length, StringBuilder value);
        string foregroundId = "";

        // Windows exposes the player app, not an individual web tab. Use the actual
        // session ID rather than the friendly label, which can be a website name.
        internal bool IsPlayer(string key)
        {
            return MatchesPlayer(key,CurrentName,foregroundId);
        }

        internal static bool MatchesPlayer(string key, string executable, string appId)
        {
            if (String.IsNullOrEmpty(key)) return false;
            int separator=key.LastIndexOf('#');
            string id=(separator<0 ? key : key.Substring(0,separator)).Trim().ToLowerInvariant();
            if (id.Length==0) return false;
            if (String.Equals(id,appId,StringComparison.OrdinalIgnoreCase)) return true;
            if (String.IsNullOrEmpty(executable)) return false;
            string file=executable.ToLowerInvariant();
            string stem=file.EndsWith(".exe") ? file.Substring(0,file.Length-4) : file;
            if (id==file || id==stem || id.EndsWith("\\"+file,StringComparison.Ordinal)) return true;
            if (stem.Length>=3 && (id.EndsWith("!"+stem,StringComparison.Ordinal) ||
                id.StartsWith(stem+".",StringComparison.Ordinal) || id.EndsWith("."+stem,StringComparison.Ordinal))) return true;
            switch(file)
            {
                case "spotify.exe": return id.StartsWith("spotifyab.spotify") || id=="spotifyfree";
                case "msedge.exe": return id.StartsWith("microsoft.microsoftedge") || id.StartsWith("microsoftedge");
                case "firefox.exe": return id.StartsWith("mozilla.firefox") || id=="308046b0af4a39cb" || id.StartsWith("mozillafirefox");
                case "chrome.exe": return id.StartsWith("google.chrome") || id.StartsWith("googlechrome");
                case "brave.exe": return id.StartsWith("bravesoftware.brave") || id.StartsWith("bravebrowser");
                case "opera.exe": return id.StartsWith("operastable") || id.StartsWith("operagx") || id.StartsWith("operasoftware.opera");
                case "microsoft.media.player.exe":
                case "music.ui.exe": return id.StartsWith("microsoft.zunemusic_");
                case "video.ui.exe": return id.StartsWith("microsoft.zunevideo_");
                default: return false;
            }
        }
    }

    internal partial class Island
    {
        internal int WidthPercent=100, GameWidthPercent=100;
        internal bool CollapseInPlayer=true;
        internal bool AnimateBars=true;
        internal readonly EqualizerMotion Motion = new EqualizerMotion();
        // The visual pill can be opened or still be shrinking while playback is idle.
        internal bool LyricsActive
        {
            get { return song!=null && !sourceFocused && !WeatherOpen && (song.Playing || Runtime.Now<idleAt); }
        }
        bool sourceFocused;
        internal Track CurrentTrack { get { return song; } }
        internal double PlaybackSeconds { get { return down==Hit.Seek || Runtime.Now<acceptUntil ? targetSeconds : song==null ? 0 : song.At(Runtime.Now); } }

        internal void UpdatePlayerFocus(GameDetector foreground)
        {
            bool next=CollapseInPlayer && song!=null && foreground.IsPlayer(song.Key);
            if (next==sourceFocused) return;
            sourceFocused=next;
            if (next && expanded && !WeatherOpen && !IsMouseCaptured) Toggle(false);
            Wake();
        }

        internal void ResizeFrame()
        {
            Width=FrameW*Math.Max(100,Math.Max(WidthPercent,GameWidthPercent))/100.0;
            ApplyGameLook();
            InvalidateVisual();
        }
    }

    internal sealed partial class Overlay
    {
        // Row-major positions: left, center, right on the top and bottom edges.
        internal int IslandSlot { get { return bottom ? 4 : 1; } }
        internal int LyricSlot=2;
        internal bool AnimateBars { get { return island.AnimateBars; } }
        internal EqualizerMotion Motion { get { return island.Motion; } }
        internal System.Windows.Media.Color PlayerTint { get { return island.CurrentTrack==null ?
            System.Windows.Media.Color.FromRgb(169,190,245) : island.CurrentTrack.Tint; } }
        internal void SetBarSpeed(int percent)
        {
            if (!AnimateBars) return;
            Motion.SetSpeed(percent);
            island.Wake();
            QueueSave();
        }
        internal int EdgeDistance { get { return DesktopDistance; } }

        void ResolvePosition()
        {
            if (LyricSlot==IslandSlot) LyricSlot=bottom ? 1 : 4;
        }

        internal void SetIslandEdge(bool atBottom)
        {
            if (bottom==atBottom) return;
            bottom=atBottom;
            ResolvePosition();
            SaveLayout();
        }

        internal void SetLyricSlot(int slot)
        {
            if (slot<0 || slot>5 || slot==IslandSlot || slot==LyricSlot) return;
            LyricSlot=slot;
            PlaceLyrics();
            QueueSave();
        }

        internal void SetAnimateBars(bool enabled)
        {
            island.AnimateBars=enabled;
            island.Wake();
            RefreshLyricBars();
            QueueSave();
        }

        internal int NormalWidth { get { return island.WidthPercent; } }
        internal int GameWidth { get { return island.GameWidthPercent; } }
        internal bool CollapseInPlayer { get { return island.CollapseInPlayer; } }
        internal bool LyricsEnabled { get; private set; }
        internal int LyricSize=20, LyricLines=3;
        internal const int DefaultLyricTransparency = 8;
        internal int LyricTransparency = DefaultLyricTransparency;
        internal bool SettingsAnimations=true;
        internal void SetSettingsAnimations(bool enabled)
        {
            SettingsAnimations=enabled;
            QueueSave();
        }

        internal bool Glass { get { return island.Glass; } }

        internal void SetGlass(bool enabled)
        {
            island.Glass=enabled;
            island.InvalidateVisual();
            RefreshLyricSurface();
            QueueSave();
        }

        internal void SetLyricTransparency(int value)
        {
            LyricTransparency=Math.Min(100,Math.Max(0,value));
            RefreshLyricSurface();
            QueueSave();
        }

        void ReadAppearance(string[] lines)
        {
            island.WidthPercent=island.GameWidthPercent=100;
            island.CollapseInPlayer=true;
            island.AnimateBars=true;
            Motion.SetSpeed(100);
            LyricSlot=2;
            LyricsEnabled=false;
            LyricSize=20;
            LyricLines=3;
            LyricTransparency=DefaultLyricTransparency;
            SettingsAnimations=true;
            ShowTime=TwelveHour=island.Glass=false;
            for (int i=7;i<lines.Length;i++)
            {
                var fields=lines[i].Split('=');
                int number;
                if (fields.Length!=2 || !Int32.TryParse(fields[1],out number)) continue;
                switch(fields[0])
                {
                    case "lyricTransparency": if (number>=0 && number<=100) LyricTransparency=number; break;
                    case "settingsAnimations": SettingsAnimations=number!=0; break;
                    case "glass": island.Glass=number==1; break;
                    case "showTime": ShowTime=number==1; break;
                    case "twelveHour": TwelveHour=number==1; break;
                    case "width": if (number>=80 && number<=140) island.WidthPercent=number; break;
                    case "gameWidth": if (number>=80 && number<=140) island.GameWidthPercent=number; break;
                    case "collapseInPlayer": island.CollapseInPlayer=number!=0; break;
                    case "lyrics": LyricsEnabled=number==1; break;
                    case "animateBars": island.AnimateBars=number!=0; break;
                    case "barSpeed": if (number>=25 && number<=200) Motion.SetSpeed(number); break;
                    case "lyricSlot": if (number>=0 && number<=5) LyricSlot=number; break;
                    case "lyricSize": if (number>=14 && number<=32) LyricSize=number; break;
                    case "lyricLines": if (number>=1 && number<=5) LyricLines=number; break;
                }
            }
            ResolvePosition();
            island.ResizeFrame();
        }

        IEnumerable<string> AppearanceOptions()
        {
            yield return "lyricTransparency="+LyricTransparency;
            yield return "settingsAnimations="+(SettingsAnimations ? 1 : 0);
            yield return "glass="+(Glass ? 1 : 0);
            yield return "showTime="+(ShowTime ? 1 : 0);
            yield return "twelveHour="+(TwelveHour ? 1 : 0);
            yield return "width="+NormalWidth;
            yield return "gameWidth="+GameWidth;
            yield return "collapseInPlayer="+(CollapseInPlayer ? 1 : 0);
            yield return "lyrics="+(LyricsEnabled ? 1 : 0);
            yield return "animateBars="+(AnimateBars ? 1 : 0);
            yield return "barSpeed="+Motion.Speed;
            yield return "lyricSlot="+LyricSlot;
            yield return "lyricSize="+LyricSize;
            yield return "lyricLines="+LyricLines;
        }

        void QueueSave() { saveDelay.Stop(); saveDelay.Start(); }

        internal void SetIslandWidth(int value,bool game)
        {
            if (game && !shrinkGames) return;
            value=Math.Max(80,Math.Min(140,value));
            if (game) island.GameWidthPercent=value; else island.WidthPercent=value;
            island.ResizeFrame();
            Width=FrameWidth;
            Place();
            QueueSave();
        }

        internal void SetCollapse(bool enabled)
        {
            island.CollapseInPlayer=enabled;
            island.UpdatePlayerFocus(games);
            QueueSave();
        }

        internal void ConfigureLyrics(bool enabled,int size,int lines)
        {
            LyricSize=Math.Max(14,Math.Min(32,size));
            LyricLines=Math.Max(1,Math.Min(5,lines));
            LyricsEnabled=enabled;
            UpdateLyrics();
            QueueSave();
        }
    }
}
