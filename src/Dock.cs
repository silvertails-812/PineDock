using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace PineDock
{
    class DockWindow : Window
    {
        public static readonly string[] SizeNames = { "작게", "보통", "크게", "아주 크게" }; static readonly double[] SizePx = { 40, 52, 64, 80 };
        public static readonly string[] MagNames = { "끔", "보통", "크게" }; static readonly double[] MagK = { 1.0, 1.55, 1.9 };
        public static readonly string[] EdgeNames = { "아래", "위" };

        public Settings st; public List<Item> items = new List<Item>(); List<Item> runItems = new List<Item>(), view = new List<Item>();
        Canvas cv = new Canvas(); Border bar = new Border(), barGloss, label = new Border(); TextBlock labelTxt = new TextBlock();
        double baseSz, canvasW, canvasH, barPadH = 14, barPadV = 9, gap = 8, scaleK = 1; DateTime lastT = DateTime.Now, lastInside = DateTime.Now;
        public double fakeMouseX = double.NaN; public bool ShotMode; double hideK = 0; bool userHidden, fsHidden; Rect area;
        System.Windows.Forms.NotifyIcon tray; DispatcherTimer runTimer; ContextMenu openMenu; Window openStack;
        // 끌기 상태
        Item press, drag, hoverTarget; Point pressPt; bool dragging, removeMode, extDrag; int dropIndex = -1; double dragX, dragY; Item gapItem = new Item { Kind = "gap", Scale = 0 };
        long trashCount = -1;

        public DockWindow(Settings s, bool shot)
        {
            st = s; ShotMode = shot;
            WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; Topmost = true; ShowInTaskbar = false; ResizeMode = ResizeMode.NoResize; ShowActivated = false; AllowDrop = true; Title = "PineDock";
            Content = cv; RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality); TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            label.CornerRadius = new CornerRadius(8); label.Padding = new Thickness(11, 4, 11, 6); label.Child = labelTxt; label.Visibility = Visibility.Collapsed; label.IsHitTestVisible = false;
            label.BorderThickness = new Thickness(1);
            labelTxt.FontFamily = Ui.Font; labelTxt.FontSize = 13;
            items = Store.LoadItems(Settings.ItemsFile);
            if (items.Count == 0) { try { if (File.Exists(Settings.ItemsFile) && new FileInfo(Settings.ItemsFile).Length > 20) File.Copy(Settings.ItemsFile, Settings.ItemsFile + ".unreadable", true); } catch { } items = Store.Defaults(); }   // 못 읽은 파일은 따로 남겨 둔다
            foreach (Item it in items) Faces.Prepare(it);
            Rebuild();
            SourceInitialized += delegate
            {
                IntPtr h = new WindowInteropHelper(this).Handle; Native.SetWindowLong(h, -20, Native.GetWindowLong(h, -20) | 0x80 | 0x08000000);   // 툴 창 + 포커스 안 뺏기
                HwndSource.FromHwnd(h).AddHook(WndProc); ApplyHotkey();
            };
            PreviewMouseLeftButtonDown += OnDown; PreviewMouseMove += OnMove; PreviewMouseLeftButtonUp += OnUp; LostMouseCapture += delegate { if (dragging) { dragging = false; drag = null; removeMode = false; gapItem.Scale = 0; press = null; Rebuild(); } };
            if (!shot) SystemEvents.DisplaySettingsChanged += delegate { Dispatcher.BeginInvoke(new Action(Rebuild)); }; MouseRightButtonUp += OnRight;
            Drop += OnDrop; DragEnter += OnDragOver; DragOver += OnDragOver; DragLeave += delegate { extDrag = false; hoverTarget = null; };
            MouseEnter += delegate { Wake(); }; MouseLeave += delegate { Wake(); if (rebuildPending && !dragging) { rebuildPending = false; Rebuild(); } };
            DispatcherTimer edge = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) }; edge.Tick += delegate { if (st.AutoHide && !ticking && (CursorAtEdge() || (hideK < 1 && !IsMouseOver))) Wake(); }; edge.Start();
            Wake();
            if (!shot)
            {
                runTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) }; runTimer.Tick += delegate { RefreshRunning(); }; runTimer.Start();
                MakeTray(); Loaded += delegate { RefreshRunning(); };
            }
        }

        public void Save() { Store.SaveItems(Settings.ItemsFile, items); }

        // ───────── 화면 영역 (선택한 모니터, DIP) ─────────
        Rect MonitorArea(bool work)
        {
            System.Windows.Forms.Screen[] all = System.Windows.Forms.Screen.AllScreens; System.Windows.Forms.Screen sc = all[Math.Min(st.Monitor, all.Length - 1)];
            System.Drawing.Rectangle r = work ? sc.WorkingArea : sc.Bounds; System.Drawing.Rectangle p = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
            scaleK = SystemParameters.PrimaryScreenWidth / p.Width;
            return new Rect(r.X * scaleK, r.Y * scaleK, r.Width * scaleK, r.Height * scaleK);
        }

        string MonitorName() { System.Windows.Forms.Screen[] all = System.Windows.Forms.Screen.AllScreens; return all[Math.Min(st.Monitor, all.Length - 1)].DeviceName; }

        // ───────── 다시 짓기 ─────────
        public void Rebuild()
        {
            Theme th = Theme.All[st.Theme]; baseSz = SizePx[st.Size]; bool top = st.Edge == 1;
            view.Clear(); view.AddRange(items);
            if (st.ShowRunning && runItems.Count > 0 && !ShotMode) { view.Add(new Item { Kind = "sep", Pinned = false }); view.AddRange(runItems); }
            cv.Children.Clear();
            bar.CornerRadius = new CornerRadius(baseSz * 0.36); bar.Background = th.Bar; bar.BorderBrush = th.BarBorder; bar.BorderThickness = new Thickness(1.2);
            bar.Effect = null; shadows.Clear(); Color shc = th.Glow.HasValue ? th.Glow.Value : Colors.Black;
            byte[] sa = th.Glow.HasValue ? new byte[] { 46, 26, 12 } : new byte[] { 34, 20, 9 };
            for (int i = 0; i < 3; i++) { Border sh = new Border { Background = Ui.B(Color.FromArgb(sa[i], shc.R, shc.G, shc.B)), IsHitTestVisible = false, Tag = 3.0 + i * 4 }; shadows.Add(sh); cv.Children.Add(sh); }
            cv.Children.Add(bar); barGloss = null;
            if (th.Gloss) { barGloss = new Border { CornerRadius = new CornerRadius(baseSz * 0.36), IsHitTestVisible = false, Background = Gloss() }; cv.Children.Add(barGloss); }
            label.Background = th.Light ? Ui.B(Color.FromArgb(240, 255, 255, 255)) : Ui.B(Color.FromArgb(235, 22, 24, 31)); labelTxt.Foreground = th.Light ? Ui.B(Color.FromRgb(0x22, 0x25, 0x2E)) : Brushes.White; label.BorderBrush = th.Light ? Ui.B(Color.FromArgb(40, 0, 0, 0)) : Ui.B(Color.FromArgb(40, 255, 255, 255));
            area = MonitorArea(true); monBounds = MonitorArea(false);   // DPI 배율(scaleK)을 아이콘 굽기 전에 구한다
            foreach (Item it in view) BuildVisual(it, th, top);
            cv.Children.Add(label);
            double maxMag = MagK[st.Mag], slots = 0; foreach (Item it in view) slots += SlotW(it);
            canvasW = Math.Min(area.Width, slots + (maxMag - 1) * (baseSz + gap) * 2.4 + barPadH * 2 + 160); canvasH = baseSz * maxMag + 78;
            Width = canvasW; Height = canvasH; cv.Width = canvasW; cv.Height = canvasH;
            Left = area.Left + (area.Width - canvasW) / 2; Top = top ? area.Top + 2 : area.Bottom - canvasH - 2;
            RefreshDots(); Layout(0); Wake();
        }
        static Brush Gloss()
        {
            LinearGradientBrush b = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            b.GradientStops.Add(new GradientStop(Color.FromArgb(96, 255, 255, 255), 0)); b.GradientStops.Add(new GradientStop(Color.FromArgb(30, 255, 255, 255), 0.5)); b.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 0.501)); b.GradientStops.Add(new GradientStop(Color.FromArgb(28, 255, 255, 255), 1)); b.Freeze(); return b;
        }
        List<Border> shadows = new List<Border>();
        double SlotW(Item it) { return (it.IsSep ? baseSz * 0.34 : baseSz) + gap; }

        void BuildVisual(Item it, Theme th, bool top)
        {
            Grid g = new Grid { Width = it.IsSep ? baseSz * 0.34 : baseSz, Height = baseSz, Background = Brushes.Transparent, RenderTransformOrigin = new Point(0.5, top ? 0 : 1), Tag = it };
            if (it.IsSep)
            {
                g.Children.Add(new Border { Width = 1.6, Height = baseSz * 0.78, Background = th.Light ? Ui.B(Color.FromArgb(70, 0, 0, 0)) : th.BarBorder, CornerRadius = new CornerRadius(1), VerticalAlignment = VerticalAlignment.Center, Opacity = 0.9 });
            }
            else
            {
                it.Face = Faces.Make(it, st);
                // 크기 단계별로 미리 구운 그림: 지금 크기 이상인 것 중 가장 작은 것을 쓴다 (가볍게 그려도 선명)
                double maxMag = MagK[st.Mag], padK = Faces.ShadowPad; Color? glow = (th.Glow.HasValue && st.Pack == 0) ? th.Glow : null;
                it.LevelK = maxMag > 1.01 ? new double[] { 1.0, (1 + maxMag) / 2, maxMag } : new double[] { 1.0 };
                it.Levels = new BitmapSource[it.LevelK.Length];
                for (int i = 0; i < it.LevelK.Length; i++) it.Levels[i] = Faces.ForDock(it.Face, (int)Math.Ceiling(baseSz * it.LevelK[i] / scaleK), glow, out padK);
                BitmapSource dockImg = it.Levels[0]; it.Level = 0;
                double ext = baseSz * padK;   // 그림자 자리만큼 바깥으로
                it.Img = new Image { Source = dockImg, Stretch = Stretch.Fill, IsHitTestVisible = false, Width = baseSz + ext * 2, Height = baseSz + ext * 2, Margin = new Thickness(-ext), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                RenderOptions.SetBitmapScalingMode(it.Img, BitmapScalingMode.Linear);   // 단계 그림이 있어 줄이는 비율이 작다 → Linear 로 충분하고 훨씬 가볍다
                g.Children.Add(it.Img);
                if (it.Kind == "trash")
                {
                    Border badge = new Border { Width = baseSz * 0.24, Height = baseSz * 0.24, CornerRadius = new CornerRadius(baseSz), Background = Ui.B(Ui.Accent), BorderBrush = Brushes.White, BorderThickness = new Thickness(1.5), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, -2, -2, 0), Visibility = Visibility.Collapsed, IsHitTestVisible = false, Tag = "badge" };
                    g.Children.Add(badge);
                }
                it.Dots = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = top ? VerticalAlignment.Top : VerticalAlignment.Bottom, Margin = top ? new Thickness(0, -9, 0, 0) : new Thickness(0, 0, 0, -9), IsHitTestVisible = false };
                g.Children.Add(it.Dots);
            }
            it.Root = g; it.Scale = 1; cv.Children.Add(g);
        }

        void RefreshDots()
        {
            Theme th = Theme.All[st.Theme]; Brush dotB = th.Light ? Ui.B(Color.FromRgb(0x2B, 0x2F, 0x38)) : Brushes.White;
            foreach (Item it in view)
            {
                if (it.Dots == null) continue; int n = Math.Min(3, it.Wins.Count);
                if (it.Dots.Children.Count != n) { it.Dots.Children.Clear(); for (int i = 0; i < n; i++) it.Dots.Children.Add(new System.Windows.Shapes.Ellipse { Width = 4.5, Height = 4.5, Fill = dotB, Margin = new Thickness(1.5, 0, 1.5, 0) }); }
                if (it.Kind == "trash") foreach (UIElement c in it.Root.Children) { Border b = c as Border; if (b != null && "badge".Equals(b.Tag)) b.Visibility = trashCount > 0 ? Visibility.Visible : Visibility.Collapsed; }
            }
        }

        // ───────── 매 프레임 배치 ─────────
        // 움직일 게 있을 때만 프레임마다 배치한다 (가만히 있을 땐 CPU 를 쓰지 않음)
        bool ticking; int idle; Rect monBounds;
        TimeSpan lastRt;
        public void Wake() { idle = 0; if (ticking) return; ticking = true; lastRt = TimeSpan.Zero; CompositionTarget.Rendering += Tick; }
        void Tick(object s, EventArgs e)
        {
            TimeSpan rt = ((RenderingEventArgs)e).RenderingTime; if (rt == lastRt) return;
            double dt = lastRt == TimeSpan.Zero ? 1 / 120.0 : Math.Min(0.05, (rt - lastRt).TotalSeconds); lastRt = rt;
            if (perfOut != null) PerfStep();
            long t0 = perfSw.ElapsedTicks; bool moving = Layout(dt); if (perfOut != null) perfLayout.Add((perfSw.ElapsedTicks - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency);
            if (moving || IsMouseOver || dragging || extDrag || !double.IsNaN(fakeMouseX)) idle = 0; else idle++;
            if (idle > 20) { CompositionTarget.Rendering -= Tick; ticking = false; }
        }

        double BarTop() { double barH = baseSz + barPadV * 2; return st.Edge == 1 ? 4 : canvasH - barH - 4; }

        bool Layout(double dt)
        {
            if (view.Count == 0 && !dragging) { bar.Width = baseSz * 2; return false; }
            bool moving = false;
            bool top = st.Edge == 1; Point mp = Mouse.GetPosition(cv);
            bool hov = (IsMouseOver || extDrag || dragging) || !double.IsNaN(fakeMouseX); double mx = !double.IsNaN(fakeMouseX) ? fakeMouseX : (hov ? mp.X : -9999);
            if (dragging && removeMode) hov = false;
            // 자동 숨기기
            bool inside = hov || openMenu != null || openStack != null || CursorAtEdge();
            if (inside) lastInside = DateTime.Now;
            double hideTarget = (userHidden || fsHidden) ? 1 : (st.AutoHide && !ShotMode && (DateTime.Now - lastInside).TotalSeconds > 0.7 ? 1 : 0);
            hideK += (hideTarget - hideK) * Math.Min(1, dt * 12); if (dt == 0) hideK = hideTarget; if (Math.Abs(hideK - hideTarget) < 0.002) hideK = hideTarget;
            if (hideK != hideTarget || (st.AutoHide && hideTarget == 0 && !inside)) moving = true;
            double barH = baseSz + barPadV * 2, hideOff = hideK * (barH + 14) * (top ? -1 : 1);

            // 이번 프레임의 줄 (끌고 있는 항목은 빼고, 놓을 자리에 빈칸)
            List<Item> row = new List<Item>(); foreach (Item it in view) if (it != drag) row.Add(it);
            bool gapOn = (dragging && !removeMode) || (extDrag && hoverTarget == null);
            if (gapOn) { if (dropIndex < 0 || dropIndex > row.Count) dropIndex = row.Count; row.Insert(Math.Min(dropIndex, row.Count), gapItem); }
            else if (gapItem.Scale > 0.02) row.Insert(Math.Max(0, Math.Min(dropIndex < 0 ? row.Count : dropIndex, row.Count)), gapItem);

            double maxMag = MagK[st.Mag], range = baseSz * 2.5, tot0 = 0; foreach (Item it in row) tot0 += SlotW(it) * (it == gapItem ? gapItem.Scale : 1);
            double x0 = (canvasW - tot0) / 2, acc = 0, sumW = 0; Item nearest = null; double nd = 1e9;
            foreach (Item it in row)
            {
                double w0 = SlotW(it) * (it == gapItem ? gapItem.Scale : 1), c = x0 + acc + w0 / 2; acc += w0;
                if (it == gapItem) { double gt = gapOn ? 1 : 0; it.Scale += (gt - it.Scale) * Math.Min(1, dt * 14); if (dt == 0 || Math.Abs(gt - it.Scale) < 0.002) it.Scale = gt; else moving = true; sumW += SlotW(it) * it.Scale; continue; }
                double d = Math.Abs(mx - c), f = (hov && !it.IsSep && d < range) ? (Math.Cos(d / range * Math.PI) + 1) / 2 : 0;
                if (it == hoverTarget) f = 1;
                double target = 1 + (maxMag - 1) * f; it.Scale += (target - it.Scale) * Math.Min(1, dt * 16); if (dt == 0 || Math.Abs(target - it.Scale) < 0.001) it.Scale = target; else moving = true;
                if (hov && !it.IsSep && d < nd) { nd = d; nearest = it; }
                sumW += SlotW(it) * (it.IsSep ? 1 : it.Scale);
            }
            double barW = Math.Max(baseSz * 1.5, sumW + barPadH * 2 - gap), barY = BarTop() + hideOff;
            Canvas.SetLeft(bar, (canvasW - barW) / 2); Canvas.SetTop(bar, barY); bar.Width = barW; bar.Height = barH;
            foreach (Border sh in shadows) { double k = (double)sh.Tag, dy = top ? 1 : 4; Canvas.SetLeft(sh, (canvasW - barW) / 2 - k); Canvas.SetTop(sh, barY - k + dy); sh.Width = barW + k * 2; sh.Height = barH + k * 2; sh.CornerRadius = new CornerRadius(baseSz * 0.36 + k); }
            if (barGloss != null) { Canvas.SetLeft(barGloss, (canvasW - barW) / 2); Canvas.SetTop(barGloss, barY); barGloss.Width = barW; barGloss.Height = barH; }
            double x = (canvasW - sumW) / 2;
            foreach (Item it in row)
            {
                if (it == gapItem) { x += SlotW(it) * it.Scale; continue; }
                double sc = it.IsSep ? 1 : it.Scale, w = SlotW(it) * sc, bounce = 0, iw = it.IsSep ? baseSz * 0.34 : baseSz;
                if (it.BounceT > 0) { moving = true; it.BounceT -= dt; double pr = 1 - Math.Max(0, it.BounceT) / 0.9; bounce = Math.Abs(Math.Sin(pr * Math.PI * 3)) * baseSz * 0.40 * (1 - pr); }
                double y = top ? 4 + barPadV + bounce : canvasH - 4 - barPadV - baseSz - bounce;
                Canvas.SetLeft(it.Root, x + (w - iw) / 2); Canvas.SetTop(it.Root, y + hideOff);
                SetScale(it.Root, sc); PickLevel(it, sc); it.Root.Opacity = 1; it.Root.Visibility = Visibility.Visible; it.Pos = x + w / 2; x += w;
            }
            if (drag != null && drag.Root != null)
            {
                double sc = removeMode ? 1.0 : 1.15; SetScale(drag.Root, sc); PickLevel(drag, sc); drag.Root.Opacity = removeMode ? 0.55 : 0.92;
                double ty = dragY - baseSz * (top ? 0.2 : 0.8), lblRoom = removeMode && !top ? 40 : 4;   // 창 안에 머물게 (이름표 자리 남기기)
                ty = Math.Max(lblRoom, Math.Min(canvasH - baseSz - (removeMode && top ? 40 : 4), ty));
                Canvas.SetLeft(drag.Root, Math.Max(2, Math.Min(canvasW - baseSz - 2, dragX - baseSz / 2))); Canvas.SetTop(drag.Root, ty);
                Panel.SetZIndex(drag.Root, 50);
            }
            // 이름표
            Item lab = dragging ? (removeMode ? drag : null) : (hoverTarget ?? ((nearest != null && nd < baseSz * 0.8) ? nearest : null));
            if (lab != null && (st.Labels || dragging) && hideK < 0.5)
            {
                string txt = dragging && removeMode ? "놓으면 독에서 제거" : (hoverTarget != null ? HoverText(hoverTarget) : lab.Label);
                if (labelTxt.Text != txt) labelTxt.Text = txt; label.Visibility = Visibility.Visible; label.Measure(new Size(500, 80));
                double lw = label.DesiredSize.Width, lh = label.DesiredSize.Height, cx = Canvas.GetLeft(lab.Root) + baseSz / 2, ly;
                if (dragging) ly = top ? Canvas.GetTop(lab.Root) + baseSz + 8 : Canvas.GetTop(lab.Root) - lh - 6; else if (top) ly = Canvas.GetTop(lab.Root) + baseSz * lab.Scale + 12; else ly = Canvas.GetTop(lab.Root) + baseSz - baseSz * lab.Scale - lh - 12;
                Canvas.SetLeft(label, Math.Max(2, Math.Min(canvasW - lw - 2, cx - lw / 2))); Canvas.SetTop(label, Math.Max(0, Math.Min(canvasH - lh, ly)));
            }
            else label.Visibility = Visibility.Collapsed;
            return moving;
        }
        static void PickLevel(Item it, double sc) { if (it.Levels == null || it.Img == null) return; int k = it.Levels.Length - 1; for (int i = 0; i < it.Levels.Length; i++) if (it.LevelK[i] >= sc - 0.02) { k = i; break; } if (k != it.Level) { it.Level = k; it.Img.Source = it.Levels[k]; } }
        static void SetScale(FrameworkElement e, double sc) { ScaleTransform t = e.RenderTransform as ScaleTransform; if (t == null || t.IsFrozen) { t = new ScaleTransform(); e.RenderTransform = t; } t.ScaleX = sc; t.ScaleY = sc; }
        string HoverText(Item it) { return it.Kind == "trash" ? "휴지통으로 보내기" : it.Label + "(으)로 열기"; }

        bool CursorAtEdge()
        {
            if (!st.AutoHide || ShotMode) return false;
            POINT p; if (!Native.GetCursorPos(out p)) return false; Rect b = monBounds; double x = p.X * scaleK, y = p.Y * scaleK;
            if (x < Left || x > Left + canvasW) return false;
            return st.Edge == 1 ? y <= b.Top + 2 : y >= b.Bottom - 3;
        }

        // ───────── 실행 중 ─────────
        void RefreshRunning()
        {
            if (polling) return; polling = true; string mon = MonitorName(); bool wantFs = st.HideFullscreen, wantTrash = (pollN++ % 3) == 0 || trashCount < 0;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                List<WinInfo> w = null; long rc = -1; bool fs = false;
                try { w = Native.TopWindows(); if (wantTrash) rc = Native.RecycleCount(); fs = wantFs && Native.ForegroundIsFullscreen(mon); } catch { }
                Dispatcher.BeginInvoke(new Action(delegate { polling = false; if (w != null) ApplyRunning(w, rc, fs); }));
            });
        }
        bool polling, rebuildPending; int pollN;
        // 창 목록 결과를 화면에 반영 (UI 스레드). 마우스가 독 위에 있으면 다시 짓기를 미뤄 끊김을 막는다
        void ApplyRunning(List<WinInfo> wins, long rc, bool fs)
        {
            Dictionary<string, List<WinInfo>> byExe = new Dictionary<string, List<WinInfo>>(StringComparer.OrdinalIgnoreCase);
            foreach (WinInfo w in wins) { List<WinInfo> l; if (!byExe.TryGetValue(w.Exe, out l)) { l = new List<WinInfo>(); byExe[w.Exe] = l; } l.Add(w); }
            HashSet<string> claimed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Item it in items)
            {
                it.Wins = new List<WinInfo>();
                foreach (KeyValuePair<string, List<WinInfo>> kv in byExe)
                {
                    string n = Path.GetFileNameWithoutExtension(kv.Key);
                    bool hit = (it.ExePath != null && string.Equals(kv.Key, it.ExePath, StringComparison.OrdinalIgnoreCase)) || (it.ProcName != null && string.Equals(n, it.ProcName, StringComparison.OrdinalIgnoreCase))
                        || (it.Kind == "uri" && it.Path.StartsWith("ms-settings") && n.Equals("SystemSettings", StringComparison.OrdinalIgnoreCase));
                    if (hit) { it.Wins.AddRange(kv.Value); claimed.Add(kv.Key); }
                }
            }
            bool changed = false;
            if (st.ShowRunning)
            {
                List<Item> nr = new List<Item>();
                foreach (WinInfo w in wins)
                {
                    if (claimed.Contains(w.Exe)) continue; string n = Path.GetFileName(w.Exe).ToLowerInvariant();
                    if (n == "applicationframehost.exe" || n == "textinputhost.exe" || n == "shellexperiencehost.exe" || n == "searchhost.exe" || n == "startmenuexperiencehost.exe") continue;
                    claimed.Add(w.Exe);
                    Item r = runItems.Find(delegate(Item q) { return string.Equals(q.ExePath, w.Exe, StringComparison.OrdinalIgnoreCase); });
                    if (r == null)
                    {
                        r = new Item { Kind = "run", Path = w.Exe, ExePath = w.Exe, ProcName = Path.GetFileNameWithoutExtension(w.Exe), Pinned = false, Icon = st.AutoStyleNew ? "auto" : "orig" };
                        try { string d = FileVersionInfo.GetVersionInfo(w.Exe).FileDescription; r.Label = !string.IsNullOrEmpty(d) && d.Length < 30 ? d.Trim() : r.ProcName; } catch { r.Label = r.ProcName; }
                        Faces.Prepare(r);
                    }
                    r.Wins = byExe[w.Exe]; nr.Add(r);
                }
                nr.Sort(delegate(Item a, Item b) { int ia = runItems.IndexOf(a), ib = runItems.IndexOf(b); if (ia < 0) ia = 9999; if (ib < 0) ib = 9999; return ia.CompareTo(ib); });
                if (nr.Count != runItems.Count) changed = true; else for (int i = 0; i < nr.Count; i++) if (nr[i] != runItems[i]) changed = true;
                runItems = nr;
            }
            else if (runItems.Count > 0) { runItems.Clear(); changed = true; }
            if (rc >= 0) trashCount = rc;
            if (fs != fsHidden) { fsHidden = fs; Wake(); }
            if (changed || rebuildPending) { if (dragging || IsMouseOver) { rebuildPending = true; RefreshDots(); } else { rebuildPending = false; Rebuild(); } } else RefreshDots();
        }

        // ───────── 클릭 ─────────
        void Click(Item it)
        {
            if (it.IsSep) return;
            if (st.Bounce && (it.Kind == "app" || it.Kind == "uri" || it.Kind == "file") && it.Wins.Count == 0) { it.BounceT = 0.9; Wake(); }
            try
            {
                switch (it.Kind)
                {
                    case "trash": Process.Start("explorer.exe", "shell:RecycleBinFolder"); return;
                    case "desktop": Native.ToggleDesktop(); return;
                    case "folder": if (it.Stack) OpenStack(it); else Process.Start("explorer.exe", "\"" + it.Path + "\""); return;
                }
                if (it.Wins.Count > 0)
                {
                    IntPtr fg = Native.GetForegroundWindow(); int idx = it.Wins.FindIndex(delegate(WinInfo w) { return w.H == fg; });
                    if (idx < 0) Native.Activate(it.Wins[0].H);
                    else if (it.Wins.Count == 1) Native.Minimize(fg);
                    else Native.Activate(it.Wins[(idx + 1) % it.Wins.Count].H);
                    return;
                }
                Launch(it, null, false);
            }
            catch { }
        }
        public static void Launch(Item it, string args, bool admin)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo((it.Kind == "run" || (args != null && it.ExePath != null)) ? it.ExePath : it.Path) { UseShellExecute = true };   // 파일을 넘길 땐 바로가기 대신 실제 exe 로
                string a = ((it.Args ?? "") + " " + (args ?? "")).Trim(); if (a.Length > 0) psi.Arguments = a;
                string dir = it.ExePath != null ? Path.GetDirectoryName(it.ExePath) : null; if (dir != null && Directory.Exists(dir)) psi.WorkingDirectory = dir;
                if (admin) psi.Verb = "runas"; Process.Start(psi);
            }
            catch { }
        }

        // ───────── 마우스: 누르기 / 끌기 / 놓기 ─────────
        Item ItemAt(object src)
        {
            DependencyObject o = src as DependencyObject;
            while (o != null) { FrameworkElement fe = o as FrameworkElement; if (fe != null && fe.Tag is Item) return (Item)fe.Tag; o = (o is Visual) ? VisualTreeHelper.GetParent(o) : LogicalTreeHelper.GetParent(o); }
            return null;
        }
        void OnDown(object s, MouseButtonEventArgs e) { press = ItemAt(e.OriginalSource); pressPt = e.GetPosition(cv); if (press != null) { CaptureMouse(); e.Handled = true; } }
        void OnMove(object s, MouseEventArgs e)
        {
            if (press == null || e.LeftButton != MouseButtonState.Pressed) return; Point p = e.GetPosition(cv);
            Wake();
            if (!dragging && press.Pinned && (Math.Abs(p.X - pressPt.X) > 6 || Math.Abs(p.Y - pressPt.Y) > 6)) { dragging = true; drag = press; dropIndex = items.IndexOf(drag); gapItem.Scale = 1; }
            if (!dragging) return;
            dragX = p.X; dragY = p.Y; double barY = BarTop(), barH = baseSz + barPadV * 2;
            removeMode = st.Edge == 1 ? p.Y > barY + barH + baseSz * 0.9 : p.Y < barY - baseSz * 0.9;
            dropIndex = IndexAtX(p.X, drag);
        }
        int IndexAtX(double x, Item skip)
        {
            int i = 0; foreach (Item it in items) { if (it == skip) continue; if (it.Root != null && x < it.Pos) return i; i++; }
            return i;
        }
        void OnUp(object s, MouseButtonEventArgs e)
        {
            Item p = press; press = null; if (IsMouseCaptured) ReleaseMouseCapture();
            if (dragging)
            {
                dragging = false; Item d = drag; drag = null;
                if (removeMode) { items.Remove(d); Poof(d); }
                else { items.Remove(d); items.Insert(Math.Max(0, Math.Min(dropIndex, items.Count)), d); }
                removeMode = false; gapItem.Scale = 0; Save(); Rebuild(); return;
            }
            // 마우스를 캡처하고 있어서 OriginalSource 는 창 자신이 된다 → 뗀 위치로 직접 찾는다
            if (p != null && p == ItemAt(cv.InputHitTest(e.GetPosition(cv)))) Click(p);
        }
        void Poof(Item d)
        {
            // 제거될 때 작은 구름처럼 사라지는 효과
            Image ghost = new Image { Source = d.Face, Width = baseSz, Height = baseSz, IsHitTestVisible = false };
            Canvas.SetLeft(ghost, dragX - baseSz / 2); Canvas.SetTop(ghost, dragY - baseSz * 0.8); ghost.RenderTransformOrigin = new Point(0.5, 0.5); ScaleTransform stf = new ScaleTransform(1, 1); ghost.RenderTransform = stf;
            DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) }; double k = 0;
            Dispatcher.BeginInvoke(new Action(delegate { cv.Children.Add(ghost); t.Start(); }), DispatcherPriority.Background);
            t.Tick += delegate { k += 0.07; stf.ScaleX = stf.ScaleY = 1 + k * 0.9; ghost.Opacity = Math.Max(0, 1 - k); if (k >= 1) { t.Stop(); cv.Children.Remove(ghost); } };
        }

        // ───────── 파일 끌어다 놓기 ─────────
        void OnDragOver(object s, DragEventArgs e)
        {
            e.Effects = DragDropEffects.Copy; e.Handled = true; extDrag = true; Wake(); Point p = e.GetPosition(cv);
            hoverTarget = null;
            foreach (Item it in view) if (it.Root != null && !it.IsSep && (it.Kind == "trash" || it.Kind == "app" || it.Kind == "run") && Math.Abs(p.X - it.Pos) < baseSz * 0.32) { hoverTarget = it; break; }
            if (hoverTarget != null && hoverTarget.Kind == "trash") e.Effects = DragDropEffects.Move;
            dropIndex = IndexAtX(p.X, null); lastInside = DateTime.Now;
        }
        void OnDrop(object s, DragEventArgs e)
        {
            extDrag = false; Item target = hoverTarget; hoverTarget = null;
            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[]; if (files == null) return;
            if (target != null && target.Kind == "trash") { foreach (string f in files) Native.ToRecycle(f); RefreshRunning(); return; }
            if (target != null) { List<string> q = new List<string>(); foreach (string f in files) q.Add("\"" + f + "\""); Launch(target, string.Join(" ", q.ToArray()), false); target.BounceT = st.Bounce ? 0.9 : 0; return; }
            int at = Math.Max(0, Math.Min(dropIndex, items.Count));
            foreach (string f in files) { Item it = Item.FromPath(f, st.AutoStyleNew); Faces.Prepare(it); items.Insert(at++, it); }
            Save(); Rebuild(); RefreshRunning();
        }

        // 메뉴에서 추가할 때 넣을 자리: 마지막 구분선 앞 (없으면 끝)
        public void AddItems(IEnumerable<Item> add)
        {
            int at = items.FindLastIndex(delegate(Item q) { return q.IsSep; }); if (at < 0) at = items.Count;
            foreach (Item it in add) { Faces.Prepare(it); items.Insert(at++, it); }
            Save(); Rebuild(); RefreshRunning();
        }
        public void AddSpecial(string kind)
        {
            Item it = kind == "sep" ? new Item { Kind = "sep" } : kind == "trash" ? new Item { Kind = "trash", Label = "휴지통" } : kind == "desktop" ? new Item { Kind = "desktop", Label = "바탕화면 보기" } : new Item { Kind = "uri", Path = "ms-settings:", Label = "설정" };
            if (kind == "sep" || kind == "trash") { items.Add(it); Save(); Rebuild(); } else AddItems(new Item[] { it });
        }
        public void PickFiles(bool folder)
        {
            if (folder)
            {
                System.Windows.Forms.FolderBrowserDialog fd = new System.Windows.Forms.FolderBrowserDialog { Description = "독에 넣을 폴더를 고르세요" };
                if (fd.ShowDialog() == System.Windows.Forms.DialogResult.OK) AddItems(new Item[] { Item.FromPath(fd.SelectedPath, st.AutoStyleNew) });
                return;
            }
            OpenFileDialog od = new OpenFileDialog { Title = "독에 넣을 프로그램이나 파일", Multiselect = true, Filter = "프로그램·바로가기|*.exe;*.lnk;*.appref-ms;*.bat;*.cmd|모든 파일|*.*" };
            if (od.ShowDialog() == true) { List<Item> l = new List<Item>(); foreach (string f in od.FileNames) l.Add(Item.FromPath(f, st.AutoStyleNew)); AddItems(l); }
        }

        // ───────── 우클릭 메뉴 ─────────
        void OnRight(object s, MouseButtonEventArgs e) { ShowMenu(ItemAt(e.OriginalSource), false); e.Handled = true; }
        public void ShowMenu(Item hit, bool atMouse)
        {
            ContextMenu m = new ContextMenu();
            if (hit != null && !hit.IsSep)
            {
                Item it = hit;
                if (it.Kind == "trash")
                {
                    m.Items.Add(Ui.MI("휴지통 열기", 0xE8E5, delegate { Click(it); }));
                    MenuItem em = Ui.MI(trashCount > 0 ? "휴지통 비우기 (" + trashCount + "개)" : "휴지통 비우기", 0xE74D, delegate { Native.EmptyRecycle(new WindowInteropHelper(this).Handle); RefreshRunning(); }); em.IsEnabled = trashCount > 0; m.Items.Add(em);
                }
                else if (it.Kind == "folder")
                {
                    m.Items.Add(Ui.MI("탐색기에서 열기", 0xE8E5, delegate { Process.Start("explorer.exe", "\"" + it.Path + "\""); }));
                    MenuItem sk = Ui.MI("스택으로 펼치기", 0, delegate { it.Stack = !it.Stack; Save(); }); sk.IsCheckable = true; sk.IsChecked = it.Stack; m.Items.Add(sk);
                }
                else if (it.Kind != "desktop")
                {
                    m.Items.Add(Ui.MI(it.Wins.Count > 0 ? "새 창 열기" : "열기", 0xE8E5, delegate { Launch(it, null, false); it.BounceT = st.Bounce ? 0.9 : 0; }));
                    if (it.ExePath != null) m.Items.Add(Ui.MI("관리자 권한으로 실행", 0xE7EF, delegate { Launch(it, null, true); }));
                    if (it.Kind != "uri") m.Items.Add(Ui.MI("파일 위치 열기", 0xE838, delegate { try { Process.Start("explorer.exe", "/select,\"" + (it.Kind == "run" ? it.ExePath : it.Path) + "\""); } catch { } }));
                    if (it.Wins.Count > 0) m.Items.Add(Ui.MI(it.Wins.Count > 1 ? "창 " + it.Wins.Count + "개 모두 닫기" : "창 닫기", 0xE711, delegate { foreach (WinInfo w in it.Wins) CloseWin(w.H); }));
                }
                m.Items.Add(new Separator());
                m.Items.Add(Ui.MI("아이콘 바꾸기…", 0xE790, delegate { Picker.Open(this, it); }));
                m.Items.Add(Ui.MI("이름 바꾸기…", 0xE8AC, delegate { string n = Ui.Ask("이름 바꾸기", "독에 보일 이름", it.Label); if (!string.IsNullOrEmpty(n)) { it.Label = n.Trim(); Save(); } }));
                if (it.Pinned) m.Items.Add(Ui.MI("독에서 제거", 0xE738, delegate { items.Remove(it); Save(); Rebuild(); }));
                else m.Items.Add(Ui.MI("독에 고정", 0xE718, delegate { runItems.Remove(it); it.Pinned = true; it.Kind = "app"; it.Path = it.ExePath; AddItems(new Item[] { it }); }));
                m.Items.Add(new Separator());
            }
            else if (hit != null && hit.IsSep && hit.Pinned) { Item sp = hit; m.Items.Add(Ui.MI("구분선 제거", 0xE738, delegate { items.Remove(sp); Save(); Rebuild(); })); m.Items.Add(new Separator()); }

            MenuItem add = Ui.MI("항목 추가", 0xE710, null);
            add.Items.Add(Ui.MI("설치된 앱에서 고르기…", 0xE71D, delegate { Finder.Open(this); }));
            add.Items.Add(Ui.MI("프로그램·파일…", 0xE8E5, delegate { PickFiles(false); }));
            add.Items.Add(Ui.MI("폴더(스택)…", 0xE8B7, delegate { PickFiles(true); }));
            add.Items.Add(new Separator());
            add.Items.Add(Ui.MI("구분선", 0xE76F, delegate { AddSpecial("sep"); }));
            add.Items.Add(Ui.MI("휴지통", 0xE74D, delegate { AddSpecial("trash"); }));
            add.Items.Add(Ui.MI("바탕화면 보기", 0xECA5, delegate { AddSpecial("desktop"); }));
            add.Items.Add(Ui.MI("Windows 설정", 0xE713, delegate { AddSpecial("settings"); }));
            m.Items.Add(add);
            m.Items.Add(Sub("아이콘 스타일", 0xE790, IconStyle.PackNames, st.Pack, delegate(int i) { st.Pack = i; Changed(); }));
            m.Items.Add(Sub("테마", 0xE771, Array.ConvertAll(Theme.All, delegate(Theme t) { return t.Name; }), st.Theme, delegate(int i) { st.Theme = i; Changed(); }));
            m.Items.Add(Sub("아이콘 모양", 0xE739, IconStyle.ShapeNames, st.Shape, delegate(int i) { st.Shape = i; Changed(); }));
            m.Items.Add(Sub("크기", 0xE740, SizeNames, st.Size, delegate(int i) { st.Size = i; Changed(); }));
            m.Items.Add(Sub("위치", 0xE7C2, EdgeNames, st.Edge, delegate(int i) { st.Edge = i; Changed(); }));
            MenuItem ah = Ui.MI("자동 숨기기", 0, delegate { st.AutoHide = !st.AutoHide; Changed(); }); ah.IsCheckable = true; ah.IsChecked = st.AutoHide; m.Items.Add(ah);
            m.Items.Add(new Separator());
            m.Items.Add(Ui.MI("PineDock 설정…", 0xE713, delegate { SettingsWin.Open(this, 0); }));
            m.Items.Add(Ui.MI("PineDock 종료", 0xE7E8, delegate { Quit(); }));
            m.PlacementTarget = this; m.Placement = PlacementMode.MousePoint;
            m.Closed += delegate { openMenu = null; }; openMenu = m; m.IsOpen = true;
        }
        static void CloseWin(IntPtr h) { try { PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero); } catch { } }
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        MenuItem Sub(string head, int glyph, string[] names, int cur, Action<int> pick)
        {
            MenuItem p = Ui.MI(head, glyph, null);
            for (int i = 0; i < names.Length; i++) { int k = i; MenuItem c = new MenuItem { Header = names[k], IsCheckable = true, IsChecked = k == cur }; c.Click += delegate { pick(k); }; p.Items.Add(c); }
            return p;
        }
        // 설정이 바뀌면 저장하고 다시 그린다
        public void Changed() { st.Clamp(); st.Save(); ApplyHotkey(); Rebuild(); if (SettingsWin.Current != null) SettingsWin.Current.Refresh(); }
        public void ItemChanged(Item it) { Faces.Forget(it); Save(); Rebuild(); }

        // ───────── 폴더 스택 ─────────
        void OpenStack(Item it)
        {
            if (openStack != null) { openStack.Close(); return; }
            Point c = PointToScreen(new Point(Canvas.GetLeft(it.Root) + baseSz / 2, st.Edge == 1 ? BarTop() + baseSz + barPadV * 2 : BarTop()));
            Window w = Stack.Build(it, new Point(c.X * scaleK, c.Y * scaleK), st.Edge == 1);
            w.Closed += delegate { openStack = null; }; openStack = w; w.Show(); w.Activate();
        }

        // ───────── 단축키 · 트레이 · 종료 ─────────
        IntPtr WndProc(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
        {
            if (msg == 0x312 && w.ToInt32() == 0x5044) { Wake(); userHidden = !userHidden; if (!userHidden) { lastInside = DateTime.Now; Topmost = false; Topmost = true; } handled = true; }
            return IntPtr.Zero;
        }
        void ApplyHotkey()
        {
            if (ShotMode) return; IntPtr h = new WindowInteropHelper(this).Handle; if (h == IntPtr.Zero) return;
            Native.UnregisterHotKey(h, 0x5044); HotkeyFailed = st.Hotkey && !Native.RegisterHotKey(h, 0x5044, 0x1 | 0x2 | 0x4000, 0x44);
        }
        public bool HotkeyFailed;
        public void ToggleHidden() { userHidden = !userHidden; }
        void MakeTray()
        {
            tray = new System.Windows.Forms.NotifyIcon { Icon = Brand.TrayIcon(), Text = "PineDock — 우클릭: 메뉴, 더블클릭: 설정", Visible = true };
            tray.MouseUp += delegate(object s, System.Windows.Forms.MouseEventArgs e) { if (e.Button == System.Windows.Forms.MouseButtons.Right) { Native.SetForegroundWindow(new WindowInteropHelper(this).Handle); ShowMenu(null, true); } };
            tray.DoubleClick += delegate { SettingsWin.Open(this, 0); };
        }
        public void Quit() { if (tray != null) { tray.Visible = false; tray.Dispose(); } Application.Current.Shutdown(); }

        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public static bool IsAutoStart() { try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey)) { return k != null && k.GetValue("PineDock") != null; } } catch { return false; } }
        public static void SetAutoStart(bool on) { try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true)) { if (on) k.SetValue("PineDock", "\"" + System.Reflection.Assembly.GetExecutingAssembly().Location + "\""); else k.DeleteValue("PineDock", false); } } catch { } }

        // ───────── 테스트: 독을 PNG 로 ─────────
        public void ShotTo(string path, string bgKind)
        {
            for (int i = 0; i < 30; i++) Layout(0.05);
            int w = (int)canvasW, h = (int)canvasH; cv.Measure(new Size(w, h)); cv.Arrange(new Rect(0, 0, w, h)); cv.UpdateLayout();
            RenderTargetBitmap rtb = new RenderTargetBitmap(w * 2, h * 2, 192, 192, PixelFormats.Pbgra32);
            DrawingVisual bg = new DrawingVisual(); using (DrawingContext dc = bg.RenderOpen()) dc.DrawRectangle(bgKind == "light" ? (Brush)new LinearGradientBrush(Color.FromRgb(0xE8, 0xEE, 0xF6), Color.FromRgb(0xF6, 0xE6, 0xD8), 30) : new LinearGradientBrush(Color.FromRgb(0x2B, 0x3A, 0x67), Color.FromRgb(0xC4, 0x7A, 0x9C), 30), null, new Rect(0, 0, w, h));
            rtb.Render(bg); rtb.Render(cv);
            PngBitmapEncoder enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(rtb)); using (FileStream fs = File.Create(path)) enc.Save(fs);
        }
        // 점검용: 각 아이콘 가운데를 눌렀다 뗀 위치에서 그 아이콘이 잡히는지 (클릭 → 실행 경로)
        public string HitCheck()
        {
            for (int i = 0; i < 10; i++) Layout(0.05); cv.UpdateLayout(); int ok = 0, n = 0; string bad = "";
            foreach (Item it in view) { if (it.IsSep || it.Root == null) continue; n++; Point c = new Point(Canvas.GetLeft(it.Root) + baseSz / 2, Canvas.GetTop(it.Root) + baseSz / 2); if (ItemAt(cv.InputHitTest(c)) == it) ok++; else bad += it.Label + " "; }
            return ok + "/" + n + (bad.Length > 0 ? " 실패: " + bad : "");
        }
        // ───────── 성능 측정: 마우스가 아이콘 위를 오가는 것처럼 움직이며 프레임 간격을 잰다 ─────────
        string perfOut; System.Diagnostics.Stopwatch perfSw = new System.Diagnostics.Stopwatch(); double perfLast = -1, perfDur;
        List<double> perfGap = new List<double>(), perfLayout = new List<double>(); TimeSpan perfCpu0;
        public void PerfRun(string outPath, double seconds) { perfOut = outPath; perfDur = seconds; perfSw.Start(); perfCpu0 = Process.GetCurrentProcess().TotalProcessorTime; Wake(); }
        void PerfStep()
        {
            double t = perfSw.Elapsed.TotalSeconds; if (perfLast >= 0) perfGap.Add((t - perfLast) * 1000); perfLast = t;
            double left = (canvasW - view.Count * (baseSz + gap)) / 2, right = canvasW - left, ph = (t * 0.45) % 1;     // 약 2.2초에 한 번 왕복
            fakeMouseX = left + (right - left) * (ph < 0.5 ? ph * 2 : 2 - ph * 2);
            if (t < perfDur) return;
            string o = perfOut; perfOut = null; perfGap.RemoveAt(0);
            double cpu = (Process.GetCurrentProcess().TotalProcessorTime - perfCpu0).TotalSeconds / t * 100;
            List<double> g = new List<double>(perfGap); g.Sort(); List<double> l = new List<double>(perfLayout); l.Sort();
            int hitch = g.FindAll(delegate(double v) { return v > 25; }).Count;
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("frames " + g.Count + " in " + t.ToString("0.0") + "s  (avg fps " + (g.Count / t).ToString("0") + ")");
            sb.AppendLine("frame gap ms  avg " + Avg(g).ToString("0.0") + "  p50 " + g[g.Count / 2].ToString("0.0") + "  p95 " + g[(int)(g.Count * 0.95)].ToString("0.0") + "  max " + g[g.Count - 1].ToString("0.0"));
            sb.AppendLine("hitches >25ms " + hitch + " (" + (hitch * 100.0 / g.Count).ToString("0.0") + "%)");
            sb.AppendLine("layout ms  avg " + Avg(l).ToString("0.00") + "  p95 " + l[(int)(l.Count * 0.95)].ToString("0.00") + "  max " + l[l.Count - 1].ToString("0.00"));
            sb.AppendLine("cpu % of one core " + cpu.ToString("0"));
            System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew(); Native.TopWindows(); double a1 = w.Elapsed.TotalMilliseconds;
            w.Restart(); Native.RecycleCount(); double a2 = w.Elapsed.TotalMilliseconds; w.Restart(); Native.ForegroundIsFullscreen(null); double a3 = w.Elapsed.TotalMilliseconds;
            sb.AppendLine("ui-thread poll ms  windows " + a1.ToString("0.0") + "  recycle " + a2.ToString("0.0") + "  fullscreen " + a3.ToString("0.0"));
            File.WriteAllText(o, sb.ToString()); Application.Current.Shutdown();
        }
        static double Avg(List<double> v) { double s = 0; foreach (double x in v) s += x; return v.Count == 0 ? 0 : s / v.Count; }
        public void SimDrag(double x, double y) { if (items.Count < 2) return; drag = items[1]; dragging = true; dragX = x; dragY = y; double barY = BarTop(); removeMode = st.Edge == 1 ? y > barY + baseSz * 2 : y < barY - baseSz * 0.9; dropIndex = IndexAtX(x, drag); gapItem.Scale = 1; }
    }
}
