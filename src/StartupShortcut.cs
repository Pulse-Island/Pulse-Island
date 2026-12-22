using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace PulseIsland
{
    // Read the shortcut itself when settings open, so manually removing it is respected.
    internal sealed class StartupShortcut
    {
        const string Caption = "Start Pulse Island when I sign in";
        internal const string Argument = "--startup";
        readonly string file, target;

        public StartupShortcut() : this(
            Environment.GetFolderPath(Environment.SpecialFolder.Startup, Environment.SpecialFolderOption.DoNotVerify),
            Assembly.GetExecutingAssembly().Location) { }

        internal StartupShortcut(string folder, string executable)
        {
            target = Path.GetFullPath(executable);
            if (!String.IsNullOrEmpty(folder)) file = Path.Combine(folder, "Pulse Island.lnk");
        }

        [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
        class ShellLink { }

        [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ILink
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int length, IntPtr findData, int flags);
            void GetIDList(out IntPtr id);
            void SetIDList(IntPtr id);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder text, int length);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string text);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder text, int length);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string path);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder text, int length);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string args);
            void GetHotkey(out short key);
            void SetHotkey(short key);
            void GetShowCmd(out int value);
            void SetShowCmd(int value);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int length, out int index);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string path, int index);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, int reserved);
            void Resolve(IntPtr owner, int flags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string path);
        }

        enum State { None, Enabled, PreviousPath, Other }
        State Inspect()
        {
            if (file == null) throw new DirectoryNotFoundException();
            if (!File.Exists(file)) return State.None;
            if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0) return State.Other;
            var link = (ILink)new ShellLink();
            try
            {
                ((IPersistFile)link).Load(file, 0);
                var description = new StringBuilder(512);
                var args = new StringBuilder(512);
                link.GetDescription(description, description.Capacity);
                link.GetArguments(args, args.Capacity);
                if (description.ToString() != Caption || args.ToString() != Argument) return State.Other;
                var path = new StringBuilder(32768);
                link.GetPath(path, path.Capacity, IntPtr.Zero, 4); // SLGP_RAWPATH
                var storedPath = Environment.ExpandEnvironmentVariables(path.ToString());
                return String.Equals(storedPath, target, StringComparison.OrdinalIgnoreCase) ? State.Enabled : State.PreviousPath;
            }
            finally { Marshal.ReleaseComObject(link); }
        }

        internal bool Enabled { get { return Inspect() == State.Enabled; } }

        internal void SetEnabled(bool enable)
        {
            var current = Inspect();
            if (current == State.Other)
                throw new InvalidOperationException("Another shortcut named Pulse Island already exists in your Startup folder.");
            if (!enable)
            {
                if (current == State.Enabled || current == State.PreviousPath) File.Delete(file);
                return;
            }
            if (current == State.Enabled) return;
            if (!File.Exists(target)) throw new FileNotFoundException();
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            var link = (ILink)new ShellLink();
            try
            {
                link.SetPath(target);
                link.SetWorkingDirectory(Path.GetDirectoryName(target));
                link.SetArguments(Argument);
                link.SetDescription(Caption);
                ((IPersistFile)link).Save(file, true);
            }
            finally { Marshal.ReleaseComObject(link); }
        }
    }
}
