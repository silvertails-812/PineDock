using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PineDock
{
    [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; public SIZE(int x, int y) { cx = x; cy = y; } }
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct SHQUERYRBINFO { public int cbSize; public long i64Size; public long i64NumItems; }

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory { [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr hbm); }

    // 창 하나 (실행 중 표시·전환용)
    class WinInfo { public IntPtr H; public int Pid; public string Exe; public string Title; }

    static class Native
    {
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        static extern void SHCreateItemFromParsingName(string path, IntPtr pbc, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory ppv);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHQueryRecycleBin(string root, ref SHQUERYRBINFO info);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHEmptyRecycleBin(IntPtr hwnd, string root, int flags);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder sb, int n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder sb, int n);
        [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, int mods, int vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
        [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, int flags, IntPtr extra);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int v, int size);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access, bool inherit, int pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder sb, ref int n);
        delegate bool EnumProc(IntPtr h, IntPtr l);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr l);
        [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr parent, EnumProc cb, IntPtr l);
        // 스토어 앱(계산기·설정 등)은 ApplicationFrameHost 가 창 주인 → 안쪽 창의 실제 프로세스를 찾는다
        static int RealPid(IntPtr h, int framePid) { int found = 0; EnumChildWindows(h, delegate(IntPtr c, IntPtr l) { int p; GetWindowThreadProcessId(c, out p); if (p != framePid) { found = p; return false; } return true; }, IntPtr.Zero); return found; }

        // ── 아이콘 ──
        public static BitmapSource LoadIcon(string path, int px)
        {
            if (string.IsNullOrEmpty(path) || path.Contains("://") || path.StartsWith("ms-", StringComparison.OrdinalIgnoreCase)) return null;
            try
            {
                Guid iid = new Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b");
                IShellItemImageFactory f; SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out f);
                IntPtr hbm; int hr = f.GetImage(new SIZE(px, px), 0x4 | 0x1, out hbm);   // BIGGERSIZEOK | ICONONLY 우선
                if (hr != 0 || hbm == IntPtr.Zero) hr = f.GetImage(new SIZE(px, px), 0x4, out hbm);
                if (hr == 0 && hbm != IntPtr.Zero)
                {
                    BitmapSource bs = Imaging.CreateBitmapSourceFromHBitmap(hbm, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    DeleteObject(hbm); bs = CropSmall(FixAlpha(bs)); bs.Freeze(); return bs;
                }
            }
            catch { }
            try
            {
                using (System.Drawing.Icon ic = System.Drawing.Icon.ExtractAssociatedIcon(path))
                {
                    BitmapSource bs = Imaging.CreateBitmapSourceFromHIcon(ic.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    bs.Freeze(); return bs;
                }
            }
            catch { return null; }
        }
        // HBITMAP 은 알파가 미리 곱해진 BGRA 로 오므로 Pbgra32 로 다시 해석
        static BitmapSource FixAlpha(BitmapSource s)
        {
            int w = s.PixelWidth, h = s.PixelHeight; byte[] px = new byte[w * h * 4];
            if (s.Format.BitsPerPixel == 32) s.CopyPixels(px, w * 4, 0);
            else { FormatConvertedBitmap fc = new FormatConvertedBitmap(s, PixelFormats.Bgra32, null, 0); fc.CopyPixels(px, w * 4, 0); }
            bool anyAlpha = false; for (int i = 3; i < px.Length; i += 4) if (px[i] != 0) { anyAlpha = true; break; }
            if (!anyAlpha) for (int i = 3; i < px.Length; i += 4) px[i] = 255;
            return BitmapSource.Create(w, h, 96, 96, anyAlpha ? PixelFormats.Pbgra32 : PixelFormats.Bgra32, null, px, w * 4);
        }
        // 큰 아이콘이 없는 옛 프로그램은 256 캔버스 가운데에 작게 그려져 온다 → 진한 부분만 잘라서 돌려준다
        static BitmapSource CropSmall(BitmapSource s)
        {
            int w = s.PixelWidth, h = s.PixelHeight; if (w < 128) return s; byte[] px = new byte[w * h * 4]; s.CopyPixels(px, w * 4, 0);
            int x0 = w, y0 = h, x1 = -1, y1 = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (px[(y * w + x) * 4 + 3] >= 170) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            if (x1 < 0 || Math.Max(x1 - x0, y1 - y0) > w * 0.45) return s;
            int side = Math.Max(x1 - x0, y1 - y0) + 5, cx = (x0 + x1) / 2, cy = (y0 + y1) / 2, sx = Math.Max(0, cx - side / 2), sy = Math.Max(0, cy - side / 2);
            side = Math.Min(side, Math.Min(w - sx, h - sy));
            CroppedBitmap c = new CroppedBitmap(s, new Int32Rect(sx, sy, side, side)); return c;
        }
        public static BitmapSource LoadImageFile(string path)
        {
            try
            {
                if (path.EndsWith(".ico", StringComparison.OrdinalIgnoreCase))
                {
                    IconBitmapDecoder d = new IconBitmapDecoder(new Uri(path), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                    BitmapFrame best = d.Frames[0]; foreach (BitmapFrame f in d.Frames) if (f.PixelWidth > best.PixelWidth) best = f; best.Freeze(); return best;
                }
                BitmapImage bi = new BitmapImage(); bi.BeginInit(); bi.CacheOption = BitmapCacheOption.OnLoad; bi.UriSource = new Uri(path); bi.DecodePixelWidth = 256; bi.EndInit(); bi.Freeze(); return bi;
            }
            catch { return null; }
        }

        public static string ResolveLnk(string p)
        {
            try { Type t = Type.GetTypeFromProgID("WScript.Shell"); dynamic sh = Activator.CreateInstance(t); dynamic lk = sh.CreateShortcut(p); return (string)lk.TargetPath; }
            catch { return null; }
        }

        // ── 창 목록 ──
        static readonly HashSet<string> SkipClass = new HashSet<string> { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow" };
        public static List<WinInfo> TopWindows()
        {
            List<WinInfo> r = new List<WinInfo>(); Dictionary<int, string> exe = new Dictionary<int, string>(); int me = System.Diagnostics.Process.GetCurrentProcess().Id;
            EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                try
                {
                    if (!IsWindowVisible(h) || GetWindow(h, 4) != IntPtr.Zero) return true;              // GW_OWNER
                    int ex = GetWindowLong(h, -20); if ((ex & 0x80) != 0 && (ex & 0x40000) == 0) return true; // 툴 창
                    int cloak; if (DwmGetWindowAttribute(h, 14, out cloak, 4) == 0 && cloak != 0) return true;
                    int len = GetWindowTextLength(h); if (len == 0) return true;
                    StringBuilder cls = new StringBuilder(256); GetClassName(h, cls, 256); if (SkipClass.Contains(cls.ToString())) return true;
                    int pid; GetWindowThreadProcessId(h, out pid); if (pid == me) return true;
                    string e; if (!exe.TryGetValue(pid, out e)) { e = ProcPath(pid); exe[pid] = e; }
                    if (e != null && e.EndsWith("ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase)) { int rp = RealPid(h, pid); if (rp != 0) { pid = rp; e = ProcPath(rp); } }
                    if (e == null) return true;
                    StringBuilder t = new StringBuilder(len + 1); GetWindowText(h, t, len + 1);
                    r.Add(new WinInfo { H = h, Pid = pid, Exe = e, Title = t.ToString() });
                }
                catch { }
                return true;
            }, IntPtr.Zero);
            return r;
        }
        public static string ProcPath(int pid)
        {
            IntPtr h = OpenProcess(0x1000, false, pid); if (h == IntPtr.Zero) return null;
            try { StringBuilder sb = new StringBuilder(1024); int n = 1024; return QueryFullProcessImageName(h, 0, sb, ref n) ? sb.ToString() : null; }
            finally { CloseHandle(h); }
        }
        public static void Activate(IntPtr h)
        {
            if (IsIconic(h)) ShowWindow(h, 9);
            keybd_event(0x12, 0, 0, IntPtr.Zero); keybd_event(0x12, 0, 2, IntPtr.Zero);     // Alt 를 눌렀다 떼야 포커스를 넘겨받을 수 있다
            SetForegroundWindow(h);
        }
        public static void Minimize(IntPtr h) { ShowWindow(h, 6); }

        // 전경 창이 그 모니터 전체를 덮는지 (게임·영상 전체 화면)
        public static bool ForegroundIsFullscreen(string monitor)
        {
            try
            {
                IntPtr h = GetForegroundWindow(); if (h == IntPtr.Zero) return false;
                StringBuilder cls = new StringBuilder(256); GetClassName(h, cls, 256); if (SkipClass.Contains(cls.ToString())) return false;
                int pid; GetWindowThreadProcessId(h, out pid); if (pid == System.Diagnostics.Process.GetCurrentProcess().Id) return false;
                RECT r; if (!GetWindowRect(h, out r)) return false;
                System.Windows.Forms.Screen sc = System.Windows.Forms.Screen.FromHandle(h); if (monitor != null && sc.DeviceName != monitor) return false; System.Drawing.Rectangle b = sc.Bounds;
                return r.L <= b.Left && r.T <= b.Top && r.R >= b.Right && r.B >= b.Bottom;
            }
            catch { return false; }
        }

        // ── 휴지통 ──
        public static long RecycleCount() { try { SHQUERYRBINFO i = new SHQUERYRBINFO(); i.cbSize = Marshal.SizeOf(typeof(SHQUERYRBINFO)); return SHQueryRecycleBin(null, ref i) == 0 ? i.i64NumItems : 0; } catch { return 0; } }
        public static void EmptyRecycle(IntPtr owner) { try { SHEmptyRecycleBin(owner, null, 0); } catch { } }
        public static void ToRecycle(string path)
        {
            try
            {
                if (System.IO.Directory.Exists(path)) Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(path, Microsoft.VisualBasic.FileIO.UIOption.AllDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
                else Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(path, Microsoft.VisualBasic.FileIO.UIOption.AllDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
            }
            catch { }
        }
        public static void ToggleDesktop() { try { Type t = Type.GetTypeFromProgID("Shell.Application"); dynamic sh = Activator.CreateInstance(t); sh.ToggleDesktop(); } catch { } }
    }
}
