using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace PulseIsland
{
    internal sealed class Updater
    {
        const string Repo = "Jofniy/Pulse-Island";
        const string ZipName = "Pulse-Island-Windows-x64.zip";
        const int Limit = 32 * 1024 * 1024;
        static readonly string Target = Assembly.GetExecutingAssembly().Location;
        internal static readonly Version Current = Assembly.GetExecutingAssembly().GetName().Version;
        static readonly HttpClient Client = new HttpClient {
            Timeout = TimeSpan.FromSeconds(45), MaxResponseContentBufferSize = Limit
        };
        static Updater() { Client.DefaultRequestHeaders.UserAgent.ParseAdd("PulseIsland/" + Current.ToString(3)); }

        public sealed class Release {
            public string tag_name { get; set; }
            public bool prerelease { get; set; }
            public bool draft { get; set; }
            public Asset[] assets { get; set; }
        }
        public sealed class Asset {
            public string name { get; set; }
            public string digest { get; set; }
            public string browser_download_url { get; set; }
            public int size { get; set; }
            internal Version Version;
        }

        internal static Asset Parse(string json, Version installed)
        {
            var r = new JavaScriptSerializer().Deserialize<Release>(json);
            if (r == null || r.draft || r.prerelease ||
                !Regex.IsMatch(r.tag_name ?? "", @"\Av?\d+\.\d+\.\d+(\.\d+)?\z")) throw new InvalidDataException();
            var v = Version.Parse(r.tag_name.TrimStart('v'));
            if (v.Revision < 0) v = new Version(v.Major,v.Minor,v.Build,0);
            if (v <= installed) return null;
            var a = (r.assets ?? new Asset[0]).SingleOrDefault(x => x.name == ZipName);
            string expected = "https://github.com/" + Repo + "/releases/download/" + r.tag_name + "/" + ZipName;
            if (a == null || a.browser_download_url != expected || a.size < 1 || a.size > Limit ||
                !Regex.IsMatch(a.digest ?? "", @"\Asha256:[a-fA-F0-9]{64}\z")) throw new InvalidDataException();
            a.Version = v;
            return a;
        }

        internal static byte[] Verify(Asset a, byte[] zip)
        {
            using (var hash = SHA256.Create()) {
                if (zip.Length != a.size || !String.Equals(a.digest,
                    "sha256:" + BitConverter.ToString(hash.ComputeHash(zip)).Replace("-",""),
                    StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException();
            }
            using (var archive = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read)) {
                var file = archive.Entries.Single(x => x.FullName == "PulseIsland.exe");
                if (file.Length < 1 || file.Length > Limit) throw new InvalidDataException();
                var bytes = new byte[(int)file.Length];
                using (var stream = file.Open()) {
                    int offset=0, read;
                    while (offset < bytes.Length && (read=stream.Read(bytes,offset,bytes.Length-offset))>0) offset+=read;
                    if (offset != bytes.Length || stream.ReadByte()!=-1) throw new InvalidDataException();
                }
                return bytes;
            }
        }

        // Rename the loaded image in its own directory. Keep it until the replacement starts.
        internal static void Replace(string path, byte[] bytes, Version expected, Action<string> launch)
        {
            string key = Guid.NewGuid().ToString("N");
            string stage = path + "." + key + ".new";
            string backup = path + "." + key + ".previous";
            using (var output = new FileStream(stage, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                output.Write(bytes,0,bytes.Length);
            try {
                var binary=AssemblyName.GetAssemblyName(stage);
                if (binary.Name!="PulseIsland" || binary.Version!=expected ||
                    binary.ProcessorArchitecture!=ProcessorArchitecture.Amd64) throw new InvalidDataException();
                File.Move(path,backup);
                try {
                    File.Move(stage,path);
                    try { launch(key); }
                    catch { File.Move(path,stage); throw; }
                }
                catch { File.Move(backup,path); throw; }
            }
            finally { try { File.Delete(stage); } catch (IOException) {} }
        }

        static string Previous(string[] args)
        {
            Guid key;
            return args.Length==3 && args[0]=="--updated" && Guid.TryParseExact(args[2],"N",out key)
                ? Target+"."+key.ToString("N")+".previous" : null;
        }
        internal static void WaitForPrevious(string[] args)
        {
            int id;
            if (Previous(args)==null || !Int32.TryParse(args[1],out id)) return;
            try { using (var old=Process.GetProcessById(id)) old.WaitForExit(15000); }
            catch (ArgumentException) {}
        }
        internal static void Cleanup(string[] args)
        {
            var backup=Previous(args);
            if (backup==null) return;
            try { File.Delete(backup); } catch (Exception) {}
        }

        readonly DispatcherTimer timer = new DispatcherTimer { Interval=TimeSpan.FromHours(12) };
        internal event Action Changed, Available;
        internal string Status = "Automatic checks every 12 hours";
        internal bool Busy, Installing;
        internal Asset Next;
        bool stopped;
        void Report(string text, bool busy=false)
        {
            Status=text; Busy=busy;
            if (Changed!=null) Changed();
        }
        internal void Start()
        {
            timer.Tick += delegate { Check(); };
            timer.Start();
            Check();
        }
        internal void Stop() { stopped=true; timer.Stop(); }
        internal async void Check()
        {
            if (Busy || stopped) return;
            Report("Checking GitHub…",true);
            try {
                string json=await Client.GetStringAsync("https://api.github.com/repos/"+Repo+"/releases/latest");
                if (stopped) return;
                var found=Parse(json,Current);
                bool notify=found!=null && (Next==null || Next.Version!=found.Version);
                Next=found;
                Report(found==null ? "Up to date" : "Version "+found.Version.ToString(3)+" available");
                if (notify && Available!=null) Available();
            }
            catch { Next=null; Report("Check failed. Try again later."); }
        }
        internal async Task<bool> Install()
        {
            if (Busy || stopped || Next==null) return false;
            Installing=true;
            Report("Downloading update…",true);
            try {
                var release=Next;
                var zip=await Client.GetByteArrayAsync(release.browser_download_url);
                Report("Verifying download…",true);
                var bytes=await Task.Run(()=>Verify(release,zip));
                if (stopped) return false;
                Replace(Target,bytes,release.Version,delegate(string key) {
                    var p=Process.Start(new ProcessStartInfo(Target,"--updated "+Process.GetCurrentProcess().Id+" "+key)
                        { UseShellExecute=false, WorkingDirectory=Path.GetDirectoryName(Target) });
                    if (p==null) throw new IOException();
                    p.Dispose();
                });
                return true;
            }
            catch (UnauthorizedAccessException) { Report("Use a writable app folder."); }
            catch (InvalidDataException) { Report("Update verification failed."); }
            catch { Report("Update failed. Try again."); }
            Installing=false;
            return false;
        }
    }

    internal sealed partial class Overlay
    {
        internal readonly Updater Updates=new Updater();
        internal void StartUpdates(string[] args)
        {
            Updater.Cleanup(args);
            Updates.Available += delegate {
                if (settings==null) tray.ShowBalloonTip(4500,"Pulse Island update available",
                    "Open Settings > General to update and restart.",System.Windows.Forms.ToolTipIcon.Info);
            };
            Updates.Start();
        }
        internal void BindUpdates(SettingsPanel panel, Border root)
        {
            var button=(Button)root.FindName("UpdateButton");
            var status=(TextBlock)root.FindName("UpdateStatus");
            ((TextBlock)root.FindName("UpdateVersion")).Text="Pulse Island "+Updater.Current.ToString(3);
            Action render=delegate {
                status.Text=Updates.Status;
                button.IsEnabled=!Updates.Busy;
                button.Opacity=Updates.Busy ? .55 : 1;
                button.Content=Updates.Next!=null ? "Update & restart" : "Check now";
            };
            Updates.Changed+=render;
            render();
            panel.Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e) {
                if (Updates.Installing && !closing) e.Cancel=true;
            };
            panel.Closed+=delegate { Updates.Changed-=render; };
            button.Click+=async delegate {
                if (Updates.Next==null) { Updates.Check(); return; }
                if (await Updates.Install()) {
                    Updates.Installing=false;
                    Updates.Stop();
                    panel.Close();
                    Close();
                }
            };
        }
    }
}
