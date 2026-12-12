using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// 테마(독 막대) + 아이콘 스타일 팩(아이콘 굽기)
namespace PineDock
{
    class Theme
    {
        public string Name; public Brush Bar, BarBorder, Tile, TileBorder; public bool Gray, Gloss, Light; public Color? Glow; public int Hue; public Color Swatch;
        static Color C(string a) { return (Color)ColorConverter.ConvertFromString(a); }
        static Brush Grad(string a, string b) { LinearGradientBrush g = new LinearGradientBrush(C(a), C(b), 90); g.Freeze(); return g; }
        static Brush Solid(string a) { SolidColorBrush s = new SolidColorBrush(C(a)); s.Freeze(); return s; }
        public static readonly Theme[] All = {
            new Theme { Name = "유리", Hue = 205, Swatch = C("#A9C6E8"), Bar = Grad("#40FFFFFF", "#18FFFFFF"), BarBorder = Solid("#66FFFFFF"), Tile = Grad("#55FFFFFF", "#14FFFFFF"), TileBorder = Solid("#80FFFFFF") },
            new Theme { Name = "다크", Hue = 215, Swatch = C("#1C1F27"), Bar = Grad("#E61C1F27", "#E60E1015"), BarBorder = Solid("#33FFFFFF"), Tile = Grad("#FF353A46", "#FF1A1D25"), TileBorder = Solid("#33FFFFFF") },
            new Theme { Name = "라이트", Hue = 220, Light = true, Swatch = C("#EEF0F5"), Bar = Grad("#F0FAFBFD", "#F0E4E7EE"), BarBorder = Solid("#66FFFFFF"), Tile = Grad("#FFFFFFFF", "#FFE6E9F0"), TileBorder = Solid("#22000000") },
            new Theme { Name = "네온", Hue = 190, Swatch = C("#39E6FF"), Bar = Grad("#EE120828", "#EE05030F"), BarBorder = Solid("#FF39E6FF"), Tile = Grad("#FF1A0F38", "#FF090912"), TileBorder = Solid("#FFFF3DDD"), Glow = Color.FromRgb(0x39, 0xE6, 0xFF) },
            new Theme { Name = "솔잎", Hue = 150, Swatch = C("#2E6B4E"), Bar = Grad("#EE16352A", "#EE0B1F17"), BarBorder = Solid("#887FD4A0"), Tile = Grad("#FF24563F", "#FF0F2B20"), TileBorder = Solid("#AA7FD4A0") },
            new Theme { Name = "글로시", Hue = 210, Gloss = true, Swatch = C("#4A5368"), Bar = Grad("#CC2B3040", "#CC07090E"), BarBorder = Solid("#99FFFFFF"), Tile = Grad("#FF4A5368", "#FF0D1018"), TileBorder = Solid("#BBFFFFFF") },
            new Theme { Name = "모노", Hue = 0, Gray = true, Swatch = C("#2A2A2A"), Bar = Grad("#EE2A2A2A", "#EE141414"), BarBorder = Solid("#44FFFFFF"), Tile = Grad("#FF3C3C3C", "#FF1E1E1E"), TileBorder = Solid("#44FFFFFF") }
        };
    }

    // 아이콘 재료: 글리프(벡터) / 실루엣 마스크 / 그대로 그릴 그림
    class IconSrc { public Geometry Geo; public BitmapSource Mask, Raw; public bool RawFull; }

    static class IconStyle
    {
        public static readonly string[] PackNames = { "원본 아이콘", "젤리", "파스텔", "글래스", "네온", "다크", "라이트 모노", "클레이", "테마 톤" };
        public static readonly string[] PackDesc = { "앱 원래 아이콘을 테마 타일 위에", "선명한 그라데이션 + 흰 글리프", "옅은 바탕 + 진한 색 글리프", "반투명 유리 + 광택", "검은 바탕에 빛나는 선", "어두운 바탕 + 색 글리프", "흰 바탕 + 검은 글리프", "말랑한 입체감", "테마 색 한 가지로 통일" };
        public const int N = 256;
        public static readonly string[] ShapeNames = { "스퀴클", "둥근 사각형", "원", "육각형", "모양 없음" };

