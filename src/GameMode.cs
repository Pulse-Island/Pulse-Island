using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace PulseIsland
{
    // Only the foreground window is considered. No window captions, graphics hooks or game memory.
    internal sealed partial class GameDetector
    {
        [StructLayout(LayoutKind.Sequential)] struct Bounds { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window, out Bounds bounds);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr window, int index);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr window,StringBuilder name,int max);
        [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint rights, bool inherit, uint pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr process, int flags, StringBuilder path, ref int length);
        [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int state);

        static readonly HashSet<string> Utilities = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            "explorer.exe","searchhost.exe","shellexperiencehost.exe","startmenuexperiencehost.exe",
            "textinputhost.exe","lockapp.exe","systemsettings.exe","taskmgr.exe","dwm.exe",
            "gamebar.exe","gamebarftserver.exe","xboxpcapp.exe","steam.exe","steamwebhelper.exe",
            "epicgameslauncher.exe","epicwebhelper.exe","galaxyclient.exe","battle.net.exe","eadesktop.exe",
            "ubisoftconnect.exe","riotclientux.exe","riotclientservices.exe","rockstarservice.exe",
            "modrinth app.exe","prismLauncher.exe","curseforge.exe","overwolf.exe",
            "chrome.exe","brave.exe","firefox.exe","msedge.exe","msedgewebview2.exe","opera.exe",
            "vivaldi.exe","waterfox.exe","zen.exe","arc.exe","iexplore.exe","discord.exe","discordptb.exe",
            "spotify.exe","vlc.exe","mpv.exe","mpc-hc64.exe","mpc-hc.exe","mpc-be64.exe","wmplayer.exe",
            "microsoft.media.player.exe","video.ui.exe","music.ui.exe","plex.exe","kodi.exe","netflix.exe",
            "photos.exe","microsoft.photos.exe","obs64.exe","powerpnt.exe","acrord32.exe","acrobat.exe",
            "code.exe","devenv.exe","unity.exe","unrealeditor.exe","blender.exe","parsec.exe","mstsc.exe",
            "windowsterminal.exe","cmd.exe","conhost.exe","powershell.exe","pwsh.exe","notepad.exe",
            "wallpaper32.exe","wallpaper64.exe","wallpaperui.exe","losslessscaling.exe","nvidia overlay.exe",
            "pulseisland.exe","codex.exe"
        };

        static readonly HashSet<string> Games = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            "minecraft.windows.exe","minecraft.exe","minecraft.windowsbeta.exe","robloxplayerbeta.exe",
            "windows10universal.exe","robloxplayer.exe","gta5.exe","gta5_enhanced.exe","rdr2.exe",
            "fivem.exe","ragemp_v.exe","altv.exe","league of legends.exe","valorant-win64-shipping.exe",
            "cs2.exe","csgo.exe","dota2.exe","fortniteclient-win64-shipping.exe","rocketleague.exe",
            "overwatch.exe","wow.exe","wowclassic.exe","r5apex.exe","r5apex_dx12.exe","rainbowsix.exe",
            "rainbowsix_vulkan.exe","cod.exe","cod22.exe","cod23.exe","cod24.exe","osu!.exe",
            "genshinimpact.exe","starrail.exe","zenlesszonezero.exe","destiny2.exe","eldenring.exe",
            "ts4_x64.exe","rustclient.exe","escapefromtarkov.exe","worldoftanks.exe","warframe.x64.exe",
            "terraria.exe","stardew valley.exe","tslgame.exe","pubg.exe","bg3.exe","cyberpunk2077.exe",
            "eurotrucks2.exe","amtrucks.exe","brawlhalla.exe","bf6.exe","forzahorizon5.exe","beamng.drive.x64.exe"
        };

        static readonly string[] GameFolders = {
            @"\steamapps\common\", @"\epic games\", @"\xboxgames\", @"\gog games\",
            @"\gog galaxy\games\", @"\ubisoft game launcher\games\", @"\ea games\",
            @"\origin games\", @"\riot games\", @"\rockstar games\", @"\battle.net\games\",
            @"\roblox\versions\", @"\games\", @"\fivem.app\data\cache\subprocess\"
        };

        readonly uint ownProcess = GetCurrentProcessId();
        IntPtr previous;
        uint previousPid;
        string path = "", windowClass = "";
        internal string CurrentName { get; private set; }
        internal string CurrentPath { get { return String.IsNullOrEmpty(CurrentName) ? "" : path; } }
        internal bool Detected { get; private set; }
        volatile HashSet<string> windowsGames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        double checkStoreAt;

        // A supplemental Windows game list, if present. Older machines may have no entries.
        void RefreshKnownGames()
        {
            if (Runtime.Now < checkStoreAt) return;
            checkStoreAt = Runtime.Now + 120;
            Task.Run(delegate {
                var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                try
                {
                    using (var games = Registry.CurrentUser.OpenSubKey(@"System\GameConfigStore\Children"))
                    {
                        if (games == null) return;
                        foreach (var key in games.GetSubKeyNames())
                        {
                            using (var item = games.OpenSubKey(key))
                            {
                                if (item == null) continue;
                                var game = item.GetValue("MatchedExeFullPath") as string;
                                if (!String.IsNullOrEmpty(game)) known.Add(game);
                            }
                        }
                    }
                    windowsGames = known;
                }
                catch (Exception) { } // Optional heuristic. Never require access to this key.
            });
        }

        string ImagePath(uint pid)
        {
            foregroundId = "";
            const int queryLimitedInformation = 0x1000;
            IntPtr process = OpenProcess(queryLimitedInformation, false, pid);
            if (process == IntPtr.Zero) return "";
            try
            {
                var id = new StringBuilder(512);
                int length = id.Capacity;
                if (GetApplicationUserModelId(process, ref length, id) == 0) foregroundId = id.ToString();
                int n = 2048;
                var text = new StringBuilder(n);
                return QueryFullProcessImageName(process,0,text,ref n) ? text.ToString() : "";
            }
            finally { CloseHandle(process); }
        }

        static bool CoversMonitor(IntPtr hwnd)
        {
            Bounds r;
            if (!GetWindowRect(hwnd,out r)) return false;
            var monitor = Forms.Screen.FromHandle(hwnd).Bounds;
            if (r.Left > monitor.Left + 2 || r.Top > monitor.Top + 2 ||
                r.Right < monitor.Right - 2 || r.Bottom < monitor.Bottom - 2) return false;
            // Keep maximized work windows distinct from borderless games.
            if ((GetWindowLong(hwnd,-16) & 0x00C00000) != 0x00C00000) return true;
            int state;
            return SHQueryUserNotificationState(out state) == 0 && state == 3;
        }

        internal static bool Classify(string image, string className, bool fullScreen, bool registered)
        {
            string name = Path.GetFileName(image).ToLowerInvariant();
            string c = className.ToLowerInvariant();
            if (Utilities.Contains(name) || name.Contains("launcher") || name.Contains("crashreport") ||
                name.Contains("anticheat") || name.Contains("easyanticheat") || name.Contains("bootstrapper") ||
                c == "progman" || c == "workerw" || c == "shell_traywnd" || c == "#32770") return false;
            if (Games.Contains(name) || name.EndsWith("-shipping.exe",StringComparison.Ordinal) ||
                name.StartsWith("fivem_b",StringComparison.Ordinal) || name.StartsWith("fivem_gtaprocess",StringComparison.Ordinal)) return true;
            if (c == "unitywndclass" || c == "unrealwindow" || c == "valve001" || c == "sourcesdk" ||
                c == "lwjgl" || (c.StartsWith("glfw",StringComparison.Ordinal) && (name == "javaw.exe" || name == "java.exe"))) return true;
            if (c.StartsWith("chrome_widgetwin",StringComparison.Ordinal) || c == "mozillawindowclass" ||
                c == "cabinetwclass" || c == "applicationframewindow" || c == "cascadia_hosting_window_class") return false;
            if (registered) return true;
            string lower = image.ToLowerInvariant();
            foreach (string segment in GameFolders) if (lower.Contains(segment)) return true;
            return fullScreen;
        }

        internal void Sample(bool checkGame)
        {
            IntPtr hwnd = GetForegroundWindow();
            uint pid;
            if (hwnd == IntPtr.Zero || GetWindowThreadProcessId(hwnd,out pid) == 0 || pid == ownProcess) return;
            if (IsIconic(hwnd)) { Detected = false; CurrentName = foregroundId = ""; previous = IntPtr.Zero; return; }
            try
            {
                if (previous != hwnd || previousPid != pid)
                {
                    var value = new StringBuilder(256);
                    GetClassName(hwnd,value,value.Capacity);
                    windowClass = value.ToString();
                    path = ImagePath(pid);
                    previous = hwnd;
                    previousPid = pid;
                }
                CurrentName = Path.GetFileName(path);
                if (checkGame) RefreshKnownGames();
                Detected = checkGame && Classify(path,windowClass,CoversMonitor(hwnd),windowsGames.Contains(path));
            }
            catch (Exception) { CurrentName = foregroundId = ""; previous = IntPtr.Zero; Detected = false; }
        }
    }

    internal sealed partial class Overlay
    {
        readonly GameDetector games = new GameDetector();
        readonly Dictionary<string,bool> gameRules = new Dictionary<string,bool>(StringComparer.OrdinalIgnoreCase);
        bool shrinkGames = true;
        int gameTopGap = 16, gameBottomGap = 6;
        internal int GameDistance { get { return bottom ? gameBottomGap : gameTopGap; } }
        internal bool ShrinkGames { get { return shrinkGames; } }
        internal int GameSizePercent { get { return island.GameSize; } }
        internal int GameTransparencyPercent { get { return island.GameTransparency; } }

        internal void AdjustGameAppearance(int size, int transparency)
        {
            if (!shrinkGames) return;
            island.SetGameAppearance(size, transparency);
            if (Width != FrameWidth) { Width = FrameWidth; Place(); }
            saveDelay.Stop();
            saveDelay.Start();
        }

        internal void AdjustGameDistance(int distance)
        {
            if (!shrinkGames) return;
            if (bottom) gameBottomGap = distance; else gameTopGap = distance;
            Place();
            saveDelay.Stop();
            saveDelay.Start();
        }

        void ReadGameOptions(string[] lines)
        {
            shrinkGames = lines.Length < 7 || lines[6] != "off";
            // Older versions shared both offsets. Seed once from the existing layout.
            gameTopGap = topGap;
            gameBottomGap = bottomGap;
            int size = Island.DefaultGameSize, transparency = Island.DefaultGameTransparency;
            gameRules.Clear();
            for (int i=7;i<lines.Length;i++)
            {
                string line=lines[i];
                int value;
                if (line.StartsWith("gameTopGap=",StringComparison.Ordinal) &&
                    Int32.TryParse(line.Substring("gameTopGap=".Length),out value) && value >= 0)
                    gameTopGap = value;
                if (line.StartsWith("gameBottomGap=",StringComparison.Ordinal) &&
                    Int32.TryParse(line.Substring("gameBottomGap=".Length),out value) && value >= 0)
                    gameBottomGap = value;
                if (line.StartsWith("gameSize=",StringComparison.Ordinal) &&
                    Int32.TryParse(line.Substring("gameSize=".Length),out value) && value >= 30 && value <= 100)
                    size = value;
                if (line.StartsWith("gameTransparency=",StringComparison.Ordinal) &&
                    Int32.TryParse(line.Substring("gameTransparency=".Length),out value) && value >= 0 && value <= 95)
                    transparency = value;
                if (line.Length < 6 || (line[0]!='+' && line[0]!='-') ||
                    !line.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
                    line.IndexOfAny(Path.GetInvalidPathChars()) >= 0) continue;
                gameRules[line.Substring(1)] = line[0]=='+';
            }
            island.SetGameAppearance(size, transparency);
        }

        IEnumerable<string> GameOptions()
        {
            yield return shrinkGames ? "on" : "off";
            yield return "gameSize=" + island.GameSize;
            yield return "gameTransparency=" + island.GameTransparency;
            yield return "gameTopGap=" + gameTopGap;
            yield return "gameBottomGap=" + gameBottomGap;
            foreach (var pair in gameRules) yield return (pair.Value ? "+" : "-") + pair.Key;
        }

        internal IEnumerable<string> CustomGames()
        {
            return gameRules.Where(pair => pair.Value).Select(pair => pair.Key)
                .OrderBy(path => Path.GetFileName(path), StringComparer.OrdinalIgnoreCase)
                .ThenBy(path => path, StringComparer.OrdinalIgnoreCase);
        }

        // The file picker supplies absolute paths. Never launch, load or modify the selected binaries.
        internal bool AddCustomGames(IEnumerable<string> files)
        {
            if (!shrinkGames) return false;
            bool valid = true, changed = false;
            foreach (string file in files)
            {
                if (String.IsNullOrEmpty(file) || !file.EndsWith(".exe",StringComparison.OrdinalIgnoreCase) ||
                    !File.Exists(file) || !Path.IsPathRooted(file)) { valid = false; continue; }
                string path = Path.GetFullPath(file);
                bool enabled;
                if (gameRules.TryGetValue(path, out enabled) && enabled) continue;
                gameRules[path] = true;
                changed = true;
            }
            if (changed) WriteLayout();
            return valid;
        }

        internal void RemoveCustomGame(string key)
        {
            if (!shrinkGames) return;
            if (gameRules.Remove(key)) WriteLayout();
        }

        // Full paths take precedence over saved filename-only rules from older releases.
        string RuleKey(string path)
        {
            string name = Path.GetFileName(path);
            return !gameRules.ContainsKey(path) && gameRules.ContainsKey(name) ? name : path;
        }

        void UpdateGameMode()
        {
            games.Sample(shrinkGames);
            island.UpdatePlayerFocus(games);
            if (!shrinkGames) { island.SetGaming(false); return; }
            bool value;
            island.SetGaming(gameRules.TryGetValue(RuleKey(games.CurrentPath),out value)
                ? value : games.Detected);
        }

        void SetGameRule(string name, bool? game)
        {
            if (!shrinkGames) return;
            if (!game.HasValue) gameRules.Remove(name); else gameRules[name] = game.Value;
            WriteLayout();
            UpdateGameMode();
        }

        void AddGameMenu(Forms.ToolStripItemCollection items)
        {
            string name = games.CurrentName;
            if (!shrinkGames || String.IsNullOrEmpty(name) || name.Equals("explorer.exe",StringComparison.OrdinalIgnoreCase)) return;
            bool game;
            string key = RuleKey(games.CurrentPath);
            bool forced = gameRules.TryGetValue(key,out game);
            var choices = Child(Item(items,"Game detection",null));
            var title = Item(choices,name.Length > 42 ? name.Substring(0,39)+"…" : name,null);
            title.ToolTipText = key;
            title.Enabled = false;
            choices.Add(new Forms.ToolStripSeparator());
            string reset = key != name && gameRules.ContainsKey(name) ? "Use filename rule" : "Automatic";
            Item(choices,reset,delegate {SetGameRule(key,null);},!forced);
            Item(choices,"Treat as game",delegate {SetGameRule(key,true);},forced && game);
            Item(choices,"Treat as regular app",delegate {SetGameRule(key,false);},forced && !game);
        }
    }
}
