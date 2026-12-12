using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PineDock
{
    // 항목 → 최종 아이콘. 새 항목도 여기서 현재 스타일 팩으로 자동으로 만들어진다
    static class Faces
    {
        static readonly Dictionary<string, BitmapSource> cache = new Dictionary<string, BitmapSource>();
        static readonly Dictionary<string, BitmapSource> maskCache = new Dictionary<string, BitmapSource>();
        static readonly Dictionary<string, int> hueCache = new Dictionary<string, int>();
        static readonly Dictionary<string, string> ProcAlias = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "calc", "CalculatorApp" }, { "wt", "WindowsTerminal" }, { "ms-teams", "ms-teams" } };

        // 실행 파일 경로·원래 아이콘 읽기
        public static void Prepare(Item it)
        {
            if (it.Kind == "app")
            {
                string target = it.Path;
                if (it.Path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) { string t = Native.ResolveLnk(it.Path); if (!string.IsNullOrEmpty(t)) target = t; }
                if (target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) { it.ExePath = target; string n = Path.GetFileNameWithoutExtension(target); string a; it.ProcName = ProcAlias.TryGetValue(n, out a) ? a : n; }
            }
            if (it.Kind == "uri" && it.Path.StartsWith("ms-paint", StringComparison.OrdinalIgnoreCase)) it.ProcName = "mspaint";
            // 스토어 앱 실행 별칭(WindowsApps\*.exe)과 calc.exe 껍데기는 아이콘이 밋밋한 창 모양 → 원래 아이콘을 쓰지 않고 라이브러리로
            string ep = it.ExePath ?? it.Path ?? "";
            if (ep.IndexOf("\\WindowsApps\\", StringComparison.OrdinalIgnoreCase) >= 0 || Path.GetFileName(ep).Equals("calc.exe", StringComparison.OrdinalIgnoreCase)) { it.Orig = null; return; }
            if (it.Orig == null && (it.Kind == "app" || it.Kind == "file" || it.Kind == "folder" || it.Kind == "run")) it.Orig = Native.LoadIcon(it.Kind == "run" ? it.ExePath : it.Path, 256);
        }

        public static int HashHue(string s) { int h = 17; foreach (char c in s ?? "") h = h * 31 + c; return ((h % 360) + 360) % 360; }

        public static BitmapSource Make(Item it, Settings st) { return Make(it, st.Pack, st.Theme, st.Shape, it.Icon, it.Hue); }
        public static BitmapSource Make(Item it, int pack, int theme, int shape, string spec, int hueOverride)
        {
            if (it.IsSep) return null;
            string key = string.Join("|", new string[] { it.Kind, it.Path, it.ExePath ?? "", spec, hueOverride.ToString(), pack.ToString(), theme.ToString(), shape.ToString() });
            BitmapSource r; if (cache.TryGetValue(key, out r)) return r;
            IconSrc src = new IconSrc(); double hue = -1; Match m = IconLib.Find(it);
            if (spec.StartsWith("file:")) { src.Raw = Native.LoadImageFile(spec.Substring(5)); src.RawFull = true; }
            else if (spec.StartsWith("lib:")) { LibIcon li = IconLib.Get(spec.Substring(4)) ?? IconLib.Get("apps"); src.Geo = IconStyle.Glyph(li.Code); hue = (m != null && m.Key == li.Key) ? m.Hue : li.Hue; }
            else if (spec == "orig" && it.Orig != null) { src.Raw = Trimmed(it); hue = OrigHue(it); }
            else if (pack == 0 && it.Orig != null && it.Kind != "folder") { src.Raw = Trimmed(it); hue = OrigHue(it); }
            else if (m != null) { src.Geo = IconStyle.Glyph(IconLib.Get(m.Key).Code); hue = m.Hue; }
            else if (it.Orig != null)
            {
                // 모르는 앱: 원래 아이콘의 실루엣 + 대표 색 → 현재 스타일로
                string mk = it.Path; if (!maskCache.TryGetValue(mk, out src.Mask)) { src.Mask = ToneKit.Silhouette(it.Orig); maskCache[mk] = src.Mask; }
                if (src.Mask == null) src.Raw = it.Orig; hue = OrigHue(it);
            }
            else { src.Geo = IconStyle.Glyph(IconLib.Get("apps").Code); }
            if (hue < 0) hue = HashHue(it.Label + it.Path);
            if (hueOverride >= 0) hue = hueOverride;
            try { r = IconStyle.Bake(src, hue, pack, Theme.All[theme], shape); } catch { r = it.Orig; }
            if (cache.Count > 800) cache.Clear();   // 테마·팩을 계속 바꿔도 메모리가 끝없이 늘지 않게
            cache[key] = r; return r;
        }
        static readonly Dictionary<string, BitmapSource> trimCache = new Dictionary<string, BitmapSource>();
        static BitmapSource Trimmed(Item it) { BitmapSource t; if (!trimCache.TryGetValue(it.Path, out t)) { t = ToneKit.Trim(it.Orig); trimCache[it.Path] = t; } return t; }
        static int OrigHue(Item it)
        {
            int h; if (hueCache.TryGetValue(it.Path, out h)) return h;
            h = ToneKit.HueOf(it.Orig); hueCache[it.Path] = h; return h;
        }
        // 독에 올릴 그림: 그림자를 미리 구워 넣고, 화면에서 가장 크게 보일 픽셀 크기로 맞춘다 (매 프레임 효과 계산 없음)
        static readonly Dictionary<BitmapSource, Dictionary<string, BitmapSource>> dockCache = new Dictionary<BitmapSource, Dictionary<string, BitmapSource>>();
        public const double ShadowPad = 0.16;
        public static BitmapSource ForDock(BitmapSource face, int px, Color? glow, out double padK)
        {
            padK = ShadowPad; if (face == null) return null; px = Math.Max(24, Math.Min(512, px));
            string k = px + "|" + (glow.HasValue ? glow.Value.ToString() : ""); Dictionary<string, BitmapSource> m; BitmapSource r;
            if (!dockCache.TryGetValue(face, out m)) { m = new Dictionary<string, BitmapSource>(); dockCache[face] = m; }
            if (m.TryGetValue(k, out r)) return r;
            int pad = (int)Math.Round(px * ShadowPad), full = px + pad * 2;
            System.Windows.Controls.Image im = new System.Windows.Controls.Image { Source = face, Width = px, Height = px, Stretch = System.Windows.Media.Stretch.Fill };
            RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
            im.Effect = glow.HasValue ? new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = px * 0.18, ShadowDepth = 0, Color = glow.Value, Opacity = 0.7 }
                                      : new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = px * 0.14, ShadowDepth = px * 0.035, Direction = 270, Opacity = 0.30 };
            System.Windows.Controls.Grid g = new System.Windows.Controls.Grid { Width = full, Height = full }; im.Margin = new Thickness(pad); g.Children.Add(im);
            g.Measure(new Size(full, full)); g.Arrange(new Rect(0, 0, full, full)); g.UpdateLayout();
            RenderTargetBitmap rtb = new RenderTargetBitmap(full, full, 96, 96, PixelFormats.Pbgra32); rtb.Render(g); rtb.Freeze();
            if (dockCache.Count > 300) dockCache.Clear();
            m[k] = rtb; return rtb;
        }
        public static void Forget(Item it) { List<string> rm = new List<string>(); foreach (string k in cache.Keys) if (k.Contains("|" + it.Path + "|")) rm.Add(k); foreach (string k in rm) cache.Remove(k); maskCache.Remove(it.Path); }
        // 아이콘 고르기 창 미리보기용: 라이브러리 글리프를 팩으로
        public static BitmapSource Lib(LibIcon li, int hue, int pack, int theme, int shape)
        {
            string key = "lib|" + li.Key + "|" + hue + "|" + pack + "|" + theme + "|" + shape; BitmapSource r; if (cache.TryGetValue(key, out r)) return r;
            r = IconStyle.Bake(new IconSrc { Geo = IconStyle.Glyph(li.Code) }, hue < 0 ? li.Hue : hue, pack, Theme.All[theme], shape); cache[key] = r; return r;
        }
    }

    // PineDock 로고 (솔잎 독) — 창 제목·트레이 아이콘
    static class Brand
    {
        static BitmapSource logo;
        public static BitmapSource Logo(int px)
        {
            if (logo != null) return logo; const int N = 256; DrawingVisual dv = new DrawingVisual();
            using (DrawingContext dc = dv.RenderOpen())
            {
                Geometry sq = IconStyle.Shape(0).Clone(); TransformGroup tg = new TransformGroup(); tg.Children.Add(new ScaleTransform(2.4, 2.4)); tg.Children.Add(new TranslateTransform(8, 8)); sq.Transform = tg;
                dc.DrawGeometry(new LinearGradientBrush(Color.FromRgb(0x5B, 0xE0, 0xAE), Color.FromRgb(0x14, 0x6B, 0x55), 70), null, sq);
                Brush w = Brushes.White; StreamGeometry tree = new StreamGeometry();
                using (StreamGeometryContext c = tree.Open())
                {
                    Action<double, double, double> tri = delegate(double top, double bot, double half) { c.BeginFigure(new Point(128, top), true, true); c.LineTo(new Point(128 + half, bot), true, true); c.LineTo(new Point(128 - half, bot), true, true); };
                    tri(42, 104, 40); tri(74, 140, 56); tri(106, 176, 72);
                }
                dc.DrawGeometry(w, null, tree); dc.DrawRoundedRectangle(w, null, new Rect(116, 170, 24, 28), 4, 4);
                dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(200, 255, 255, 255)), null, new Rect(64, 204, 128, 12), 6, 6);
            }
            RenderTargetBitmap r = new RenderTargetBitmap(N, N, 96, 96, PixelFormats.Pbgra32); r.Render(dv); r.Freeze(); logo = r; return r;
        }
        public static System.Drawing.Icon TrayIcon()
        {
            try
            {
                BitmapSource src = new TransformedBitmap(Logo(256), new ScaleTransform(32.0 / 256, 32.0 / 256));
                PngBitmapEncoder e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(src)); MemoryStream ms = new MemoryStream(); e.Save(ms); ms.Position = 0;
                using (System.Drawing.Bitmap bm = new System.Drawing.Bitmap(ms)) return System.Drawing.Icon.FromHandle(bm.GetHicon());
            }
            catch { return System.Drawing.SystemIcons.Application; }
        }
    }
}