        public static Geometry Shape(int s)
        {
            Geometry g;
            if (s == 1) g = new RectangleGeometry(new Rect(0, 0, 100, 100), 14, 14);
            else if (s == 2) g = new EllipseGeometry(new Point(50, 50), 50, 50);
            else if (s == 3)
            {
                StreamGeometry sg = new StreamGeometry(); using (StreamGeometryContext c = sg.Open()) { c.BeginFigure(new Point(50, 1), true, true); Point[] p = { new Point(94, 25.5), new Point(94, 74.5), new Point(50, 99), new Point(6, 74.5), new Point(6, 25.5) }; foreach (Point q in p) c.LineTo(q, true, true); }
                g = sg;
            }
            else   // 스퀴클 (초타원 n=5)
            {
                StreamGeometry sg = new StreamGeometry(); using (StreamGeometryContext c = sg.Open())
                {
                    for (int i = 0; i <= 160; i++)
                    {
                        double t = i / 160.0 * Math.PI * 2, ct = Math.Cos(t), st = Math.Sin(t);
                        Point p = new Point(50 + 50 * Math.Sign(ct) * Math.Pow(Math.Abs(ct), 2.0 / 5), 50 + 50 * Math.Sign(st) * Math.Pow(Math.Abs(st), 2.0 / 5));
                        if (i == 0) c.BeginFigure(p, true, true); else c.LineTo(p, true, true);
                    }
                }
                g = sg;
            }
            g.Freeze(); return g;
        }

        // ── 글리프 ──
        static Typeface face; static Dictionary<int, Geometry> glyphCache = new Dictionary<int, Geometry>();
        public static Geometry Glyph(int code)
        {
            Geometry g; if (glyphCache.TryGetValue(code, out g)) return g;
            if (face == null) face = new Typeface(new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
            FormattedText ft = new FormattedText(char.ConvertFromUtf32(code), CultureInfo.InvariantCulture, FlowDirection.LeftToRight, face, 100, Brushes.Black, 1.0);
            g = ft.BuildGeometry(new Point(0, 0)); g.Freeze(); glyphCache[code] = g; return g;
        }
        public static bool HasGlyph(int code)
        {
            GlyphTypeface gt; Typeface t = new Typeface(new FontFamily("Segoe Fluent Icons"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
            return t.TryGetGlyphTypeface(out gt) && gt.CharacterToGlyphMap.ContainsKey(code);
        }

        // 테마 톤 팩: 색상각을 테마 색 근처로 모은다
        static double ToTheme(double h, Theme th) { double d = ((h - th.Hue + 540) % 360) - 180; return th.Hue + d * 0.16; }

        static Rect Fit(double bw, double bh, Rect box) { double k = Math.Min(box.Width / bw, box.Height / bh); return new Rect(box.X + (box.Width - bw * k) / 2, box.Y + (box.Height - bh * k) / 2, bw * k, bh * k); }
        static Rect Square(double cx, double cy, double s) { return new Rect(cx - s / 2, cy - s / 2, s, s); }

        // 글리프/마스크를 상자 안에 채색해서 그리기
        static void DrawInk(DrawingContext dc, IconSrc src, Rect box, Brush fill, Color solid, Vector off)
        {
            if (src.Geo != null)
            {
                Rect b = src.Geo.Bounds; Rect r = Fit(b.Width, b.Height, box); double k = r.Width / b.Width;
                TransformGroup tg = new TransformGroup(); tg.Children.Add(new TranslateTransform(-b.X, -b.Y)); tg.Children.Add(new ScaleTransform(k, k)); tg.Children.Add(new TranslateTransform(r.X + off.X, r.Y + off.Y));
                dc.PushTransform(tg); dc.DrawGeometry(fill, null, src.Geo); dc.Pop();
            }
            else if (src.Mask != null)
            {
                Rect r = Fit(src.Mask.PixelWidth, src.Mask.PixelHeight, box); r.Offset(off);
                dc.DrawImage(ToneKit.Tint(src.Mask, solid, 1), r);
            }
        }
        static void DrawGlow(DrawingContext dc, IconSrc src, Rect box, Color c, double scale)
        {
            if (src.Geo != null)
            {
                Rect b = src.Geo.Bounds; Rect r = Fit(b.Width, b.Height, box); double k = r.Width / b.Width;
                TransformGroup tg = new TransformGroup(); tg.Children.Add(new TranslateTransform(-b.X, -b.Y)); tg.Children.Add(new ScaleTransform(k, k)); tg.Children.Add(new TranslateTransform(r.X, r.Y));
                dc.PushTransform(tg);
                double[] w = { 18, 11, 6 }; byte[] a = { 22, 40, 70 };
                for (int i = 0; i < 3; i++) dc.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromArgb(a[i], c.R, c.G, c.B)), w[i] * scale / k) { LineJoin = PenLineJoin.Round }, src.Geo);
                dc.Pop();
            }
            else if (src.Mask != null)
            {
                BitmapSource t = ToneKit.Tint(src.Mask, c, 0.16);
                for (int i = 0; i < 12; i++) { double an = i * Math.PI / 6, rr = i % 2 == 0 ? 7 : 4; Rect r = Fit(src.Mask.PixelWidth, src.Mask.PixelHeight, box); r.Offset(new Vector(Math.Cos(an) * rr, Math.Sin(an) * rr)); dc.DrawImage(t, r); }
            }
        }
        static Brush Lin(Color a, Color b, double angle) { LinearGradientBrush g = new LinearGradientBrush(a, b, angle); g.Freeze(); return g; }
        static Brush Sol(Color c) { SolidColorBrush s = new SolidColorBrush(c); s.Freeze(); return s; }

