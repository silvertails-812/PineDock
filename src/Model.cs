using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace PineDock
{
    class Settings
    {
        public int Theme = 0, Shape = 0, Size = 1, Mag = 1, Pack = 1, Edge = 0, Monitor = 0;
        public bool AutoHide = false, ShowRunning = true, HideFullscreen = true, Bounce = true, Labels = true, AutoStyleNew = true, Hotkey = true;
        public static string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PineDock");
        static string CfgFile { get { return Path.Combine(Dir, "settings.cfg"); } }
        public static string ItemsFile { get { return Path.Combine(Dir, "items.cfg"); } }

        static readonly string[] IntKeys = { "theme", "shape", "size", "mag", "pack", "edge", "monitor" };
        static readonly string[] BoolKeys = { "autohide", "running", "fullscreen", "bounce", "labels", "autostyle", "hotkey" };
        int GetI(int k) { switch (k) { case 0: return Theme; case 1: return Shape; case 2: return Size; case 3: return Mag; case 4: return Pack; case 5: return Edge; default: return Monitor; } }
        void SetI(int k, int v) { switch (k) { case 0: Theme = v; break; case 1: Shape = v; break; case 2: Size = v; break; case 3: Mag = v; break; case 4: Pack = v; break; case 5: Edge = v; break; default: Monitor = v; break; } }
        bool GetB(int k) { switch (k) { case 0: return AutoHide; case 1: return ShowRunning; case 2: return HideFullscreen; case 3: return Bounce; case 4: return Labels; case 5: return AutoStyleNew; default: return Hotkey; } }
        void SetB(int k, bool v) { switch (k) { case 0: AutoHide = v; break; case 1: ShowRunning = v; break; case 2: HideFullscreen = v; break; case 3: Bounce = v; break; case 4: Labels = v; break; case 5: AutoStyleNew = v; break; default: Hotkey = v; break; } }

        public List<string> ToLines()
        {
            List<string> l = new List<string>();
            for (int k = 0; k < IntKeys.Length; k++) l.Add(IntKeys[k] + "=" + GetI(k));
            for (int k = 0; k < BoolKeys.Length; k++) l.Add(BoolKeys[k] + "=" + (GetB(k) ? 1 : 0));
            return l;
        }
        public void ReadLine(string ln)
        {
            int p = ln.IndexOf('='); if (p <= 0) return; string key = ln.Substring(0, p).Trim(); int v; if (!int.TryParse(ln.Substring(p + 1).Trim(), out v)) return;
            int i = Array.IndexOf(IntKeys, key); if (i >= 0) { SetI(i, v); return; }
            i = Array.IndexOf(BoolKeys, key); if (i >= 0) SetB(i, v != 0);
        }
        public void Clamp()
        {
            Theme = Math.Max(0, Math.Min(Theme, 6)); Shape = Math.Max(0, Math.Min(Shape, 4)); Size = Math.Max(0, Math.Min(Size, 3)); Mag = Math.Max(0, Math.Min(Mag, 2));
            Pack = Math.Max(0, Math.Min(Pack, IconStyle.PackNames.Length - 1)); Edge = Math.Max(0, Math.Min(Edge, 1)); Monitor = Math.Max(0, Monitor);
        }
        public static Settings Load()
        {
            Settings s = new Settings();
            try { if (File.Exists(CfgFile)) foreach (string ln in File.ReadAllLines(CfgFile)) s.ReadLine(ln); } catch { }
            s.Clamp(); return s;
        }
        public void Save() { try { Directory.CreateDirectory(Dir); File.WriteAllLines(CfgFile, ToLines().ToArray(), Encoding.UTF8); } catch { } }
    }

    // 독 항목: 저장되는 값 + 화면용 값
    class Item
    {
        // kind: app(실행 파일·바로가기), folder, file, uri(ms-settings: 등), sep(구분선), trash, desktop, run(고정 안 된 실행 중 앱)
        public string Kind = "app", Path = "", Label = "", Icon = "auto", Args = "";
        public int Hue = -1; public bool Stack;

        public BitmapSource Orig, Face; public string ExePath, ProcName; public List<WinInfo> Wins = new List<WinInfo>();
        public Grid Root; public Image Img; public StackPanel Dots; public double Scale = 1, BounceT = 0, Pos, Fade = 1; public bool Pinned = true; public BitmapSource[] Levels; public double[] LevelK; public int Level;

        public bool IsSep { get { return Kind == "sep"; } }
        public string Line() { return string.Join("\t", new string[] { Kind, Path, Label, Icon, Hue.ToString(), Args.Replace('\t', ' '), Stack ? "stack" : "" }); }

        public static Item Parse(string ln)
        {
            string[] p = ln.Split('\t'); if (p.Length == 0 || p[0].Length == 0) return null;
            Item it = new Item();
            if (Array.IndexOf(Kinds, p[0]) >= 0)
            {
                it.Kind = p[0]; it.Path = p.Length > 1 ? p[1] : ""; it.Label = p.Length > 2 ? p[2] : ""; it.Icon = p.Length > 3 && p[3].Length > 0 ? p[3] : "auto";
                int h; if (p.Length > 4 && int.TryParse(p[4], out h)) it.Hue = h; it.Args = p.Length > 5 ? p[5] : ""; it.Stack = p.Length > 6 && p[6] == "stack";
            }
            else   // 1·2단계 형식: 경로 \t 이름 \t 톤
            {
                it.Path = p[0]; it.Label = p.Length > 1 ? p[1] : System.IO.Path.GetFileNameWithoutExtension(p[0]); it.Kind = GuessKind(it.Path);
                it.Icon = "auto"; if (it.Kind == "folder") it.Stack = true;
            }
            return it;
        }
        public static readonly string[] Kinds = { "app", "folder", "file", "uri", "sep", "trash", "desktop" };
        public static string GuessKind(string path)
        {
            if (path.Contains(":") && !path.Contains(":\\") && !path.StartsWith("\\\\")) return "uri";
            if (Directory.Exists(path)) return "folder";
            string ext = System.IO.Path.GetExtension(path).ToLowerInvariant();
            if (ext == ".exe" || ext == ".lnk" || ext == ".appref-ms" || ext == ".bat" || ext == ".cmd") return "app";
            return "file";
        }
        public static Item FromPath(string path, bool autoStyle)
        {
            Item it = new Item { Path = path, Kind = GuessKind(path), Icon = autoStyle ? "auto" : "orig" };
            string nm = System.IO.Path.GetFileNameWithoutExtension(path.TrimEnd('\\')); if (string.IsNullOrEmpty(nm)) nm = path;
            if (it.Kind == "app" && path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                try { string d = System.Diagnostics.FileVersionInfo.GetVersionInfo(path).FileDescription; if (!string.IsNullOrEmpty(d) && d.Trim().Length < 28) nm = d.Trim(); } catch { }
            }
            it.Label = nm; if (it.Kind == "folder") it.Stack = true; return it;
        }
    }

    static class Store
    {
        public const string Header = "#pinedock2";
        public static List<Item> LoadItems(string file)
        {
            List<Item> l = new List<Item>();
            try { if (File.Exists(file)) foreach (string ln in File.ReadAllLines(file, Encoding.UTF8)) { if (ln.StartsWith("#") || ln.Trim().Length == 0) continue; Item it = Item.Parse(ln); if (it != null) l.Add(it); } } catch { }
            return l;
        }
        public static void SaveItems(string file, List<Item> items)
        {
            try
            {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file)); List<string> l = new List<string> { Header };
                foreach (Item it in items) if (it.Pinned) l.Add(it.Line());
                string tmp = file + ".tmp"; File.WriteAllLines(tmp, l.ToArray(), Encoding.UTF8);   // 다 쓴 다음에 바꿔치기 (쓰다 끊겨도 원본 보존)
                if (File.Exists(file)) File.Replace(tmp, file, file + ".bak"); else File.Move(tmp, file);
            }
            catch { }
        }

        // 처음 실행할 때 기본 세트
        public static List<Item> Defaults()
        {
            List<Item> l = new List<Item>();
            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows), sys = Environment.GetFolderPath(Environment.SpecialFolder.System);
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), pf86 = Environment.GetEnvironmentVariable("ProgramFiles(x86)") ?? pf, local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            Action<string, string> app = delegate(string p, string n) { if (File.Exists(p)) l.Add(new Item { Kind = "app", Path = p, Label = n }); };
            app(win + "\\explorer.exe", "파일 탐색기");
            string chrome = FirstFile(pf + "\\Google\\Chrome\\Application\\chrome.exe", pf86 + "\\Google\\Chrome\\Application\\chrome.exe", local + "\\Google\\Chrome\\Application\\chrome.exe");
            if (chrome != null) app(chrome, "Chrome");
            app(FirstFile(pf86 + "\\Microsoft\\Edge\\Application\\msedge.exe", pf + "\\Microsoft\\Edge\\Application\\msedge.exe") ?? "", "Edge");
            app(sys + "\\notepad.exe", "메모장"); app(sys + "\\calc.exe", "계산기");
            string paint = FirstFile(sys + "\\mspaint.exe", local + "\\Microsoft\\WindowsApps\\mspaint.exe");   // Win11 새 그림판은 System32 에 없다
            if (paint != null) app(paint, "그림판"); else l.Add(new Item { Kind = "uri", Path = "ms-paint:", Label = "그림판" });
            string wt = local + "\\Microsoft\\WindowsApps\\wt.exe"; app(File.Exists(wt) ? wt : sys + "\\cmd.exe", "터미널");
            l.Add(new Item { Kind = "uri", Path = "ms-settings:", Label = "설정", Icon = "lib:settings" });
            l.Add(new Item { Kind = "sep" });
            string dl = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            if (Directory.Exists(dl)) l.Add(new Item { Kind = "folder", Path = dl, Label = "다운로드", Stack = true });
            l.Add(new Item { Kind = "desktop", Label = "바탕화면 보기" });
            l.Add(new Item { Kind = "trash", Label = "휴지통" });
            return l;
        }
        static string FirstFile(params string[] ps) { foreach (string p in ps) if (File.Exists(p)) return p; return null; }

        // 백업: 설정 + 항목을 한 파일로
        public static void Export(string file, Settings s, List<Item> items)
        {
            List<string> l = new List<string> { "#pinedock-backup", "[settings]" }; l.AddRange(s.ToLines()); l.Add("[items]");
            foreach (Item it in items) if (it.Pinned) l.Add(it.Line());
            File.WriteAllLines(file, l.ToArray(), Encoding.UTF8);
        }
        public static bool Import(string file, Settings s, List<Item> items)
        {
            string[] lines = File.ReadAllLines(file, Encoding.UTF8); if (lines.Length == 0 || lines[0] != "#pinedock-backup") return false;
            string sec = ""; List<Item> got = new List<Item>();
            foreach (string ln in lines) { if (ln.StartsWith("[")) { sec = ln; continue; } if (sec == "[settings]") s.ReadLine(ln); else if (sec == "[items]") { Item it = Item.Parse(ln); if (it != null) got.Add(it); } }
            s.Clamp(); items.Clear(); items.AddRange(got); return true;
        }
    }
}
