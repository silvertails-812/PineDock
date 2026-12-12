using System;
using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// 픽셀 도구: 배경 따내기, 대표 색, HSV, 실루엣 마스크
namespace PineDock
{
    static class ToneKit
    {
        public static byte[] Read(BitmapSource src, out int w, out int h)
        {
            FormatConvertedBitmap fc = new FormatConvertedBitmap(src, PixelFormats.Bgra32, null, 0);
            w = fc.PixelWidth; h = fc.PixelHeight; byte[] px = new byte[w * h * 4]; fc.CopyPixels(px, w * 4, 0); return px;
        }
        public static BitmapSource Write(byte[] px, int w, int h) { BitmapSource b = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, px, w * 4); b.Freeze(); return b; }

        public static void ToHsv(double r, double g, double b, out double hh, out double s, out double v)
        {
            double mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b)), d = mx - mn; v = mx; s = mx <= 0 ? 0 : d / mx;
            if (d <= 1e-9) hh = 0; else if (mx == r) hh = 60 * (((g - b) / d + 6) % 6); else if (mx == g) hh = 60 * ((b - r) / d + 2); else hh = 60 * ((r - g) / d + 4);
        }
        public static Color Hsv(double hh, double s, double v, byte a = 255)
        {
            hh = ((hh % 360) + 360) % 360; s = Math.Max(0, Math.Min(1, s)); v = Math.Max(0, Math.Min(1, v));
            double c = v * s, x = c * (1 - Math.Abs((hh / 60) % 2 - 1)), m = v - c, rr, gg, bb;
            if (hh < 60) { rr = c; gg = x; bb = 0; } else if (hh < 120) { rr = x; gg = c; bb = 0; } else if (hh < 180) { rr = 0; gg = c; bb = x; } else if (hh < 240) { rr = 0; gg = x; bb = c; } else if (hh < 300) { rr = x; gg = 0; bb = c; } else { rr = c; gg = 0; bb = x; }
            return Color.FromArgb(a, (byte)Math.Round((rr + m) * 255), (byte)Math.Round((gg + m) * 255), (byte)Math.Round((bb + m) * 255));
        }

        // 배경 따내기: 네 모서리 색과 비슷한 영역을 가장자리부터 지운다 (이미 투명하면 그대로)
        public static byte[] RemoveBackground(byte[] px, int w, int h)
        {
            int[] cx = { 0, w - 1, 0, w - 1 }, cy = { 0, 0, h - 1, h - 1 }; int trans = 0; double br = 0, bg = 0, bb = 0;
            for (int k = 0; k < 4; k++) { int i = (cy[k] * w + cx[k]) * 4; if (px[i + 3] < 40) trans++; else { bb += px[i]; bg += px[i + 1]; br += px[i + 2]; } }
            if (trans >= 3) return px; int solid = 4 - trans; br /= solid; bg /= solid; bb /= solid;
            bool[] seen = new bool[w * h]; Queue<int> q = new Queue<int>();
            Action<int, int> push = delegate(int x, int y)
            {
                if (x < 0 || y < 0 || x >= w || y >= h) return; int p = y * w + x; if (seen[p]) return; int i = p * 4;
                double dr = px[i + 2] - br, dg = px[i + 1] - bg, db = px[i] - bb; if (!(px[i + 3] < 40 || Math.Sqrt(dr * dr + dg * dg + db * db) < 46)) return;
                seen[p] = true; q.Enqueue(p);
            };
            for (int x = 0; x < w; x++) { push(x, 0); push(x, h - 1); } for (int y = 0; y < h; y++) { push(0, y); push(w - 1, y); }
            while (q.Count > 0) { int p = q.Dequeue(), x = p % w, y = p / w; px[p * 4 + 3] = 0; push(x + 1, y); push(x - 1, y); push(x, y + 1); push(x, y - 1); }
            for (int y = 1; y < h - 1; y++) for (int x = 1; x < w - 1; x++) { int p = y * w + x; if (seen[p]) continue; if (seen[p - 1] || seen[p + 1] || seen[p - w] || seen[p + w]) px[p * 4 + 3] = (byte)(px[p * 4 + 3] * 0.55); }
            return px;
        }

        // 대표 색상각 (채도 높은 픽셀 가중 평균). 무채색 아이콘이면 -1
        public static double Dominant(byte[] px)
        {
            double sx = 0, sy = 0, tot = 0;
            for (int i = 0; i < px.Length; i += 4)
            {
                if (px[i + 3] < 128) continue; double hh, s, v; ToHsv(px[i + 2] / 255.0, px[i + 1] / 255.0, px[i] / 255.0, out hh, out s, out v);
                double wgt = s * s * v; if (wgt < 0.02) continue; sx += Math.Cos(hh * Math.PI / 180) * wgt; sy += Math.Sin(hh * Math.PI / 180) * wgt; tot += wgt;
            }
            if (tot < 20) return -1; double a = Math.Atan2(sy, sx) * 180 / Math.PI; return (a + 360) % 360;
        }
        public static int HueOf(BitmapSource src) { if (src == null) return -1; int w, h; byte[] px = Read(src, out w, out h); return (int)Dominant(RemoveBackground(px, w, h)); }

        // 실루엣 마스크: 배경을 따낸 뒤 잉크 영역만 잘라내고, 밝기 차이를 음영(0.6~1)으로 남긴다
        public static BitmapSource Silhouette(BitmapSource src)
        {
            int w, h; byte[] px = RemoveBackground(Read(src, out w, out h), w, h);
            int x0 = w, y0 = h, x1 = -1, y1 = -1; List<double> lums = new List<double>();
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int i = (y * w + x) * 4; if (px[i + 3] < 24) continue;
                if (x < x0) x0 = x; if (y < y0) y0 = y; if (x > x1) x1 = x; if (y > y1) y1 = y;
                if (px[i + 3] > 128) lums.Add(px[i] * 0.114 + px[i + 1] * 0.587 + px[i + 2] * 0.299);
            }
            if (x1 < x0) return null;
            lums.Sort(); double lo = lums.Count > 0 ? lums[lums.Count / 20] : 0, hi = lums.Count > 0 ? lums[lums.Count - 1 - lums.Count / 20] : 255; if (hi - lo < 24) { lo = 0; hi = 255; }
            int cw = x1 - x0 + 1, ch = y1 - y0 + 1; byte[] o = new byte[cw * ch * 4];
            for (int y = 0; y < ch; y++) for (int x = 0; x < cw; x++)
            {
                int i = ((y + y0) * w + x + x0) * 4, j = (y * cw + x) * 4; double l = px[i] * 0.114 + px[i + 1] * 0.587 + px[i + 2] * 0.299;
                double t = Math.Max(0, Math.Min(1, (l - lo) / (hi - lo))); byte sh = (byte)(255 * (0.32 + 0.68 * t));
                o[j] = sh; o[j + 1] = sh; o[j + 2] = sh; o[j + 3] = px[i + 3];
            }
            return Write(o, cw, ch);
        }
        // 마스크를 한 색으로 칠하기 (음영 유지)
        public static BitmapSource Tint(BitmapSource mask, Color c, double alpha)
        {
            int w, h; byte[] px = Read(mask, out w, out h);
            for (int i = 0; i < px.Length; i += 4) { double sh = px[i] / 255.0; px[i] = (byte)(c.B * sh); px[i + 1] = (byte)(c.G * sh); px[i + 2] = (byte)(c.R * sh); px[i + 3] = (byte)(px[i + 3] * alpha * c.A / 255.0); }
            return Write(px, w, h);
        }
        // 투명한 둘레를 잘라 내용만 남긴다 (원본 아이콘을 타일에 같은 비율로 얹으려고)
        public static BitmapSource Trim(BitmapSource src)
        {
            int w, h; byte[] px = Read(src, out w, out h); int x0 = w, y0 = h, x1 = -1, y1 = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (px[(y * w + x) * 4 + 3] > 20) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            if (x1 < 0 || (x1 - x0 > w - 4 && y1 - y0 > h - 4)) return src;
            CroppedBitmap c = new CroppedBitmap(src, new System.Windows.Int32Rect(x0, y0, x1 - x0 + 1, y1 - y0 + 1)); c.Freeze(); return c;
        }
        public static BitmapSource ToGray(BitmapSource src)
        {
            int w, h; byte[] px = Read(src, out w, out h);
            for (int i = 0; i < px.Length; i += 4) { byte g = (byte)((px[i] * 114 + px[i + 1] * 587 + px[i + 2] * 299) / 1000); px[i] = g; px[i + 1] = g; px[i + 2] = g; }
            return Write(px, w, h);
        }
    }
}
