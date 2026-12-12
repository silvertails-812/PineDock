using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

// PineDock — 시작점 + 검증용 명령 (/test, /shot, /ui, /packsheet, /libsheet)
namespace PineDock
{
    static class Program
    {
        static Dictionary<string, string> A = new Dictionary<string, string>();
        static string Arg(string k, string d) { string v; return A.TryGetValue(k, out v) ? v : d; }

        [STAThread]
        static int Main(string[] args)
        {
            for (int i = 0; i < args.Length; i++) { if (!args[i].StartsWith("/")) continue; string k = args[i].Substring(1); string v = (i + 1 < args.Length && !args[i + 1].StartsWith("/")) ? args[++i] : "1"; A[k] = v; }
            if (A.ContainsKey("cfg")) Settings.Dir = Path.GetFullPath(A["cfg"]);
            bool tool = A.ContainsKey("shot") || A.ContainsKey("ui") || A.ContainsKey("packsheet") || A.ContainsKey("libsheet") || A.ContainsKey("test") || A.ContainsKey("hittest") || A.ContainsKey("perf") || A.ContainsKey("dumpicons") || A.ContainsKey("makeico");
            bool created; System.Threading.Mutex mx = new System.Threading.Mutex(true, tool ? "PineDockTool" + Guid.NewGuid() : "PineDockSingleton", out created);
            if (!created) return 0;
            Application app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; Ui.InstallStyles(app);
            int code = 0;
            app.Startup += delegate
            {
                try
                {
                    if (A.ContainsKey("test")) { code = Tests.Run(A["test"]); app.Shutdown(); return; }
                    if (A.ContainsKey("makeico")) { MakeIco(A["makeico"]); app.Shutdown(); return; }
                    if (A.ContainsKey("dumpicons")) { Sheets.Dump(A["dumpicons"]); app.Shutdown(); return; }
                    if (A.ContainsKey("packsheet")) { Sheets.Packs(A["packsheet"], Settings.Load()); app.Shutdown(); return; }
                    if (A.ContainsKey("libsheet")) { Sheets.Library(A["libsheet"], int.Parse(Arg("pack", "1")), int.Parse(Arg("theme", "1"))); app.Shutdown(); return; }
                    Settings st = Settings.Load();
                    if (A.ContainsKey("theme")) st.Theme = int.Parse(A["theme"]); if (A.ContainsKey("shape")) st.Shape = int.Parse(A["shape"]); if (A.ContainsKey("pack")) st.Pack = int.Parse(A["pack"]);
                    if (A.ContainsKey("size")) st.Size = int.Parse(A["size"]); if (A.ContainsKey("edge")) st.Edge = int.Parse(A["edge"]); if (A.ContainsKey("mag")) st.Mag = int.Parse(A["mag"]); st.Clamp();
                    DockWindow dock = new DockWindow(st, tool);
                    if (A.ContainsKey("hover")) dock.fakeMouseX = double.Parse(A["hover"]);
                    dock.Show();
                    if (A.ContainsKey("shot")) Later(900, delegate { if (A.ContainsKey("drag")) { string[] p = A["drag"].Split(','); dock.SimDrag(double.Parse(p[0]), double.Parse(p[1])); } dock.ShotTo(A["shot"], Arg("bg", "dark")); app.Shutdown(); });
                    else if (A.ContainsKey("perf")) Later(800, delegate { dock.PerfRun(A["perf"], double.Parse(Arg("secs", "6"))); });
                    else if (A.ContainsKey("hittest")) Later(900, delegate { string r = dock.HitCheck(); File.WriteAllText(A["hittest"], (r.Contains("실패") || r.StartsWith("0/") ? "FAIL " : "PASS ") + "아이콘 클릭 위치 판정 " + r, System.Text.Encoding.UTF8); app.Shutdown(); });
                    else if (A.ContainsKey("ui")) ShotUi(dock, A["ui"], Arg("out", "ui.png"), app);
                    else app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                }
                catch (Exception ex) { File.WriteAllText(Path.Combine(Path.GetTempPath(), "PineDock-error.txt"), ex.ToString()); if (tool) { Console.Error.WriteLine(ex); code = 2; app.Shutdown(); } else throw; }
            };
            app.DispatcherUnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e)
            {
                try { File.AppendAllText(Path.Combine(Settings.Dir, "error.log"), DateTime.Now + "\r\n" + e.Exception + "\r\n\r\n"); } catch { }
                e.Handled = true; if (tool) { code = 3; app.Shutdown(); }
            };
            app.Run(); GC.KeepAlive(mx); return code;
        }

