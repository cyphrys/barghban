using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BarghBan.Core;
namespace BarghBan;

public sealed class MainWindow : Window
{
    readonly App _app; State S => _app.State; readonly Clock _clock = new(50, Brushes.White); readonly DayLine _line = new(); readonly CheckBox _on; readonly Backdrop _back = new(); readonly Ring _ring = new() { Width = 300, Height = 300, FlowDirection = FlowDirection.LeftToRight };
    readonly TextBlock _say = Center(15), _span = Center(15), _none = Center(27, FontWeights.Bold), _facts = Center(14.5), _check = Ui.T("", 13.5, Ui.Quiet);
    readonly Grid _page = new(); readonly StackPanel _plan = new() { Margin = new(14, 14, 14, 0) }; string _tab = "list"; bool _adding; string _sig = "";
    readonly Dictionary<string, ScrollViewer> _ready = []; // pages already built and laid out, so changing tabs only shows another one
    static TextBlock Center(double size, FontWeight? w = null) { var t = Ui.T("", size, Brushes.White, w); t.TextAlignment = TextAlignment.Center; t.HorizontalAlignment = HorizontalAlignment.Center; return t; }

    public MainWindow(App app)
    {
        _app = app; Title = "برق‌بان"; Width = 1140; Height = 800; MinWidth = 940; MinHeight = 720; Background = Ui.Deep; FontFamily = Ui.Text; FlowDirection = FlowDirection.RightToLeft; WindowStartupLocation = WindowStartupLocation.CenterScreen; UseLayoutRounding = true;
        Icon = BitmapFrame.Create(new Uri("pack://application:,,,/app.ico"));
        System.Windows.Shell.WindowChrome.SetWindowChrome(this, new() { CaptionHeight = 72, ResizeBorderThickness = new(6), GlassFrameThickness = new(0, 0, 0, 1), CornerRadius = new(0), UseAeroCaptionButtons = false });
        T Live<T>(T e) where T : UIElement { System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(e, true); return e; }
        _on = Live(new CheckBox { Style = Ui.Style("Switch"), IsChecked = S.Enabled, Content = "برق‌بان فعال است" });
        _on.Click += (_, _) => { _app.SetEnabled(_on.IsChecked == true); Rebuild(); Refresh(DateTimeOffset.UtcNow); };
        var logo = new Image { Source = new BitmapImage(new Uri("pack://application:,,,/icon.png")), Width = 44, Height = 44, FlowDirection = FlowDirection.LeftToRight }; RenderOptions.SetBitmapScalingMode(logo, BitmapScalingMode.HighQuality);
        Button Key(string name, UIElement face, Action act, string? hover = null) { var k = Live(new Button { Style = Ui.Style("Chrome"), Content = face, ToolTip = name, VerticalAlignment = VerticalAlignment.Center }); if (hover is not null) k.Background = Ui.Hex(hover); k.Click += (_, _) => act(); System.Windows.Automation.AutomationProperties.SetName(k, name); return k; }
        static UIElement Mark(string d) => new System.Windows.Shapes.Path { Data = Geometry.Parse(d), Stroke = Brushes.White, StrokeThickness = 1.4, Width = 12, Height = 12, FlowDirection = FlowDirection.LeftToRight, SnapsToDevicePixels = true };
        var keys = Ui.Row(2, Key("کوچک کردن", Mark("M1,6 L11,6"), () => WindowState = WindowState.Minimized), Key("بزرگ کردن", Mark("M1.5,1.5 H10.5 V10.5 H1.5 Z"), () => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized), Key("بستن پنجره", Mark("M1.5,1.5 L10.5,10.5 M10.5,1.5 L1.5,10.5"), Close, "#C4162A"));
        var side = Ui.Row(14, _on, Key("برق‌بان در گیت‌هاب", Ui.GitHub(22, Brushes.White), () => Ui.Open(Ui.Project)), keys); DockPanel.SetDock(side, Dock.Right);
        var top = new DockPanel { LastChildFill = false, Height = 72, Margin = new(28, 0, 16, 0) }; top.Children.Add(Ui.Row(12, logo, Ui.T("برق‌بان", 25, Brushes.White, FontWeights.ExtraBold))); top.Children.Add(side);

        _clock.HorizontalAlignment = HorizontalAlignment.Center; _say.MaxWidth = 210; _none.MaxWidth = 210; _facts.LineHeight = 25; _facts.Margin = new(0, 6, 0, 0); _say.Foreground = _span.Foreground = Ui.Hex("#E3F5EE");
        var dial = new Grid(); dial.Children.Add(_ring); var inside = Ui.Col(2, _say, _clock, _none, _span); inside.VerticalAlignment = VerticalAlignment.Center; dial.Children.Add(inside);
        _again = Ui.B("بررسی دوباره", "Plain", () => { if (S.ChatUid == "") Connect(); else _app.CheckSoon(); Refresh(DateTimeOffset.UtcNow); }); _again.HorizontalAlignment = HorizontalAlignment.Stretch;
        _check.TextAlignment = TextAlignment.Center; _check.HorizontalAlignment = HorizontalAlignment.Center; _check.LineHeight = 22;
        var foot = Ui.Col(12, _check, _again); DockPanel.SetDock(foot, Dock.Bottom); DockPanel.SetDock(dial, Dock.Top); var stack = new DockPanel(); stack.Children.Add(foot); stack.Children.Add(dial); var below = Ui.Col(0, _facts, _plan); below.VerticalAlignment = VerticalAlignment.Top; stack.Children.Add(below);
        var hero = Ui.Card(stack, new(20, 18, 20, 20), 30); hero.Margin = new(28, 0, 0, 28);

        var tabs = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var (k, t) in new[] { ("list", "خاموشی‌ها"), ("set", "تنظیمات"), ("log", "گزارش کارها") })
        { var x = new RadioButton { Content = t, Style = Ui.Style("Tab"), IsChecked = k == _tab, GroupName = "tabs" }; x.Checked += (_, _) => { if (_tab != k) Tab(k); }; _tabs[k] = x; tabs.Children.Add(x); }
        var bar = Ui.Card(tabs, new(4), 22); bar.HorizontalAlignment = HorizontalAlignment.Left; bar.Margin = new(4, 0, 0, 14); DockPanel.SetDock(bar, Dock.Top);
        var pages = new DockPanel { Margin = new(20, 0, 8, 0) }; pages.Children.Add(bar); pages.Children.Add(_page);
        var body = new Grid(); body.ColumnDefinitions.Add(new() { Width = new(392) }); body.ColumnDefinitions.Add(new()); Grid.SetColumn(pages, 1); body.Children.Add(hero); body.Children.Add(pages);
        var room = new DockPanel(); DockPanel.SetDock(top, Dock.Top); room.Children.Add(top); room.Children.Add(body); var root = new Grid(); root.Children.Add(_back); root.Children.Add(room); Content = root;
        StateChanged += (_, _) => room.Margin = WindowState == WindowState.Maximized ? new(7) : new(0); // Windows draws a maximised window a little past the screen edge
        SourceInitialized += (_, _) => { var round = 2; DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, 33, ref round, 4); };
        Rebuild(); Refresh(DateTimeOffset.UtcNow);
    }
    readonly Button _again; readonly Dictionary<string, RadioButton> _tabs = [];
    [DllImport("dwmapi")] static extern int DwmSetWindowAttribute(nint h, int a, ref int v, int size);

    public void Tab(string k) { _tab = k; if (k == "log") DropPage(k); _tabs[k].IsChecked = true; ShowPage(); Refresh(DateTimeOffset.UtcNow); }
    static void Say(TextBlock t, string s) { if (t.Text != s) t.Text = s; }
    public void Refresh(DateTimeOffset now)
    {
        var d = _app.Now; var o = d.Outage; var red = d.Phase is Phase.Warning or Phase.Closing or Phase.Forcing; var p = S.Plan;
        _back.Alarm = red; _clock.Visibility = _span.Visibility = o is null ? Visibility.Collapsed : Visibility.Visible; _none.Visibility = o is null ? Visibility.Visible : Visibility.Collapsed;
        _on.IsChecked = S.Enabled; _on.Content = S.Enabled ? "برق‌بان فعال است" : "برق‌بان غیرفعال است";
        var today = o is not null && IranTime.PersianDate(o.Start) == IranTime.PersianDate(now);
        Say(_say, d.Phase switch { Phase.Off => "بررسی و هشدارها متوقف است", Phase.Clear => "در برنامهٔ شما", Phase.Outage => "برق قطع است؛ تا پایان", Phase.Closing => "برنامه‌ها بسته می‌شوند", Phase.Forcing => "رایانه خاموش می‌شود", _ => today ? "تا قطع برق امروز" : $"تا قطع برق {IranTime.LongDate(o!.Start)}" });
        Say(_none, d.Phase == Phase.Off ? "غیرفعال" : "خاموشی ثبت نشده"); if (o is not null) { _clock.Set(d.Left); Say(_span, $"از {IranTime.LocalClock(o.Start)} تا {IranTime.LocalClock(o.End)}"); }
        _ring.Set(o is null ? 0 : d.Phase == Phase.Outage ? d.Left / (o.End - o.Start) : red ? d.Left.TotalMinutes / p.WarnMinutes : d.Left.TotalHours / 12, red);
        Say(_facts, d.Phase switch
        {
            Phase.Off => "برای شروع دوباره، کلید بالای صفحه را روشن کنید.",
            Phase.Clear => S.ChatUid == "" ? "سه قدم راه‌اندازی را در همین صفحه انجام دهید." : "با رسیدن پیام تازه در بله، شمارش معکوس همین‌جا شروع می‌شود.",
            _ => (IranTime.SameClock(o!.Start) ? "" : $"به وقت ایران {IranTime.Clock(o.Start)} تا {IranTime.Clock(o.End)}\n")
                + (d.Phase == Phase.Outage || (p.AutoShutdown && !o.KeepOn) ? "" : "رایانه خودکار خاموش نمی‌شود")
        });
        _facts.Text = _facts.Text.TrimEnd('\n'); _facts.Visibility = _facts.Text == "" ? Visibility.Collapsed : Visibility.Visible;
        var steps = StepList(o, now); var plan = string.Join("|", steps) + red; if (plan != _planSig) { _planSig = plan; _plan.Children.Clear(); if (steps.Count > 0) _plan.Children.Add(Ui.Steps(steps, red ? Brushes.White : Ui.Green, red)); }
        var sig = string.Join("|", S.Outages.Select(x => x.Id + x.Skipped + x.KeepOn + (x.End < now))) + S.Log.Count * (_tab == "log" ? 1 : 0) + _app.Testing; if (sig != _sig && !_adding) { _sig = sig; Rebuild(); }
        if (_tab == "list") { var minute = now.ToUnixTimeSeconds() / 20; if (minute != _drawn || _line.Dim == S.Enabled) { _drawn = minute; _line.Outages = S.Outages; _line.Now = now; _line.Dim = !S.Enabled; _line.InvalidateVisual(); } }
        _check.Foreground = _app.CheckBad && S.ChatUid != "" ? Ui.Warm : Ui.Quiet;
        Say(_check, _app.Checking ? "در حال خواندن پیام‌های ربات برق…" : _app.CheckText + (S.LastOk is { } l ? $"\nآخرین بررسی موفق {(l >= IranTime.DayStart(now) ? "امروز" : IranTime.LongDate(l))} ساعت {IranTime.LocalClock(l)}" : ""));
        _again.Visibility = S.ChatUid == "" && S.NameEnding == "" ? Visibility.Collapsed : Visibility.Visible; // the setup steps come first
        _again.Content = S.ChatUid == "" ? "اتصال به بله" : "بررسی دوباره"; _again.IsEnabled = !_app.Checking && (S.Enabled || S.ChatUid == "");
    }
    long _drawn; string _planSig = "";
    /// Something changed: throw the kept pages away and build only the one on screen.
    public void Rebuild() { _at.Clear(); foreach (var (k, v) in _ready) _at[k] = v.VerticalOffset; _ready.Clear(); _page.Children.Clear(); _drawn = 0; ShowPage(); }
    readonly Dictionary<string, double> _at = []; // where the user had scrolled to
    void DropPage(string k) { if (_ready.Remove(k, out var page)) _page.Children.Remove(page); }
    void ShowPage()
    {
        if (!_ready.TryGetValue(_tab, out var page)) { var c = (FrameworkElement)(_tab switch { "set" => Settings(), "log" => Log(), _ => List() }); c.VerticalAlignment = VerticalAlignment.Top; c.Margin = new(4, 0, 16, 24); _ready[_tab] = page = new ScrollViewer { Content = c, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }; if (_at.Remove(_tab, out var y)) page.ScrollToVerticalOffset(y); _page.Children.Add(page); }
        foreach (UIElement x in _page.Children) x.Visibility = x == page ? Visibility.Visible : Visibility.Hidden;
    }

    /// What will happen before this outage, with the user's own times.
    List<(string Name, string Time, bool Done)> StepList(Outage? o, DateTimeOffset now)
    {
        var l = new List<(string, string, bool)>(); if (o is null) return l; var p = S.Plan;
        void Add(string n, int before) { var t = o.Start.AddMinutes(-before); l.Add((n, IranTime.LocalClock(t), now >= t)); }
        Add("شروع هشدارها", p.WarnMinutes); if (p.AutoShutdown && !o.KeepOn) { Add("بستن برنامه‌ها", p.CloseMinutes); Add("خاموش شدن رایانه", p.ForceMinutes); } Add("قطع برق", 0); return l;
    }
    void Connect() { if (S.NameEnding == "") { _needName = true; Tab("list"); } else _app.ConnectBale(); }
    bool _needName;
    bool SetName(string typed) { var n = typed.Replace("*", "").Trim(); if (n.Length < 2) return false; if (n != S.NameEnding) { S.NameEnding = n; _app.Store.Save(); } _needName = false; return true; }
    static FrameworkElement Gap(FrameworkElement e, double top = 0, double bottom = 14) { e.Margin = new(0, top, 0, bottom); return e; }
    /// A titled card whose rows are separated by thin lines.
    static Border Group(string title, IEnumerable<UIElement> rows)
    {
        var c = new StackPanel(); if (title != "") c.Children.Add(Gap(Ui.T(title, 17, Ui.Ink, FontWeights.Bold), 0, 4)); var first = true;
        foreach (var x in rows) { if (x is Border b && first) b.BorderThickness = new(0); first = false; c.Children.Add(x); }
        return (Border)Gap(Ui.Card(c, new(24, 18, 24, 10)));
    }

    /// First run: three steps in order. The next one is open, finished ones are ticked.
    UIElement Setup()
    {
        var p = new StackPanel(); var named = S.NameEnding != "";
        void Step(string n, bool done, bool open, string title, string sub, UIElement? act)
        {
            var dot = new Border { Width = 30, Height = 30, CornerRadius = new(15), Background = done || open ? Ui.Accent : Brushes.Transparent, BorderBrush = Ui.Hex("#99FFFFFF"), BorderThickness = new(done || open ? 0 : 1.5), VerticalAlignment = VerticalAlignment.Top, Child = new TextBlock { Text = done ? "✓" : n, FontSize = 15, FontWeight = FontWeights.Bold, Foreground = done || open ? Ui.Dark : Ui.Quiet, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
            var body = Ui.Col(3, Ui.T(title, 17, Ui.Ink, FontWeights.Bold), Ui.T(sub, 14, Ui.Quiet)); if (act is FrameworkElement f && open) { f.Margin = new(0, 10, 0, 0); f.HorizontalAlignment = HorizontalAlignment.Left; body.Children.Add(f); }
            var d = new DockPanel { Margin = new(0, 0, 0, 20) }; body.Margin = new(16, 2, 0, 0); DockPanel.SetDock(dot, Dock.Left); d.Children.Add(dot); d.Children.Add(body); p.Children.Add(d);
        }
        var box = new TextBox { Text = S.NameEnding, Width = 200 }; System.Windows.Automation.AutomationProperties.SetName(box, "پایان نام مشترک"); var err = Ui.T(_needName ? "اول این حروف را بنویسید تا فقط پیام‌های شما خوانده شود." : "", 14, Ui.Bad, FontWeights.Medium);
        var save = Ui.B("ذخیره", "Primary", () => { if (SetName(box.Text)) Rebuild(); else err.Text = "دست‌کم دو حرف آخر نام را بنویسید."; });
        Step("۱", named, !named, "نام مشترک", named ? $"فقط پیام‌هایی خوانده می‌شود که نام مشترکشان به «{S.NameEnding}» ختم شود. در تنظیمات عوض می‌شود." : "ربات نام شما را نیمه‌پنهان می‌نویسد، مثل «****مونه». فقط حروف بعد از ستاره‌ها را بنویسید.", Ui.Col(6, Ui.Row(10, box, save), err));
        Step("۲", false, named, "اتصال به بله", "در پنجرهٔ برق‌بان وارد بله شوید و گفت‌وگوی ربات برق را باز کنید. ورود شما فقط روی همین رایانه می‌ماند.", Ui.B("اتصال به بله", "Primary", _app.ConnectBale));
        Step("۳", false, false, "آزمایش هشدار", "بعد از اتصال، در تنظیمات همهٔ مراحل را در کمتر از یک دقیقه ببینید.", null);
        return Gap(Ui.Card(p, new(26, 24, 26, 6)));
    }

    static Border Item(UIElement main, UIElement? side)
    {
        var d = new DockPanel(); if (side is FrameworkElement f) { DockPanel.SetDock(f, Dock.Right); f.VerticalAlignment = VerticalAlignment.Center; d.Children.Add(f); } d.Children.Add(main);
        return new Border { BorderBrush = Ui.Line, BorderThickness = new(0, 1, 0, 0), Padding = new(0, 13, 0, 13), Child = d };
    }
    UIElement List()
    {
        var p = new StackPanel(); var now = DateTimeOffset.UtcNow; var next = S.Outages.Where(o => o.End > now).ToList(); var past = S.Outages.Where(o => o.End <= now).Reverse().Take(30).ToList();
        if (S.ChatUid == "" && !_adding) p.Children.Add(Setup());
        if (S.ChatUid != "" && !_adding) { (_line.Parent as Panel)?.Children.Remove(_line); p.Children.Add(Gap(Ui.Card(Ui.Col(14, Ui.T("امروز، ساعت به ساعت", 17, Ui.Ink, FontWeights.Bold), _line), new(24, 20, 24, 14)))); }
        if (_adding) p.Children.Add(AddForm());
        var add = Ui.B("افزودن خاموشی دستی", "Plain", () => { _adding = true; Rebuild(); }); add.IsEnabled = !_adding; var rows = new List<UIElement>();
        if (next.Count == 0) rows.Add(Item(Ui.T("خاموشی پیش رو ندارید. می‌توانید چند خاموشی برای یک روز اضافه کنید.", 15, Ui.Quiet), null));
        foreach (var o in next)
        {
            var src = o.Source == OutageSource.Bale ? "از پیام بله" : "دستی"; if (o.Reason != "") src += $"، {o.Reason}";
            var text = Ui.Col(2, Ui.T($"{IranTime.LongDate(o.Start)}، {IranTime.LocalClock(o.Start)} تا {IranTime.LocalClock(o.End)}", 16.5, o.Skipped ? Ui.Quiet : Ui.Ink, FontWeights.Bold), Ui.T((IranTime.SameClock(o.Start) ? "" : $"به وقت ایران {IranTime.Clock(o.Start)} تا {IranTime.Clock(o.End)}. ") + src, 14, Ui.Quiet));
            var keep = new CheckBox { Style = Ui.Style("Switch"), Content = "خاموش شود", ToolTip = "رایانه پیش از این قطع برق خودکار خاموش شود", IsChecked = !o.KeepOn && !o.Skipped && S.Plan.AutoShutdown, IsEnabled = !o.Skipped && S.Plan.AutoShutdown, Foreground = Ui.Ink }; keep.Click += (_, _) => _app.Change(o, x => x with { KeepOn = !x.KeepOn });
            var act = o.Source == OutageSource.Manual ? Ui.B("حذف", "Plain", () => _app.Change(o, _ => null)) : Ui.B(o.Skipped ? "دوباره دنبال کن" : "نادیده بگیر", "Plain", () => _app.Change(o, x => x with { Skipped = !x.Skipped }));
            rows.Add(Item(text, Ui.Row(18, keep, act)));
        }
        var coming = Group("", rows); var head = new DockPanel(); DockPanel.SetDock(add, Dock.Right); head.Children.Add(add); head.Children.Add(Ui.T("پیش رو", 17, Ui.Ink, FontWeights.Bold)); ((StackPanel)coming.Child).Children.Insert(0, head); p.Children.Add(coming);
        p.Children.Add(Gap((FrameworkElement)Ui.Sponsors()));
        if (past.Count > 0)
        {
            var month = past.Where(o => IranTime.PersianDate(o.Start).M == IranTime.PersianDate(now).M && !o.Skipped).Aggregate(TimeSpan.Zero, (a, o) => a + (o.End - o.Start));
            p.Children.Add(Group("گذشته" + (month > TimeSpan.Zero ? $"، این ماه {Ui.Span(month)}" : ""), past.Select(o => Item(Ui.T($"{IranTime.LongDate(o.Start)}، {IranTime.LocalClock(o.Start)} تا {IranTime.LocalClock(o.End)}" + (o.Skipped ? " (نادیده گرفته شد)" : ""), 15, Ui.Quiet), null))));
        }
        return p;
    }
    UIElement AddForm()
    {
        var (y, m, d) = IranTime.PersianDate(DateTimeOffset.UtcNow); var msg = Ui.T("", 14, Ui.Bad, FontWeights.Medium);
        TextBox Box(string v, double w, string name) { var t = new TextBox { Text = Fa.Digits(v), Width = w, FlowDirection = FlowDirection.LeftToRight, TextAlignment = TextAlignment.Center }; System.Windows.Automation.AutomationProperties.SetName(t, name); return t; }
        var date = Box($"{y}/{m:00}/{d:00}", 130, "تاریخ"); var a = Box("15:00", 84, "شروع"); var b = Box("17:00", 84, "پایان");
        var paste = new TextBox { AcceptsReturn = true, Height = 84, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }; System.Windows.Automation.AutomationProperties.SetName(paste, "متن پیام");
        void Save()
        {
            List<Outage> got;
            if (paste.Text.Trim() != "" && S.NameEnding == "") { msg.Text = "اول حروف آخر نام مشترک را در تنظیمات بنویسید."; return; }
            if (paste.Text.Trim() != "") { got = MessageParser.Parse(paste.Text, S.NameEnding); if (got.Count == 0) { msg.Text = $"در این متن، پیام خاموشی با نام مشترکی که به «{S.NameEnding}» ختم شود پیدا نشد."; return; } }
            else { got = MessageParser.Parse($"مشترک محترم: دستی\nتاریخ احتمالی قطع برق: {date.Text}\nساعت شروع قطع برق: {a.Text}\nساعت پایان قطع برق: {b.Text}", "دستی"); if (got.Count == 0) { msg.Text = "تاریخ را مثل ۱۴۰۵/۱۰/۰۶ و ساعت را مثل ۱۵:۰۰ بنویسید."; return; } }
            if (got.All(o => o.End <= DateTimeOffset.UtcNow)) { msg.Text = "این خاموشی گذشته است؛ تاریخ و ساعت را بررسی کنید."; return; }
            _adding = false; _app.AddManual(got.Select(o => o with { Source = OutageSource.Manual, Subscriber = "" }));
        }
        var form = Ui.Col(12, Ui.T("ساعت‌ها را به وقت ایران بنویسید", 16, Ui.Ink, FontWeights.Bold), Ui.Row(10, Ui.T("تاریخ"), date, Ui.T("از"), a, Ui.T("تا"), b), Ui.T("یا متن کامل پیام ربات را اینجا بچسبانید"), paste, msg, Ui.Row(10, Ui.B("افزودن خاموشی", "Primary", Save), Ui.B("انصراف", "Plain", () => { _adding = false; Rebuild(); })));
        return Gap(Ui.Card(form));
    }
    UIElement Settings()
    {
        // Every change updates the values on the page itself; nothing is rebuilt.
        var p = new StackPanel(); var rows = new List<UIElement>(); Action sync = () => { };
        void Save() { S.Plan = S.Plan.Safe(); _app.Store.Save(); DropPage("list"); _planSig = ""; sync(); Refresh(DateTimeOffset.UtcNow); }
        CheckBox Sw(Func<bool> get, Action<bool> set, string name) { var c = new CheckBox { Style = Ui.Style("Switch"), IsChecked = get() }; System.Windows.Automation.AutomationProperties.SetName(c, name); c.Click += (_, _) => { set(c.IsChecked == true); Save(); }; sync += () => c.IsChecked = get(); return c; }
        TextBlock Add(string t, string sub, UIElement side) { var s = Ui.T(sub, 13.5, Ui.Quiet); if (side is FrameworkElement f) f.Margin = new(18, 0, 0, 0); rows.Add(Item(Ui.Col(2, Ui.T(t, 16, Ui.Ink, FontWeights.Medium), s), side)); return s; }
        void Close(string title) { p.Children.Add(Group(title, rows)); rows = []; }
        UIElement Step(Func<Plan, int> get, Func<Plan, int> min, Func<Plan, int> max, Func<Plan, int, Plan> set)
        {
            var t = Ui.T("", 16, Ui.Ink, FontWeights.Bold); t.Width = 84; t.TextAlignment = TextAlignment.Center;
            Button K(string s, int by, string name) { var b = Ui.B(s, "Plain", () => { S.Plan = set(S.Plan, get(S.Plan) + by); Save(); }); b.Width = 42; b.Padding = new(0, 5, 0, 5); b.FontSize = 18; System.Windows.Automation.AutomationProperties.SetName(b, name); return b; }
            Button less = K("−", -1, "کمتر"), more = K("+", 1, "بیشتر"); void Now() { var v = get(S.Plan); t.Text = $"{Fa.Digits(v)} دقیقه"; less.IsEnabled = v > min(S.Plan); more.IsEnabled = v < max(S.Plan); } Now(); sync += Now; return Ui.Row(4, less, t, more);
        }
        Add("خاموش کردن خودکار رایانه", "اگر خودتان خاموش نکنید، برق‌بان به روش عادی ویندوز خاموشش می‌کند.", Sw(() => S.Plan.AutoShutdown, v => S.Plan = S.Plan with { AutoShutdown = v }, "خاموش کردن خودکار"));
        Add("شروع هشدارها", "از این زمان، هر دقیقه یک هشدار قرمز می‌آید.", Step(x => x.WarnMinutes, x => x.CloseMinutes, _ => 60, (x, v) => x with { WarnMinutes = v }));
        Add("بستن برنامه‌ها", "از برنامه‌ها خواسته می‌شود بسته شوند و هنوز وقت ذخیره دارید. Glasschat اگر باز باشد کامل بسته می‌شود.", Step(x => x.CloseMinutes, x => x.ForceMinutes + 1, x => Math.Min(30, x.WarnMinutes), (x, v) => x with { CloseMinutes = v }));
        Add("خاموش شدن رایانه", "در این زمان خاموش شدن شروع می‌شود، حتی اگر برنامه‌ای باز مانده باشد؛ کار ذخیره‌نشدهٔ آن از دست می‌رود.", Step(x => x.ForceMinutes, _ => 1, x => x.CloseMinutes - 1, (x, v) => x with { ForceMinutes = v }));
        Close("پیش از قطع برق");
        Add("صدای هشدار", "همراه هر هشدار پخش می‌شود.", Sw(() => S.Sound, v => S.Sound = v, "صدا"));
        Add("شروع همراه ویندوز", "با روشن شدن رایانه، بی‌صدا اجرا می‌شود و بله را بررسی می‌کند.", Sw(() => S.StartWithWindows, v => { S.StartWithWindows = v; _app.ApplyAutostart(); }, "شروع با ویندوز"));
        var test = Ui.B(_app.Testing ? "در حال آزمایش" : "شروع آزمایش", "Plain", () => { _app.RunTest(); Rebuild(); }); test.IsEnabled = !_app.Testing;
        Add("آزمایش هشدار", "همهٔ مراحل را در کمتر از یک دقیقه نشان می‌دهد. رایانه خاموش نمی‌شود و برنامه‌ای بسته نمی‌شود.", test);
        Close("این رایانه");
        var name = new TextBox { Text = S.NameEnding, Width = 140 }; System.Windows.Automation.AutomationProperties.SetName(name, "پایان نام مشترک"); name.LostFocus += (_, _) => { if (!SetName(name.Text)) name.Text = S.NameEnding; };
        Add("نام مشترک به این ختم شود", "فقط پیام‌هایی پذیرفته می‌شوند که سطر «مشترک محترم» آن‌ها به این حروف ختم شود.", name);
        if (S.ChatUid != "") Add("نشست بله", "ورود شما به بله فقط روی همین رایانه نگه داشته می‌شود.", Ui.Row(10, Ui.B("باز کردن بله", "Plain", _app.ConnectBale), Ui.B("خروج و پاک کردن", "Plain", () => { if (MessageBox.Show(this, "نشست بله از برق‌بان پاک شود؟ برای بررسی خودکار باید دوباره وارد شوید.", "برق‌بان", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No, MessageBoxOptions.RightAlign | MessageBoxOptions.RtlReading) == MessageBoxResult.Yes) { _app.DisconnectBale(); Rebuild(); } })));
        Close("پیام‌های بله");
        var face = new System.Windows.Shapes.Ellipse { Width = 52, Height = 52, FlowDirection = FlowDirection.LeftToRight, Fill = new ImageBrush(new BitmapImage(new Uri("pack://application:,,,/cyphrys.png"))) }; RenderOptions.SetBitmapScalingMode(face, BitmapScalingMode.HighQuality);
        var who = Ui.Row(16, face, Ui.Col(2, Ui.T("ساختهٔ Cyphrys", 17, Ui.Ink, FontWeights.Bold), Ui.T("نسخهٔ " + Fa.Digits(typeof(App).Assembly.GetName().Version!.ToString(3)) + "، رایگان و متن‌باز", 14, Ui.Quiet)));
        Button Link(string t, string url) { var l = new Button { Style = Ui.Style("Plain"), Content = Ui.Row(9, Ui.GitHub(18, Ui.Ink), Ui.T(t, 14, Ui.Ink, FontWeights.Medium)) }; l.Click += (_, _) => Ui.Open(url); System.Windows.Automation.AutomationProperties.SetName(l, t); return l; }
        rows.Add(Item(who, Ui.Row(10, Link("صفحهٔ سازنده", Ui.Developer), Link("کد برنامه", Ui.Project)))); Close("دربارهٔ برق‌بان"); p.Children.Add(Gap((FrameworkElement)Ui.Sponsors()));
        return p;
    }
    UIElement Log()
    {
        if (S.Log.Count == 0) return Gap(Ui.Card(Ui.T("هنوز کاری انجام نشده است.", 15, Ui.Quiet)));
        return Group("", S.Log.Take(100).Select(l => Item(Ui.T(l.Text, 14.5), Ui.T($"{IranTime.LongDate(l.At)}، {IranTime.LocalClock(l.At)}", 13, Ui.Quiet))));
    }
}
