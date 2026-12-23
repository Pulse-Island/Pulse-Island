using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace PulseIsland
{
    internal partial class Island
    {
        internal Rect SurfaceBounds()
        {
            var l = MeasureIsland();
            return new Rect(l.X, l.Y, l.W, l.H);
        }
    }

    internal sealed partial class Overlay
    {
        const uint ForegroundChanged = 3, SkipOwnProcess = 2;
        const int WsExTopmost = 8;
        const uint NoSize = 1, NoMove = 2, NoActivatePosition = 0x10, NoOwnerOrder = 0x200;
        static readonly IntPtr Above = new IntPtr(-1);

        [StructLayout(LayoutKind.Sequential)]
        struct NativePoint { public int x, y; }
        delegate void WindowEvent(IntPtr hook, uint type, IntPtr hwnd, int obj, int child, uint thread, uint time);
        [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint first, uint last, IntPtr module,
            WindowEvent callback, uint process, uint thread, uint flags);
        [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr hook);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(NativePoint point);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd, int command);

        readonly DispatcherTimer visibilityCheck = new DispatcherTimer(DispatcherPriority.Background) {
            Interval = TimeSpan.FromMilliseconds(650)
        };
        // Keep the native callback rooted until it is unregistered on the dispatcher's thread.
        WindowEvent onForeground;
        IntPtr foregroundHook;
        bool orderPending;

        void StartWatchingOrder()
        {
            onForeground = delegate { RequestFront(); };
            foregroundHook = SetWinEventHook(ForegroundChanged, ForegroundChanged, IntPtr.Zero,
                onForeground, 0, 0, SkipOwnProcess);
            visibilityCheck.Tick += delegate { KeepInFront(false); };
            visibilityCheck.Start();
            UpdateGameMode();
        }

        void StopWatchingOrder()
        {
            visibilityCheck.Stop();
            if (foregroundHook != IntPtr.Zero) UnhookWinEvent(foregroundHook);
            foregroundHook = IntPtr.Zero;
            onForeground = null;
        }

        void RequestFront()
        {
            if (closing || orderPending) return;
            orderPending = true;
            OnUi(delegate { orderPending = false; KeepInFront(true); });
        }

        bool ExposedAt(double x, double y)
        {
            var p = island.PointToScreen(new Point(x,y));
            return WindowFromPoint(new NativePoint { x = (int)Math.Round(p.X), y = (int)Math.Round(p.Y) }) == handle;
        }

        void KeepInFront(bool switched)
        {
            if (closing || !started || handle == IntPtr.Zero || Visibility != Visibility.Visible ||
                island.MenuOpen || picker != null || menu.Visible) return;
            UpdateGameMode();
            if (switched) PlaceLyrics();
            if (passing) return;

            // Respect Hide island. A native minimize or a lost topmost flag is recoverable.
            if (IsIconic(handle) || !IsWindowVisible(handle))
            {
                ShowWindow(handle, 4); // SW_SHOWNOACTIVATE
                Place();
                return;
            }
            if (!switched && (GetWindowLong(handle, ExtendedStyle) & WsExTopmost) != 0)
            {
                if (!island.IsVisible || !island.IsEnabled) return;
                // Borderless windows can promote themselves after the foreground event.
                // Inspect only points painted by the island, never the clear frame.
                var r = island.SurfaceBounds();
                double mid = r.Y + r.Height * .5;
                if (ExposedAt(r.X + r.Width * .5, mid) && ExposedAt(r.X + 11, mid) &&
                    ExposedAt(r.Right - 11, mid)) return;
            }
            SetWindowPos(handle, Above, 0, 0, 0, 0, NoSize | NoMove | NoActivatePosition | NoOwnerOrder);
        }
    }
}