        // ── 굽기: 재료 + 색 + 팩 + 테마 + 모양 → 256px 아이콘 ──
        public static BitmapSource Bake(IconSrc src, double hue, int pack, Theme th, int shape)
        {
            DrawingVisual dv = new DrawingVisual();
            using (DrawingContext dc = dv.RenderOpen()) Paint(dc, src, hue, pack, th, shape);
            RenderTargetBitmap rtb = new RenderTargetBitmap(N, N, 96, 96, PixelFormats.Pbgra32); rtb.Render(dv); rtb.Freeze(); return rtb;
        }

        static void Paint(DrawingContext dc, IconSrc src, double hue, int pack, Theme th, int shape)
        {
            double h = hue < 0 ? th.Hue : hue; bool gray = th.Gray && (pack == 0 || pack == 8);
            if (pack == 8) h = ToTheme(h, th);
            double satK = gray ? 0 : 1;

            if (src.RawFull && src.Raw != null) { dc.DrawImage(src.Raw, Fit(src.Raw.PixelWidth, src.Raw.PixelHeight, new Rect(6, 6, N - 12, N - 12))); return; }

            // 모양 없음: 타일 없이 글리프만 크게
            if (shape == 4)
            {
                Rect big = new Rect(N * 0.08, N * 0.08, N * 0.84, N * 0.84);
                if (src.Raw != null) { dc.DrawImage(gray ? ToneKit.ToGray(src.Raw) : src.Raw, Fit(src.Raw.PixelWidth, src.Raw.PixelHeight, big)); return; }
                Color gc = pack == 6 ? Color.FromRgb(0x2B, 0x2F, 0x38) : pack == 2 ? ToneKit.Hsv(h, .62 * satK, .80) : ToneKit.Hsv(h, .55 * satK, 1);
                if (pack == 4) DrawGlow(dc, src, Square(N / 2, N / 2, N * 0.70), ToneKit.Hsv(h, .8, 1), 1.4);
                DrawInk(dc, src, Square(N / 2, N / 2 + 5, N * 0.72), Sol(Color.FromArgb(70, 0, 0, 0)), Color.FromArgb(70, 0, 0, 0), new Vector(0, 0));
                DrawInk(dc, src, Square(N / 2, N / 2, N * 0.72), Sol(gc), gc, new Vector(0, 0));
                return;
            }

            double inset = pack == 4 ? 20 : 8, ts = N - inset * 2;
            Geometry tile = Shape(shape).Clone(); TransformGroup tt = new TransformGroup(); tt.Children.Add(new ScaleTransform(ts / 100, ts / 100)); tt.Children.Add(new TranslateTransform(inset, inset)); tile.Transform = tt;
            Rect glyphBox = Square(N / 2, N / 2, ts * (shape == 2 || shape == 3 ? 0.46 : 0.52)), maskBox = Square(N / 2, N / 2, ts * (shape == 2 || shape == 3 ? 0.46 : 0.52)), rawBox = Square(N / 2, N / 2, ts * (shape == 2 || shape == 3 ? 0.60 : 0.66));
            Rect box = src.Mask != null ? maskBox : glyphBox;
            Color white = Colors.White;

            switch (pack)
            {
                case 1:   // 젤리
                    dc.DrawGeometry(Lin(ToneKit.Hsv(h - 10, .42 * satK, 1), ToneKit.Hsv(h + 14, .90 * satK, .78), 60), null, tile);
                    Highlight(dc, tile, 70); dc.DrawGeometry(null, new Pen(Sol(Color.FromArgb(60, 255, 255, 255)), 2.5), tile);
                    Content(dc, src, box, rawBox, white, ToneKit.Hsv(h, 1 * satK, .35, 80), new Vector(0, 5)); break;
                case 2:   // 파스텔
                    dc.DrawGeometry(Lin(ToneKit.Hsv(h, .10 * satK, 1), ToneKit.Hsv(h, .24 * satK, .96), 90), new Pen(Sol(ToneKit.Hsv(h, .30 * satK, .86)), 3), tile);
                    Content(dc, src, box, rawBox, ToneKit.Hsv(h, .64 * satK, .76), Color.FromArgb(0, 0, 0, 0), new Vector(0, 0)); break;
                case 3:   // 글래스
                    dc.DrawGeometry(Lin(ToneKit.Hsv(h, .50 * satK, .96, 175), ToneKit.Hsv(h, .78 * satK, .62, 120), 90), null, tile);
                    dc.PushClip(tile); dc.DrawRectangle(Lin(Color.FromArgb(110, 255, 255, 255), Color.FromArgb(18, 255, 255, 255), 90), null, new Rect(0, 0, N, N * 0.5)); dc.Pop();
                    dc.DrawGeometry(null, new Pen(Sol(Color.FromArgb(160, 255, 255, 255)), 4), tile);
                    Content(dc, src, box, rawBox, white, Color.FromArgb(60, 0, 0, 0), new Vector(0, 3)); break;
                case 4:   // 네온
                    {
                        Color nc = ToneKit.Hsv(h, .78, 1);
                        double[] w = { 26, 16, 9 }; byte[] a = { 18, 34, 60 };
                        for (int i = 0; i < 3; i++) dc.DrawGeometry(null, new Pen(Sol(Color.FromArgb(a[i], nc.R, nc.G, nc.B)), w[i]), tile);
                        dc.DrawGeometry(Lin(Color.FromRgb(0x14, 0x16, 0x22), Color.FromRgb(0x06, 0x07, 0x0C), 90), new Pen(Sol(nc), 4.5), tile);
                        if (src.Raw != null) { dc.DrawImage(src.Raw, Fit(src.Raw.PixelWidth, src.Raw.PixelHeight, rawBox)); break; }
                        DrawGlow(dc, src, box, nc, 1); DrawInk(dc, src, box, Sol(ToneKit.Hsv(h, .32, 1)), ToneKit.Hsv(h, .32, 1), new Vector(0, 0));
                    }
                    break;
                case 5:   // 다크
                    dc.DrawGeometry(Lin(Color.FromRgb(0x30, 0x33, 0x3D), Color.FromRgb(0x16, 0x18, 0x1E), 90), new Pen(Sol(Color.FromArgb(34, 255, 255, 255)), 3), tile);
                    Highlight(dc, tile, 22);
                    Content(dc, src, box, rawBox, ToneKit.Hsv(h, .62, 1), Color.FromArgb(0, 0, 0, 0), new Vector(0, 0), Lin(ToneKit.Hsv(h - 12, .50, 1), ToneKit.Hsv(h + 16, .82, .92), 70)); break;
                case 6:   // 라이트 모노
                    dc.DrawGeometry(Lin(Colors.White, Color.FromRgb(0xE6, 0xE9, 0xEF), 90), new Pen(Sol(Color.FromArgb(34, 0, 0, 0)), 3), tile);
                    Content(dc, src, box, rawBox, Color.FromRgb(0x2B, 0x2F, 0x38), Color.FromArgb(0, 0, 0, 0), new Vector(0, 0)); break;
                case 7:   // 클레이
                    {
                        RadialGradientBrush rg = new RadialGradientBrush(ToneKit.Hsv(h, .26 * satK, 1), ToneKit.Hsv(h, .58 * satK, .86)); rg.GradientOrigin = new Point(0.3, 0.2); rg.Center = new Point(0.4, 0.3); rg.RadiusX = 0.9; rg.RadiusY = 0.9;
                        dc.DrawGeometry(rg, null, tile);
                        dc.PushClip(tile);
                        dc.DrawRectangle(Lin(Color.FromArgb(0, 0, 0, 0), ToneKit.Hsv(h, .75 * satK, .45, 80), 90), null, new Rect(0, N * 0.55, N, N * 0.45));
                        dc.DrawGeometry(null, new Pen(Sol(Color.FromArgb(90, 255, 255, 255)), 10), tile);
                        dc.Pop();
                        Content(dc, src, box, rawBox, white, ToneKit.Hsv(h, .85 * satK, .40, 110), new Vector(3, 8));
                    }
                    break;
                case 8:   // 테마 톤
                    if (th.Light)
                    {
                        dc.DrawGeometry(Lin(ToneKit.Hsv(h, .14 * satK, 1), ToneKit.Hsv(h, .30 * satK, .93), 90), new Pen(Sol(ToneKit.Hsv(h, .3 * satK, .82)), 3), tile);
                        Content(dc, src, box, rawBox, ToneKit.Hsv(h, .70 * satK, .58), Color.FromArgb(0, 0, 0, 0), new Vector(0, 0));
                    }
                    else
                    {
                        dc.DrawGeometry(Lin(ToneKit.Hsv(h - 6, .38 * satK, .88), ToneKit.Hsv(h + 8, .72 * satK, .46), 70), null, tile);
                        Highlight(dc, tile, 50); dc.DrawGeometry(null, new Pen(Sol(Color.FromArgb(70, 255, 255, 255)), 2.5), tile);
                        Content(dc, src, box, rawBox, white, Color.FromArgb(70, 0, 0, 0), new Vector(0, 4));
                    }
                    break;
                default:  // 0 원본: 테마 타일 + 원래 아이콘
                    {
                        dc.DrawGeometry(th.Tile, new Pen(th.TileBorder, 6) { LineJoin = PenLineJoin.Round }, tile);
                        if (th.Gloss) { dc.PushClip(tile); dc.DrawRectangle(Lin(Color.FromArgb(140, 255, 255, 255), Color.FromArgb(24, 255, 255, 255), 90), null, new Rect(0, 0, N, N * 0.5)); dc.Pop(); }
                        Color fg = th.Light ? ToneKit.Hsv(h, .62 * satK, .62) : ToneKit.Hsv(h, .22 * satK, 1);
                        if (src.Raw != null) { BitmapSource r = gray ? ToneKit.ToGray(src.Raw) : src.Raw; dc.DrawImage(r, Fit(r.PixelWidth, r.PixelHeight, rawBox)); }
                        else Content(dc, src, box, rawBox, fg, Color.FromArgb(th.Light ? (byte)0 : (byte)60, 0, 0, 0), new Vector(0, 3));
                    }
                    break;
            }
        }
        static void Highlight(DrawingContext dc, Geometry tile, byte a)
        {
            dc.PushClip(tile);
            RadialGradientBrush rb = new RadialGradientBrush(Color.FromArgb(a, 255, 255, 255), Color.FromArgb(0, 255, 255, 255)); rb.Center = new Point(0.5, 0); rb.GradientOrigin = new Point(0.5, 0); rb.RadiusX = 0.75; rb.RadiusY = 0.55;
            dc.DrawRectangle(rb, null, new Rect(0, 0, N, N)); dc.Pop();
        }
        static void Content(DrawingContext dc, IconSrc src, Rect box, Rect rawBox, Color fg, Color shadow, Vector off, Brush fillOverride = null)
        {
            if (src.Raw != null) { dc.DrawImage(src.Raw, Fit(src.Raw.PixelWidth, src.Raw.PixelHeight, rawBox)); return; }
            if (shadow.A > 0) DrawInk(dc, src, box, Sol(shadow), shadow, off);
            DrawInk(dc, src, box, fillOverride ?? Sol(fg), fg, new Vector(0, 0));
        }
    }
}