        // exe 아이콘: 로고를 256/48/32/16 PNG 로 담은 .ico
        static void MakeIco(string path)
        {
            int[] sizes = { 256, 48, 32, 16 }; List<byte[]> pngs = new List<byte[]>();
            foreach (int s in sizes)
            {
                BitmapSource b = s == 256 ? Brand.Logo(256) : (BitmapSource)new TransformedBitmap(Brand.Logo(256), new ScaleTransform(s / 256.0, s / 256.0));
                PngBitmapEncoder e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); MemoryStream ms = new MemoryStream(); e.Save(ms); pngs.Add(ms.ToArray());
            }
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            using (BinaryWriter w = new BinaryWriter(File.Create(path)))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length); int off = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++) { w.Write((byte)(sizes[i] % 256)); w.Write((byte)(sizes[i] % 256)); w.Write((byte)0); w.Write((byte)0); w.Write((short)1); w.Write((short)32); w.Write(pngs[i].Length); w.Write(off); off += pngs[i].Length; }
                foreach (byte[] p in pngs) w.Write(p);
            }
        }
        public static void Later(int ms, Action a) { DispatcherTimer d = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) }; d.Tick += delegate { d.Stop(); a(); }; d.Start(); }

        // 창 하나를 띄우고 PNG 로 저장 (settings0~4, picker, finder, stack)
        static void ShotUi(DockWindow dock, string name, string outPath, Application app)
        {
            Window w;
            if (name.StartsWith("settings")) { SettingsWin.Open(dock, int.Parse(name.Substring(8))); w = SettingsWin.Current.Win; }
            else if (name == "picker") { Item it = dock.items.Find(delegate(Item q) { return !q.IsSep && q.Kind == "app"; }); w = Picker.Open(dock, it); }
            else if (name == "finder") w = Finder.Open(dock);
            else if (name == "ask") { Grid b; w = Ui.Frame("이름 바꾸기", 380, 170, out b); w.Show(); }
            else
            {
                Item f = dock.items.Find(delegate(Item q) { return q.Kind == "folder"; }) ?? new Item { Kind = "folder", Path = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), Label = "문서" };
                w = Stack.Build(f, new Point(700, 800), false); w.Show();
            }
            Later(2200, delegate
            {
                try
                {
                    w.UpdateLayout(); Visual c = w; int pw = (int)Math.Ceiling(w.ActualWidth), ph = (int)Math.Ceiling(w.ActualHeight);
                    RenderTargetBitmap rtb = new RenderTargetBitmap(pw * 2, ph * 2, 192, 192, PixelFormats.Pbgra32);
                    DrawingVisual bg = new DrawingVisual(); using (DrawingContext dc = bg.RenderOpen()) dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(0x3A, 0x45, 0x60), Color.FromRgb(0x6A, 0x5A, 0x78), 30), null, new Rect(0, 0, pw, ph));
                    rtb.Render(bg); rtb.Render(c);
                    PngBitmapEncoder enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(rtb)); using (FileStream fs = File.Create(outPath)) enc.Save(fs);
                }
                catch (Exception ex) { File.WriteAllText(outPath + ".err.txt", ex.ToString()); }
                app.Shutdown();
            });
        }
    }

    // 한눈에 보는 시트: 팩 × 샘플 아이콘, 라이브러리 전체
    static class Sheets
    {
        static void Save(Visual v, int w, int h, string path)
        {
            RenderTargetBitmap rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); rtb.Render(v);
            PngBitmapEncoder enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(rtb)); using (FileStream fs = File.Create(path)) enc.Save(fs);
        }
        static FormattedText Txt(string s, double size, Brush b) { return new FormattedText(s, System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface("Malgun Gothic"), size, b, 1.0); }

        // 샘플: 아는 앱(라이브러리) + 모르는 앱(실루엣) + 파일/폴더/특수
        public static List<Item> Samples()
        {
            string sys = Environment.GetFolderPath(Environment.SpecialFolder.System), win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            List<Item> l = new List<Item> {
                new Item { Kind = "app", Path = win + "\\explorer.exe", Label = "파일 탐색기" }, new Item { Kind = "app", Path = "C:\\x\\chrome.exe", Label = "Chrome" },
                new Item { Kind = "app", Path = "C:\\x\\KakaoTalk.exe", Label = "카카오톡" }, new Item { Kind = "app", Path = "C:\\x\\Code.exe", Label = "VS Code" },
                new Item { Kind = "app", Path = sys + "\\calc.exe", Label = "계산기" }, new Item { Kind = "app", Path = "C:\\x\\steam.exe", Label = "Steam" },
                new Item { Kind = "app", Path = sys + "\\mmc.exe", Label = "(모르는 앱) mmc" }, new Item { Kind = "app", Path = sys + "\\charmap.exe", Label = "(모르는 앱) 문자표" },
                new Item { Kind = "app", Path = sys + "\\magnify.exe", Label = "(모르는 앱) 돋보기" },
                new Item { Kind = "folder", Path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"), Label = "다운로드" },
                new Item { Kind = "trash", Label = "휴지통" } };
            foreach (Item it in l) Faces.Prepare(it); return l;
        }
        public static void Packs(string path, Settings st)
        {
            List<Item> s = Samples(); int cell = 76, lw = 120, W = lw + s.Count * cell + 20, H = 40 + IconStyle.PackNames.Length * (cell + 6) + 10;
            DrawingVisual dv = new DrawingVisual();
            using (DrawingContext dc = dv.RenderOpen())
            {
                dc.DrawRectangle(new LinearGradientBrush(Color.FromRgb(0x2B, 0x3A, 0x67), Color.FromRgb(0xC4, 0x7A, 0x9C), 20), null, new Rect(0, 0, W, H));
                for (int j = 0; j < s.Count; j++) { FormattedText t = Txt(s[j].Label.Replace("(모르는 앱) ", "?"), 10, Brushes.White); t.MaxTextWidth = cell - 4; t.MaxLineCount = 1; t.Trimming = TextTrimming.CharacterEllipsis; dc.DrawText(t, new Point(lw + j * cell + 4, 14)); }
                for (int p = 0; p < IconStyle.PackNames.Length; p++)
                {
                    double y = 40 + p * (cell + 6); dc.DrawText(Txt(p + " " + IconStyle.PackNames[p], 13, Brushes.White), new Point(10, y + cell / 2 - 9));
                    for (int j = 0; j < s.Count; j++) dc.DrawImage(Faces.Make(s[j], p, st.Theme, st.Shape, "auto", -1), new Rect(lw + j * cell + 4, y, cell - 8, cell - 8));
                }
            }
            Save(dv, W, H, path);
        }
        // 디버그: 샘플 원래 아이콘과 실루엣을 파일로
        public static void Dump(string dir)
        {
            Directory.CreateDirectory(dir); int i = 0;
            foreach (Item it in Samples())
            {
                i++; if (it.Orig == null) continue; SavePng(it.Orig, Path.Combine(dir, i + "_orig.png"));
                BitmapSource m = ToneKit.Silhouette(it.Orig); if (m != null) SavePng(m, Path.Combine(dir, i + "_mask.png"));
                File.AppendAllText(Path.Combine(dir, "info.txt"), i + " " + it.Label + " " + it.Orig.PixelWidth + "x" + it.Orig.PixelHeight + " " + it.Orig.Format + "\r\n");
            }
        }
        static void SavePng(BitmapSource b, string p) { PngBitmapEncoder e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using (FileStream fs = File.Create(p)) e.Save(fs); }
        public static void Library(string path, int pack, int theme)
        {
            int cols = 12, cell = 84, rows = (IconLib.All.Count + cols - 1) / cols, W = cols * cell + 20, H = rows * (cell + 18) + 20;
            DrawingVisual dv = new DrawingVisual();
            using (DrawingContext dc = dv.RenderOpen())
            {
                dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x15, 0x17, 0x1D)), null, new Rect(0, 0, W, H));
                for (int i = 0; i < IconLib.All.Count; i++)
                {
                    LibIcon li = IconLib.All[i]; double x = 10 + (i % cols) * cell, y = 10 + (i / cols) * (cell + 18);
                    dc.DrawImage(Faces.Lib(li, -1, pack, theme, 0), new Rect(x + 12, y, cell - 24, cell - 24));
                    FormattedText t = Txt(li.Name, 10.5, Brushes.Gainsboro); t.MaxTextWidth = cell; t.TextAlignment = TextAlignment.Center; t.MaxLineCount = 1; dc.DrawText(t, new Point(x, y + cell - 20));
                }
            }
            Save(dv, W, H, path);
        }
    }

    // 자동 점검: 결과를 파일로 (PASS/FAIL 줄)
    static class Tests
    {
        static StringBuilder log = new StringBuilder(); static int fail;
        static void Ok(bool c, string name) { log.AppendLine((c ? "PASS " : "FAIL ") + name); if (!c) fail++; }
        public static int Run(string outPath)
        {
            try { Body(); } catch (Exception ex) { Ok(false, "예외: " + ex); }
            log.AppendLine(fail == 0 ? "ALL PASS" : fail + " FAIL"); File.WriteAllText(outPath, log.ToString(), Encoding.UTF8); return fail == 0 ? 0 : 1;
        }
        static string Key(string kind, string path, string label) { Item it = new Item { Kind = kind, Path = path, Label = label }; Match m = IconLib.Find(it); return m == null ? null : m.Key; }
        static void Body()
        {
            // 1. 라이브러리
            Ok(IconLib.All.Count >= 70, "라이브러리 70개 이상 (" + IconLib.All.Count + ")");
            List<string> missing = new List<string>(); HashSet<string> keys = new HashSet<string>();
            foreach (LibIcon li in IconLib.All) { if (!IconStyle.HasGlyph(li.Code)) missing.Add(li.Key); if (!keys.Add(li.Key)) missing.Add("중복:" + li.Key); if (string.IsNullOrEmpty(li.Name)) missing.Add("이름없음:" + li.Key); }
            Ok(missing.Count == 0, "모든 글리프가 글꼴에 있고 키가 겹치지 않음 " + string.Join(",", missing.ToArray()));
            // 2. 자동 매칭
            string[][] cases = {
                new[] { "app", "C:\\P\\Google\\Chrome\\Application\\chrome.exe", "Chrome", "browser" }, new[] { "app", "C:\\K\\KakaoTalk.exe", "카카오톡", "chat" },
                new[] { "app", "C:\\U\\Code.exe", "Visual Studio Code", "code" }, new[] { "app", "C:\\S\\steam.exe", "Steam", "game" },
                new[] { "app", "C:\\W\\System32\\notepad.exe", "메모장", "notepad" }, new[] { "app", "C:\\W\\System32\\calc.exe", "계산기", "calc" },
                new[] { "app", "C:\\H\\Hwp.exe", "한글", "hwp" }, new[] { "app", "C:\\M\\Discord.lnk", "Discord", "chats" },
                new[] { "file", "C:\\d\\report.pdf", "report", "pdf" }, new[] { "file", "C:\\d\\a.xlsx", "a", "sheet" }, new[] { "file", "C:\\d\\x.hwp", "x", "hwp" },
                new[] { "folder", "C:\\Users\\a\\Downloads", "다운로드", "download" }, new[] { "folder", "C:\\Users\\a\\Desktop\\coding", "coding", "code" },
                new[] { "uri", "ms-settings:", "설정", "settings" }, new[] { "trash", "", "휴지통", "trash" },
                new[] { "app", "C:\\x\\Photoshop.exe", "Adobe Photoshop 2025", "brush" }, new[] { "app", "C:\\x\\Spotify.exe", "Spotify", "music" }, new[] { "app", "C:\\x\\obs64.exe", "OBS Studio", "record" },
                new[] { "uri", "ms-paint:", "그림판", "paint" }, new[] { "app", "C:\\E\\msedge.exe", "Edge", "world" }, new[] { "app", "C:\\F\\firefox.exe", "Firefox", "fire" } };
            foreach (string[] c in cases) { string k = Key(c[0], c[1], c[2]); Ok(k == c[3], "매칭 " + c[2] + " → " + c[3] + (k == c[3] ? "" : " (실제: " + (k ?? "없음") + ")")); }
            Ok(Key("app", "C:\\x\\zzqwe.exe", "Zzqwe") == null, "모르는 앱은 매칭 없음 → 실루엣");
            Ok(Key("app", "C:\\x\\linear.exe", "Linear") == null, "짧은 토큰이 엉뚱하게 걸리지 않음 (line ≠ linear)");
            // 3. 저장 형식
            Item old = Item.Parse("C:\\Windows\\explorer.exe\t파일 탐색기\t1"); Ok(old != null && old.Kind == "app" && old.Label == "파일 탐색기" && old.Icon == "auto", "예전 3열 형식 읽기");
            Item n1 = new Item { Kind = "folder", Path = "C:\\a b", Label = "폴더", Icon = "lib:star", Hue = 120, Stack = true }; Item n2 = Item.Parse(n1.Line());
            Ok(n2.Kind == "folder" && n2.Path == "C:\\a b" && n2.Icon == "lib:star" && n2.Hue == 120 && n2.Stack, "새 형식 저장/읽기 왕복");
            string tmp = Path.Combine(Path.GetTempPath(), "pinedock-test-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(tmp);
            Settings s1 = new Settings { Theme = 3, Pack = 7, AutoHide = true, Edge = 1 }; string bf = Path.Combine(tmp, "b.pinedock"); List<Item> its = new List<Item> { n1, new Item { Kind = "sep" } };
            Store.Export(bf, s1, its); Settings s2 = new Settings(); List<Item> got = new List<Item>(); bool okImp = Store.Import(bf, s2, got);
            Ok(okImp && s2.Theme == 3 && s2.Pack == 7 && s2.AutoHide && s2.Edge == 1 && got.Count == 2 && got[1].IsSep, "백업 내보내기/가져오기 왕복");
            Store.SaveItems(Path.Combine(tmp, "items.cfg"), its); Ok(Store.LoadItems(Path.Combine(tmp, "items.cfg")).Count == 2, "항목 파일 저장/읽기");
            try { Directory.Delete(tmp, true); } catch { }
            Ok(Store.Defaults().Count >= 6, "기본 세트 " + Store.Defaults().Count + "개");
            // 4. 굽기: 모든 팩 × 모양 × 재료
            List<Item> smp = Sheets.Samples(); int bad = 0, total = 0;
            for (int p = 0; p < IconStyle.PackNames.Length; p++) for (int sh = 0; sh < 5; sh++) foreach (Item it in smp)
            {
                total++; BitmapSource b = Faces.Make(it, p, p % Theme.All.Length, sh, "auto", -1);
                if (b == null || b.PixelWidth < 64 || Ink(b) < 0.03) bad++;
            }
            Ok(bad == 0, "아이콘 굽기 " + total + "개 모두 그려짐 (빈 그림 " + bad + ")");
            Item unk = smp.Find(delegate(Item q) { return q.Label.Contains("mmc"); });
            Ok(unk.Orig != null && ToneKit.Silhouette(unk.Orig) != null, "모르는 앱 실루엣 만들기");
        }
        static double Ink(BitmapSource b) { int w, h; byte[] px = ToneKit.Read(b, out w, out h); int n = 0; for (int i = 3; i < px.Length; i += 4) if (px[i] > 30) n++; return n / (double)(w * h); }
    }
}
