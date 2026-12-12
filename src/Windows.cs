using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace PineDock
{
    // ───────────────────────── 설정 창 ─────────────────────────
    class SettingsWin
    {
        public static SettingsWin Current; public Window Win; DockWindow dock; int tab; ScrollViewer content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(24, 4, 20, 20) }; List<Border> navs = new List<Border>();
        static readonly string[] TabNames = { "모양", "아이콘", "동작", "항목", "백업 · 정보" }; static readonly int[] TabGlyph = { 0xE771, 0xE790, 0xE945, 0xE71D, 0xE946 };

        public static void Open(DockWindow d, int tab) { if (Current != null) { Current.Show(tab); Current.Win.Activate(); return; } Current = new SettingsWin(d, tab); Current.Win.Show(); }
        public SettingsWin(DockWindow d, int t)
        {
            dock = d; tab = t; Grid body; Win = Ui.Frame("PineDock 설정", 820, 600, out body); Win.Closed += delegate { Current = null; };
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) }); body.ColumnDefinitions.Add(new ColumnDefinition());
            StackPanel nav = new StackPanel { Margin = new Thickness(12, 4, 0, 16) };
            for (int i = 0; i < TabNames.Length; i++)
            {
                int k = i; StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal }; TextBlock g = Ui.G(TabGlyph[i], 15, Ui.Sub); g.Margin = new Thickness(0, 0, 12, 0); sp.Children.Add(g); sp.Children.Add(Ui.T(TabNames[i], 13.5));
                Border b = new Border { Child = sp, Padding = new Thickness(14, 10, 14, 10), CornerRadius = new CornerRadius(9), Margin = new Thickness(0, 0, 0, 3), Cursor = Cursors.Hand, Background = Brushes.Transparent };
                b.MouseLeftButtonUp += delegate { Show(k); }; b.MouseEnter += delegate { if (tab != k) b.Background = Ui.B(Ui.Panel); }; b.MouseLeave += delegate { if (tab != k) b.Background = Brushes.Transparent; };
                navs.Add(b); nav.Children.Add(b);
            }
            body.Children.Add(nav); Grid.SetColumn(content, 1); body.Children.Add(content); Show(t);
        }
        public void Show(int t)
        {
            tab = t; for (int i = 0; i < navs.Count; i++) { navs[i].Background = i == t ? Ui.B(Ui.Card) : Brushes.Transparent; ((TextBlock)((StackPanel)navs[i].Child).Children[0]).Foreground = Ui.B(i == t ? Ui.Accent : Ui.Sub); }
            Refresh();
        }
        public void Refresh()
        {
            double off = content.VerticalOffset; StackPanel p = new StackPanel();
            TextBlock h = Ui.T(TabNames[tab], 22, Ui.Text, true); h.Margin = new Thickness(0, 0, 0, 14); p.Children.Add(h);
            if (tab == 0) LookTab(p); else if (tab == 1) IconTab(p); else if (tab == 2) BehaviorTab(p); else if (tab == 3) ItemsTab(p); else BackupTab(p);
            content.Content = p; content.UpdateLayout(); content.ScrollToVerticalOffset(off);
        }
        Settings st { get { return dock.st; } }

        void LookTab(StackPanel p)
        {
            p.Children.Add(Ui.Head("테마"));
            WrapPanel tw = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
            for (int i = 0; i < Theme.All.Length; i++)
            {
                int k = i; Theme th = Theme.All[i]; Grid mini = new Grid { Width = 112, Height = 54 };
                mini.Children.Add(new Border { CornerRadius = new CornerRadius(8), Background = new LinearGradientBrush(Color.FromRgb(0x2B, 0x3A, 0x67), Color.FromRgb(0xC4, 0x7A, 0x9C), 30) });
                Border barB = new Border { CornerRadius = new CornerRadius(7), Background = th.Bar, BorderBrush = th.BarBorder, BorderThickness = new Thickness(1), Height = 24, Margin = new Thickness(12, 0, 12, 8), VerticalAlignment = VerticalAlignment.Bottom };
                StackPanel tiles = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                for (int j = 0; j < 4; j++) tiles.Children.Add(new Border { Width = 15, Height = 15, CornerRadius = new CornerRadius(4), Background = th.Tile, BorderBrush = th.TileBorder, BorderThickness = new Thickness(0.8), Margin = new Thickness(2, 0, 2, 0) });
                barB.Child = tiles; mini.Children.Add(barB);
                tw.Children.Add(Pickable(mini, th.Name, k == st.Theme, delegate { st.Theme = k; dock.Changed(); }));
            }
            p.Children.Add(tw);
            p.Children.Add(Ui.Head("아이콘 모양"));
            WrapPanel sw = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
            for (int i = 0; i < IconStyle.ShapeNames.Length; i++)
            {
                int k = i; Grid g = new Grid { Width = 112, Height = 54 };
                if (i < 4) g.Children.Add(new System.Windows.Shapes.Path { Data = IconStyle.Shape(i), Stretch = Stretch.Uniform, Width = 34, Height = 34, Fill = new LinearGradientBrush(Ui.C("#6BE0B6"), Ui.C("#1E7A5F"), 70) });
                else g.Children.Add(new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1.5), BorderBrush = Ui.B(Ui.C("#6BE0B6")), Child = Ui.G(0xE8B9, 16, Ui.C("#6BE0B6")) });
                sw.Children.Add(Pickable(g, IconStyle.ShapeNames[i], k == st.Shape, delegate { st.Shape = k; dock.Changed(); }));
            }
            p.Children.Add(sw);
            p.Children.Add(Ui.Block("크기", Ui.Seg(DockWindow.SizeNames, st.Size, delegate(int i) { st.Size = i; dock.Changed(); })));
            p.Children.Add(Ui.Block("마우스를 올렸을 때 확대", Ui.Seg(DockWindow.MagNames, st.Mag, delegate(int i) { st.Mag = i; dock.Changed(); })));
            p.Children.Add(Ui.Block("화면 위치", Ui.Seg(DockWindow.EdgeNames, st.Edge, delegate(int i) { st.Edge = i; dock.Changed(); })));
            int nm = System.Windows.Forms.Screen.AllScreens.Length;
            if (nm > 1) { string[] mn = new string[nm]; for (int i = 0; i < nm; i++) mn[i] = "모니터 " + (i + 1) + (System.Windows.Forms.Screen.AllScreens[i].Primary ? " (주)" : ""); p.Children.Add(Ui.Block("모니터", Ui.Seg(mn, Math.Min(st.Monitor, nm - 1), delegate(int i) { st.Monitor = i; dock.Changed(); }))); }
            p.Children.Add(Ui.Row("이름표 보이기", "아이콘 위에 마우스를 올리면 이름을 보여줍니다", Ui.Switch(st.Labels, delegate(bool v) { st.Labels = v; dock.Changed(); })));
        }

        // 그림 + 이름 카드 (선택되면 초록 테두리)
        static Border Pickable(UIElement pic, string name, bool on, Action pick)
        {
            StackPanel sp = new StackPanel(); sp.Children.Add(pic); TextBlock t = Ui.T(name, 12.5, on ? Ui.C("#BFF5DF") : Ui.Text); t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 7, 0, 0); sp.Children.Add(t);
            Border b = new Border { Child = sp, Padding = new Thickness(6, 6, 6, 8), CornerRadius = new CornerRadius(12), Margin = new Thickness(0, 0, 8, 8), BorderThickness = new Thickness(2), BorderBrush = Ui.B(on ? Ui.Accent : Ui.Line), Background = Ui.B(on ? Ui.AccentDim : Ui.Card), Cursor = Cursors.Hand };
            b.MouseLeftButtonUp += delegate { pick(); }; return b;
        }

        void IconTab(StackPanel p)
        {
            TextBlock d = Ui.T("독 전체 아이콘을 한 세트처럼 바꿉니다. 새로 넣는 프로그램도 같은 스타일로 자동으로 만들어져요.", 12.5, Ui.Sub); d.Margin = new Thickness(0, -6, 0, 14); d.MaxWidth = 540; d.HorizontalAlignment = HorizontalAlignment.Left; p.Children.Add(d);
            List<Item> sample = new List<Item>(); foreach (Item it in dock.items) if (!it.IsSep && sample.Count < 5) sample.Add(it);
            WrapPanel wp = new WrapPanel();
            for (int k = 0; k < IconStyle.PackNames.Length; k++)
            {
                int pk = k; StackPanel icons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
                foreach (Item it in sample) { Image im = new Image { Source = Faces.Make(it, pk, st.Theme, st.Shape == 4 ? 0 : st.Shape, it.Icon, it.Hue), Width = 34, Height = 34, Margin = new Thickness(2) }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); icons.Children.Add(im); }
                Border back = new Border { Child = icons, CornerRadius = new CornerRadius(8), Padding = new Thickness(6, 8, 6, 8), Background = Theme.All[st.Theme].Light ? Ui.B(Ui.C("#E9EDF3")) : Ui.B(Ui.C("#11131A")) };
                StackPanel col = new StackPanel { Width = 250 }; col.Children.Add(back);
                TextBlock dd = Ui.T(IconStyle.PackDesc[k], 11.5, Ui.Sub); dd.HorizontalAlignment = HorizontalAlignment.Center; dd.Margin = new Thickness(0, 6, 0, -4); col.Children.Add(dd);
                wp.Children.Add(Pickable(col, IconStyle.PackNames[k], k == st.Pack, delegate { st.Pack = pk; dock.Changed(); }));
            }
            p.Children.Add(wp);
            p.Children.Add(new Border { Height = 10 });
            p.Children.Add(Ui.Row("새 항목 자동 맞춤", "독에 새 프로그램을 넣으면 지금 스타일로 아이콘을 만들어 줍니다. 끄면 원래 아이콘 그대로 들어갑니다.", Ui.Switch(st.AutoStyleNew, delegate(bool v) { st.AutoStyleNew = v; dock.Changed(); })));
            StackPanel bt = new StackPanel { Orientation = Orientation.Horizontal };
            bt.Children.Add(Ui.Btn("모든 아이콘 자동으로 되돌리기", 0xE72C, 0, delegate { foreach (Item it in dock.items) { it.Icon = "auto"; it.Hue = -1; Faces.Forget(it); } dock.Save(); dock.Changed(); }));
            p.Children.Add(Ui.Block("개별 아이콘", bt));
            TextBlock info = Ui.T("기본 아이콘 " + IconLib.All.Count + "개 · 자동 인식 앱 " + "200개 이상 · 개별 아이콘은 독에서 우클릭 → 아이콘 바꾸기", 12, Ui.Dim); p.Children.Add(info);
        }

        void BehaviorTab(StackPanel p)
        {
            p.Children.Add(Ui.Row("자동 숨기기", "쓰지 않을 때 독을 화면 가장자리로 숨기고, 마우스를 가장자리로 가져가면 나타납니다", Ui.Switch(st.AutoHide, delegate(bool v) { st.AutoHide = v; dock.Changed(); })));
            p.Children.Add(Ui.Row("전체 화면 앱에서 비키기", "게임·영상을 전체 화면으로 볼 때 독을 숨깁니다", Ui.Switch(st.HideFullscreen, delegate(bool v) { st.HideFullscreen = v; dock.Changed(); })));
            p.Children.Add(Ui.Row("실행 중인 앱도 보이기", "독에 없는 프로그램도 켜져 있으면 구분선 뒤에 보여줍니다", Ui.Switch(st.ShowRunning, delegate(bool v) { st.ShowRunning = v; dock.Changed(); })));
            p.Children.Add(Ui.Row("실행할 때 튀어오르기", "아이콘을 눌러 프로그램을 켤 때 통통 튀는 효과", Ui.Switch(st.Bounce, delegate(bool v) { st.Bounce = v; dock.Changed(); })));
            p.Children.Add(Ui.Row("단축키 Ctrl + Alt + D", dock.HotkeyFailed ? "다른 프로그램이 이미 이 단축키를 쓰고 있어서 등록하지 못했어요" : "어디서든 독을 숨기거나 다시 보이게 합니다", Ui.Switch(st.Hotkey, delegate(bool v) { st.Hotkey = v; dock.Changed(); })));
            p.Children.Add(Ui.Row("Windows 시작할 때 실행", "컴퓨터를 켜면 PineDock 도 같이 켜집니다", Ui.Switch(DockWindow.IsAutoStart(), delegate(bool v) { DockWindow.SetAutoStart(v); })));
            p.Children.Add(Ui.Head("클릭 동작"));
            p.Children.Add(Ui.T("꺼져 있으면 실행 · 켜져 있으면 앞으로 · 이미 앞에 있으면 최소화 · 창이 여러 개면 돌아가며 전환\n아이콘 위에 파일을 놓으면 그 앱으로 열고, 휴지통에 놓으면 휴지통으로 보냅니다.", 12.5, Ui.Sub));
        }

        void ItemsTab(StackPanel p)
        {
            WrapPanel bt = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
            Action<string, int, Action> add = delegate(string t, int g, Action a) { Border b = Ui.Btn(t, g, t == "설치된 앱" ? 1 : 0, a); b.Margin = new Thickness(0, 0, 8, 8); bt.Children.Add(b); };
            add("설치된 앱", 0xE71D, delegate { Finder.Open(dock); }); add("파일", 0xE8E5, delegate { dock.PickFiles(false); Refresh(); }); add("폴더", 0xE8B7, delegate { dock.PickFiles(true); Refresh(); });
            add("구분선", 0xE76F, delegate { dock.AddSpecial("sep"); Refresh(); }); add("휴지통", 0xE74D, delegate { dock.AddSpecial("trash"); Refresh(); }); add("바탕화면", 0xECA5, delegate { dock.AddSpecial("desktop"); Refresh(); });
            p.Children.Add(bt);
            StackPanel list = new StackPanel();
            for (int i = 0; i < dock.items.Count; i++)
            {
                Item it = dock.items[i]; int idx = i; Grid row = new Grid { Margin = new Thickness(0, 0, 0, 6) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(48) }); row.ColumnDefinitions.Add(new ColumnDefinition()); row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                UIElement ic = it.IsSep ? (UIElement)new Border { Width = 2, Height = 26, Background = Ui.B(Ui.Sub) } : new Image { Source = Faces.Make(it, st), Width = 34, Height = 34 };
                row.Children.Add(ic);
                StackPanel nm = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; nm.Children.Add(Ui.T(it.IsSep ? "구분선" : it.Label, 13.5));
                string kd = it.Kind == "app" ? it.Path : it.Kind == "folder" ? (it.Stack ? "폴더 스택 · " : "폴더 · ") + it.Path : it.Kind == "trash" ? "휴지통" : it.Kind == "desktop" ? "바탕화면 보기" : it.Kind == "uri" ? it.Path : it.Kind == "sep" ? "" : it.Path;
                if (kd.Length > 0) { TextBlock k = Ui.T(kd, 11.5, Ui.Dim); k.TextTrimming = TextTrimming.CharacterEllipsis; k.TextWrapping = TextWrapping.NoWrap; nm.Children.Add(k); }
                Grid.SetColumn(nm, 1); row.Children.Add(nm);
                StackPanel act = new StackPanel { Orientation = Orientation.Horizontal };
                Action<int, string, Action> b2 = delegate(int g, string tip, Action a) { Border b = Ui.Btn("", g, 3, a); b.ToolTip = tip; b.Margin = new Thickness(2, 0, 0, 0); act.Children.Add(b); };
                b2(0xE70E, "위로", delegate { if (idx > 0) { dock.items.RemoveAt(idx); dock.items.Insert(idx - 1, it); dock.Save(); dock.Rebuild(); Refresh(); } });
                b2(0xE70D, "아래로", delegate { if (idx < dock.items.Count - 1) { dock.items.RemoveAt(idx); dock.items.Insert(idx + 1, it); dock.Save(); dock.Rebuild(); Refresh(); } });
                if (!it.IsSep) { b2(0xE790, "아이콘 바꾸기", delegate { Picker.Open(dock, it); }); b2(0xE8AC, "이름 바꾸기", delegate { string n = Ui.Ask("이름 바꾸기", "독에 보일 이름", it.Label); if (!string.IsNullOrEmpty(n)) { it.Label = n.Trim(); dock.Save(); Refresh(); } }); }
                b2(0xE74D, "독에서 제거", delegate { dock.items.Remove(it); dock.Save(); dock.Rebuild(); Refresh(); });
                Grid.SetColumn(act, 2); row.Children.Add(act);
                list.Children.Add(new Border { Child = row, Background = Ui.B(Ui.Card), CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 7, 8, 7), Margin = new Thickness(0, 0, 0, 6) });
            }
            p.Children.Add(list);
        }

        void BackupTab(StackPanel p)
        {
            StackPanel bt = new StackPanel { Orientation = Orientation.Horizontal };
            Border ex = Ui.Btn("내보내기", 0xEDE1, 0, delegate
            {
                SaveFileDialog d = new SaveFileDialog { Title = "PineDock 백업 저장", FileName = "PineDock-" + DateTime.Now.ToString("yyyyMMdd") + ".pinedock", Filter = "PineDock 백업|*.pinedock" };
                if (d.ShowDialog() == true) { try { Store.Export(d.FileName, st, dock.items); Toast("백업을 저장했어요"); } catch (Exception e) { Toast("저장 실패: " + e.Message); } }
            });
            ex.Margin = new Thickness(0, 0, 8, 0); bt.Children.Add(ex);
            Border im = Ui.Btn("가져오기", 0xE8B5, 0, delegate
            {
                OpenFileDialog d = new OpenFileDialog { Title = "PineDock 백업 열기", Filter = "PineDock 백업|*.pinedock" };
                if (d.ShowDialog() == true) { try { if (Store.Import(d.FileName, st, dock.items)) { foreach (Item it in dock.items) Faces.Prepare(it); dock.Save(); dock.Changed(); Toast("백업을 불러왔어요"); } else Toast("PineDock 백업 파일이 아니에요"); } catch (Exception e) { Toast("불러오기 실패: " + e.Message); } }
            });
            im.Margin = new Thickness(0, 0, 8, 0); bt.Children.Add(im);
            bt.Children.Add(Ui.Btn("처음 상태로 초기화", 0xE72C, 2, delegate
            {
                if (!Confirm("처음 상태로 되돌릴까요?", "독 항목과 설정이 기본값으로 바뀝니다. 먼저 내보내기로 백업해 두면 되돌릴 수 있어요.")) return;
                Settings d = new Settings(); st.Theme = d.Theme; st.Shape = d.Shape; st.Size = d.Size; st.Mag = d.Mag; st.Pack = d.Pack; st.Edge = d.Edge; st.AutoHide = d.AutoHide; st.ShowRunning = d.ShowRunning; st.HideFullscreen = d.HideFullscreen; st.Bounce = d.Bounce; st.Labels = d.Labels; st.AutoStyleNew = d.AutoStyleNew; st.Hotkey = d.Hotkey; st.Monitor = d.Monitor;
                dock.items.Clear(); dock.items.AddRange(Store.Defaults()); foreach (Item it in dock.items) Faces.Prepare(it); dock.Save(); dock.Changed();
            }));
            p.Children.Add(Ui.Block("설정 백업", bt));
            Border fo = Ui.Btn("폴더 열기", 0xE838, 0, delegate { try { Directory.CreateDirectory(Settings.Dir); Process.Start("explorer.exe", "\"" + Settings.Dir + "\""); } catch { } }); fo.HorizontalAlignment = HorizontalAlignment.Left; p.Children.Add(Ui.Block("설정 폴더", fo));
            p.Children.Add(Ui.Head("단축 사용법"));
            string[] tips = { "아이콘을 끌어서 순서 바꾸기 · 독 밖으로 끌어내 놓으면 제거", "파일·폴더·바로가기를 독에 끌어다 놓으면 그 자리에 추가", "앱 아이콘 위에 파일을 놓으면 그 앱으로 열기", "Ctrl + Alt + D 로 독 숨기기/보이기", "트레이 아이콘을 두 번 누르면 설정 열기" };
            foreach (string t in tips) { StackPanel r = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 7) }; TextBlock g = Ui.G(0xE73E, 11, Ui.Accent); g.Margin = new Thickness(0, 1, 10, 0); r.Children.Add(g); r.Children.Add(Ui.T(t, 12.5, Ui.Sub)); p.Children.Add(r); }
            TextBlock v = Ui.T("PineDock 3.0 · 기본 아이콘 " + IconLib.All.Count + "개 · 스타일 팩 " + IconStyle.PackNames.Length + "종", 12, Ui.Dim); v.Margin = new Thickness(0, 14, 0, 0); p.Children.Add(v);
        }

        void Toast(string msg)
        {
            Border t = new Border { Background = Ui.B(Ui.AccentDim), BorderBrush = Ui.B(Ui.Accent), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9), Padding = new Thickness(14, 8, 14, 8), Child = Ui.T(msg, 13, Ui.C("#BFF5DF")), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 18) };
            Grid g = (Grid)((Grid)((Border)Win.Content).Child).Children[1]; Grid.SetColumnSpan(t, 2); g.Children.Add(t);
            DispatcherTimer d = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.2) }; d.Tick += delegate { d.Stop(); g.Children.Remove(t); }; d.Start();
        }
        public static bool Confirm(string title, string msg)
        {
            Grid body; Window w = Ui.Frame(title, 420, 170, out body); bool[] ok = { false };
            StackPanel sp = new StackPanel { Margin = new Thickness(20, 0, 20, 16) }; sp.Children.Add(Ui.T(msg, 13, Ui.Sub));
            StackPanel bt = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };
            Border c = Ui.Btn("취소", 0, 0, delegate { w.Close(); }); c.Margin = new Thickness(0, 0, 8, 0); bt.Children.Add(c); bt.Children.Add(Ui.Btn("확인", 0, 2, delegate { ok[0] = true; w.Close(); }));
            sp.Children.Add(bt); body.Children.Add(sp); w.ShowDialog(); return ok[0];
        }
    }

    // ───────────────────────── 아이콘 고르기 ─────────────────────────
    class Picker
    {
        DockWindow dock; Item it; string spec; int hue; Image preview = new Image { Width = 132, Height = 132 }; TextBlock mode = Ui.T("", 12, Ui.Sub); WrapPanel grid = new WrapPanel(); TextBox search = Ui.Input(""); int cat = 0;
        List<Border> swatches = new List<Border>(); public Window Win;
        static readonly int[] Hues = { -1, 0, 18, 32, 48, 90, 145, 175, 195, 212, 235, 262, 290, 325 };

        public static Window Open(DockWindow d, Item it) { Picker p = new Picker(d, it); p.Win.Show(); return p.Win; }
        public Picker(DockWindow d, Item item)
        {
            dock = d; it = item; spec = it.Icon; hue = it.Hue; Grid body; Win = Ui.Frame("아이콘 바꾸기 — " + it.Label, 800, 600, out body);
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(250) }); body.ColumnDefinitions.Add(new ColumnDefinition());
            body.RowDefinitions.Add(new RowDefinition()); body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            // 왼쪽: 미리보기 + 바탕 선택 + 색
            StackPanel left = new StackPanel { Margin = new Thickness(20, 4, 12, 0) };
            Border pv = new Border { Child = preview, Background = Theme.All[d.st.Theme].Light ? Ui.B(Ui.C("#E9EDF3")) : Ui.B(Ui.C("#0F1117")), CornerRadius = new CornerRadius(14), Padding = new Thickness(18), HorizontalAlignment = HorizontalAlignment.Stretch };
            RenderOptions.SetBitmapScalingMode(preview, BitmapScalingMode.HighQuality); left.Children.Add(pv);
            mode.Margin = new Thickness(0, 8, 0, 12); mode.HorizontalAlignment = HorizontalAlignment.Center; left.Children.Add(mode);
            Action<string, int, Action> lb = delegate(string t, int g, Action a) { Border b = Ui.Btn(t, g, 0, a); b.Margin = new Thickness(0, 0, 0, 6); left.Children.Add(b); };
            lb("자동 추천", 0xE945, delegate { spec = "auto"; Update(); });
            lb("원본 아이콘", 0xE8B9, delegate { spec = "orig"; Update(); });
            lb("이미지 파일…", 0xE8E5, delegate
            {
                OpenFileDialog od = new OpenFileDialog { Title = "아이콘 이미지", Filter = "이미지|*.png;*.ico;*.jpg;*.jpeg;*.bmp;*.gif" };
                if (od.ShowDialog() == true) { spec = "file:" + od.FileName; Update(); }
            });
            TextBlock ch = Ui.T("색", 12.5, Ui.Sub); ch.Margin = new Thickness(0, 12, 0, 8); left.Children.Add(ch);
            WrapPanel sw = new WrapPanel();
            foreach (int h in Hues)
            {
                int hh = h; Border s = new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Margin = new Thickness(0, 0, 6, 6), Cursor = Cursors.Hand, BorderThickness = new Thickness(2), Tag = h };
                if (h < 0) { s.Background = new LinearGradientBrush(Ui.C("#FF6B6B"), Ui.C("#4F8BFF"), 45); s.Child = Ui.G(0xE945, 11, Colors.White); s.ToolTip = "자동 색"; }
                else s.Background = Ui.B(ToneKit.Hsv(h, .62, .92));
                s.MouseLeftButtonUp += delegate { hue = hh; Update(); FillGrid(); }; swatches.Add(s); sw.Children.Add(s);
            }
            left.Children.Add(sw); body.Children.Add(left);
            // 오른쪽: 검색 + 카테고리 + 라이브러리
            Grid right = new Grid { Margin = new Thickness(8, 4, 20, 0) }; right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); right.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); right.RowDefinitions.Add(new RowDefinition());
            Grid sg = Ui.Search(search, "아이콘 검색 (예: 음악, 게임, 폴더)");
            search.TextChanged += delegate { FillGrid(); }; right.Children.Add(sg);
            WrapPanel cats = Ui.Seg(IconLib.Cats, 0, delegate(int i) { cat = i; FillGrid(); }); cats.Margin = new Thickness(0, 10, 0, 4); Grid.SetRow(cats, 1); right.Children.Add(cats);
            ScrollViewer sv = new ScrollViewer { Content = grid, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }; Grid.SetRow(sv, 2); right.Children.Add(sv);
            Grid.SetColumn(right, 1); body.Children.Add(right);
            // 아래 버튼
            StackPanel bt = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(20, 12, 20, 18) };
            Border c = Ui.Btn("취소", 0, 0, delegate { Win.Close(); }); c.Margin = new Thickness(0, 0, 8, 0); bt.Children.Add(c);
            bt.Children.Add(Ui.Btn("적용", 0xE73E, 1, delegate { it.Icon = spec; it.Hue = hue; dock.ItemChanged(it); if (SettingsWin.Current != null) SettingsWin.Current.Refresh(); Win.Close(); }));
            Grid.SetRow(bt, 1); Grid.SetColumnSpan(bt, 2); body.Children.Add(bt);
            Update(); FillGrid();
        }
        void Update()
        {
            Settings st = dock.st; preview.Source = Faces.Make(it, st.Pack, st.Theme, st.Shape, spec, hue);
            LibIcon li = spec.StartsWith("lib:") ? IconLib.Get(spec.Substring(4)) : null;
            mode.Text = spec == "auto" ? "자동 추천 (" + IconStyle.PackNames[st.Pack] + " 스타일)" : spec == "orig" ? "원본 아이콘" : spec.StartsWith("file:") ? "이미지 파일: " + Path.GetFileName(spec.Substring(5)) : li != null ? "기본 아이콘: " + li.Name : spec;
            foreach (Border s in swatches) s.BorderBrush = Ui.B((int)s.Tag == hue ? Colors.White : Colors.Transparent);
            foreach (UIElement e in grid.Children) { Border b = (Border)e; bool on = li != null && li.Key == (string)b.Tag; b.BorderBrush = Ui.B(on ? Ui.Accent : Colors.Transparent); b.Background = Ui.B(on ? Ui.AccentDim : Colors.Transparent); }
        }
        void FillGrid()
        {
            grid.Children.Clear(); string q = (search.Text ?? "").Trim().ToLowerInvariant(); Settings st = dock.st;
            foreach (LibIcon li in IconLib.All)
            {
                if (cat > 0 && li.Cat != IconLib.Cats[cat]) continue;
                if (q.Length > 0 && !li.Name.ToLowerInvariant().Contains(q) && !li.Key.Contains(q) && !li.Cat.Contains(q)) continue;
                LibIcon cur = li; StackPanel sp = new StackPanel { Width = 76 };
                Image im = new Image { Source = Faces.Lib(li, hue, st.Pack == 0 ? 1 : st.Pack, st.Theme, st.Shape == 4 ? 0 : st.Shape), Width = 46, Height = 46 }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); sp.Children.Add(im);
                TextBlock t = Ui.T(li.Name, 11, Ui.Sub); t.HorizontalAlignment = HorizontalAlignment.Center; t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; t.Margin = new Thickness(0, 4, 0, 0); sp.Children.Add(t);
                Border b = new Border { Child = sp, Padding = new Thickness(4, 8, 4, 6), CornerRadius = new CornerRadius(10), Margin = new Thickness(0, 0, 4, 4), BorderThickness = new Thickness(1.5), Cursor = Cursors.Hand, Tag = li.Key, ToolTip = li.Name };
                b.MouseLeftButtonUp += delegate { spec = "lib:" + cur.Key; Update(); };
                grid.Children.Add(b);
            }
            Update();
        }
    }

    // ───────────────────────── 설치된 앱 찾기 ─────────────────────────
    class Finder
    {
        class Entry { public string Name, Path; public bool On, InDock; public Border Row; public Image Img; public Border Check; }
        public static Window Open(DockWindow d)
        {
            Grid body; Window w = Ui.Frame("설치된 앱에서 고르기", 600, 640, out body);
            body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); body.RowDefinitions.Add(new RowDefinition()); body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            TextBox search = Ui.Input(""); Grid sgr = Ui.Search(search, "앱 이름 검색"); sgr.Margin = new Thickness(20, 0, 20, 10); body.Children.Add(sgr);
            StackPanel list = new StackPanel(); ScrollViewer sv = new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(20, 0, 14, 0) }; Grid.SetRow(sv, 1); body.Children.Add(sv);
            Grid foot = new Grid { Margin = new Thickness(20, 12, 20, 18) }; TextBlock cnt = Ui.T("앱을 눌러 고르세요", 12.5, Ui.Sub); foot.Children.Add(cnt);
            List<Entry> all = Scan(d);
            Action count = delegate { int n = all.Count(e => e.On); cnt.Text = n == 0 ? "앱을 눌러 고르세요 · 전체 " + all.Count + "개" : n + "개 골랐어요"; };
            Border addB = Ui.Btn("독에 추가", 0xE710, 1, delegate { List<Item> l = new List<Item>(); foreach (Entry e in all) if (e.On) { Item it = Item.FromPath(e.Path, d.st.AutoStyleNew); it.Label = e.Name; l.Add(it); } if (l.Count > 0) d.AddItems(l); if (SettingsWin.Current != null) SettingsWin.Current.Refresh(); w.Close(); });
            addB.HorizontalAlignment = HorizontalAlignment.Right; foot.Children.Add(addB); Grid.SetRow(foot, 2); body.Children.Add(foot);
            foreach (Entry e in all)
            {
                Entry en = e; Grid g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(42) }); g.ColumnDefinitions.Add(new ColumnDefinition());
                en.Check = new Border { Width = 20, Height = 20, CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1.5), BorderBrush = Ui.B(Ui.Line), HorizontalAlignment = HorizontalAlignment.Left };
                g.Children.Add(en.Check); en.Img = new Image { Width = 30, Height = 30, HorizontalAlignment = HorizontalAlignment.Left }; Grid.SetColumn(en.Img, 1); g.Children.Add(en.Img);
                StackPanel nm = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; nm.Children.Add(Ui.T(en.Name, 13.5));
                Item probe = new Item { Kind = "app", Path = en.Path, Label = en.Name }; Match mt = IconLib.Find(probe);
                string sub = en.InDock ? "이미 독에 있어요" : mt != null ? "자동 아이콘: " + IconLib.Get(mt.Key).Name : "원래 아이콘에서 스타일을 따서 만들어요";
                nm.Children.Add(Ui.T(sub, 11.5, en.InDock ? Ui.Dim : Ui.Sub)); Grid.SetColumn(nm, 2); g.Children.Add(nm);
                en.Row = new Border { Child = g, Padding = new Thickness(12, 8, 12, 8), CornerRadius = new CornerRadius(10), Margin = new Thickness(0, 0, 0, 4), Background = Ui.B(Ui.Card), Cursor = en.InDock ? Cursors.Arrow : Cursors.Hand, Opacity = en.InDock ? 0.5 : 1 };
                en.Row.MouseLeftButtonUp += delegate
                {
                    if (en.InDock) return; en.On = !en.On; en.Check.Background = Ui.B(en.On ? Ui.Accent : Colors.Transparent); en.Check.BorderBrush = Ui.B(en.On ? Ui.Accent : Ui.Line);
                    en.Check.Child = en.On ? Ui.G(0xE73E, 11, Ui.C("#0E2A20")) : null; en.Row.Background = Ui.B(en.On ? Ui.AccentDim : Ui.Card); count();
                };
                list.Children.Add(en.Row);
            }
            search.TextChanged += delegate { string q = search.Text.Trim().ToLowerInvariant(); foreach (Entry e in all) e.Row.Visibility = q.Length == 0 || e.Name.ToLowerInvariant().Contains(q) ? Visibility.Visible : Visibility.Collapsed; };
            count();
            // 아이콘은 창이 뜬 뒤 천천히 채운다
            int k = 0; DispatcherTimer t = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(1) };
            t.Tick += delegate { for (int j = 0; j < 3 && k < all.Count; j++, k++) { Item pr = new Item { Kind = "app", Path = all[k].Path, Label = all[k].Name, Icon = d.st.AutoStyleNew ? "auto" : "orig" }; Faces.Prepare(pr); all[k].Img.Source = Faces.Make(pr, d.st); } if (k >= all.Count) t.Stop(); };
            w.Loaded += delegate { t.Start(); search.Focus(); }; w.Closed += delegate { t.Stop(); };
            w.Show(); return w;
        }
        static List<Entry> Scan(DockWindow d)
        {
            Dictionary<string, Entry> byName = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> dockPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase); HashSet<string> dockLabels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Item it in d.items) { dockPaths.Add(it.Path); if (it.ExePath != null) dockPaths.Add(it.ExePath); dockLabels.Add(it.Label); }
            string[] roots = { Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu), Environment.GetFolderPath(Environment.SpecialFolder.StartMenu) };
            string[] skip = { "uninstall", "제거", "readme", "help", "website", "license", "documentation", "release notes", "manual", "설명서", "홈페이지", "도움말" };
            foreach (string r in roots)
            {
                string pr = Path.Combine(r, "Programs"); if (!Directory.Exists(pr)) continue; IEnumerable<string> files;
                try { files = Directory.EnumerateFiles(pr, "*.lnk", SearchOption.AllDirectories).ToList(); } catch { continue; }
                foreach (string f in files)
                {
                    string n = Path.GetFileNameWithoutExtension(f), low = n.ToLowerInvariant(); bool bad = false; foreach (string s in skip) if (low.Contains(s)) bad = true; if (bad || byName.ContainsKey(n)) continue;
                    byName[n] = new Entry { Name = n, Path = f, InDock = dockPaths.Contains(f) || dockLabels.Contains(n) };
                }
            }
            return byName.Values.OrderBy(e => e.InDock).ThenBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }
    }

    // ───────────────────────── 폴더 스택 ─────────────────────────
    static class Stack
    {
        public static Window Build(Item folder, Point anchor, bool fromTop)
        {
            Window w = new Window { WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, Topmost = true, ShowInTaskbar = false, SizeToContent = SizeToContent.WidthAndHeight, ResizeMode = ResizeMode.NoResize, FontFamily = Ui.Font, Left = -9999, Top = -9999 };
            StackPanel root = new StackPanel();
            Grid head = new Grid { Margin = new Thickness(6, 0, 6, 10) }; head.Children.Add(Ui.T(folder.Label, 15, Ui.Text, true));
            Border open = Ui.Btn("탐색기에서 열기", 0xE8A7, 3, delegate { try { Process.Start("explorer.exe", "\"" + folder.Path + "\""); } catch { } w.Close(); }); open.HorizontalAlignment = HorizontalAlignment.Right; head.Children.Add(open);
            root.Children.Add(head);
            WrapPanel grid = new WrapPanel { Width = 5 * 100 };
            List<FileSystemInfo> entries = new List<FileSystemInfo>();
            try { DirectoryInfo di = new DirectoryInfo(folder.Path); foreach (FileSystemInfo fi in di.EnumerateFileSystemInfos()) if ((fi.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0) entries.Add(fi); } catch { }
            entries = entries.OrderByDescending(e => e.LastWriteTime).Take(30).ToList();
            if (entries.Count == 0) { TextBlock em = Ui.T("폴더가 비어 있어요", 13, Ui.Sub); em.Margin = new Thickness(6, 10, 6, 16); grid.Children.Add(em); }
            foreach (FileSystemInfo fi in entries)
            {
                string path = fi.FullName; StackPanel sp = new StackPanel { Width = 92 };
                Image im = new Image { Source = Native.LoadIcon(path, 96), Width = 52, Height = 52 }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); sp.Children.Add(im);
                TextBlock t = Ui.T(fi.Name, 11.5, Ui.Text); t.TextAlignment = TextAlignment.Center; t.HorizontalAlignment = HorizontalAlignment.Center; t.LineHeight = 15; t.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; t.MaxHeight = 30; t.TextTrimming = TextTrimming.CharacterEllipsis; t.Text = Path.GetFileNameWithoutExtension(fi.Name).Length > 0 && !(fi is DirectoryInfo) ? Path.GetFileNameWithoutExtension(fi.Name) : fi.Name; t.Margin = new Thickness(0, 5, 0, 0); sp.Children.Add(t);
                Border b = new Border { Child = sp, Padding = new Thickness(4, 8, 4, 8), CornerRadius = new CornerRadius(10), Margin = new Thickness(4), Background = Brushes.Transparent, Cursor = Cursors.Hand, ToolTip = fi.Name + "\n" + fi.LastWriteTime.ToString("yyyy-MM-dd HH:mm") };
                b.MouseEnter += delegate { b.Background = Ui.B(Color.FromArgb(40, 255, 255, 255)); }; b.MouseLeave += delegate { b.Background = Brushes.Transparent; };
                b.MouseLeftButtonUp += delegate { try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); } catch { } w.Close(); };
                grid.Children.Add(b);
            }
            ScrollViewer sv = new ScrollViewer { Content = grid, MaxHeight = 420, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }; root.Children.Add(sv);
            Border panel = new Border { Child = root, Background = Ui.B(Color.FromArgb(245, 24, 27, 35)), BorderBrush = Ui.B(Ui.Line), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), Padding = new Thickness(14, 14, 10, 12), Margin = new Thickness(16), Effect = new DropShadowEffect { BlurRadius = 24, ShadowDepth = 5, Opacity = 0.55 } };
            w.Content = panel;
            w.Loaded += delegate
            {
                double x = anchor.X - w.ActualWidth / 2, y = fromTop ? anchor.Y + 4 : anchor.Y - w.ActualHeight - 4;
                double vl = SystemParameters.VirtualScreenLeft, vt = SystemParameters.VirtualScreenTop; w.Left = Math.Max(vl, Math.Min(x, vl + SystemParameters.VirtualScreenWidth - w.ActualWidth)); w.Top = Math.Max(vt, y);
                panel.Opacity = 0; panel.RenderTransform = new TranslateTransform(0, fromTop ? -10 : 10);
                panel.BeginAnimation(UIElement.OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(1, TimeSpan.FromMilliseconds(160)));
                ((TranslateTransform)panel.RenderTransform).BeginAnimation(TranslateTransform.YProperty, new System.Windows.Media.Animation.DoubleAnimation(0, TimeSpan.FromMilliseconds(200)) { EasingFunction = new System.Windows.Media.Animation.CubicEase() });
            };
            w.Deactivated += delegate { try { w.Close(); } catch { } };
            w.KeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Escape) w.Close(); };
            return w;
        }
    }
}
