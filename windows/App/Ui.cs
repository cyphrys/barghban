using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BarghBan.Core;
namespace BarghBan;

public static class Ui
{
    static T Get<T>(string k) => (T)Application.Current.Resources[k];
    public static Brush Deep => Get<Brush>("Deep"); public static Brush Green => Get<Brush>("Green"); public static Brush Ink => Get<Brush>("Ink"); public static Brush Quiet => Get<Brush>("Quiet"); public static Brush Line => Get<Brush>("Line");
    public static Brush Bad => Get<Brush>("Bad"); public static Brush Warm => Get<Brush>("Warm"); public static Brush Dark => Get<Brush>("Dark"); public static Brush Accent => Get<Brush>("Accent"); public static Brush Glass => Get<Brush>("Glass"); public static Brush Rim => Get<Brush>("Rim");
    public static FontFamily Text => Get<FontFamily>("Text");
    /// A sheet of glass: light fill, brighter upper edge.
    public static Border Card(UIElement child, Thickness? pad = null, double radius = 24) => new() { Background = Glass, BorderBrush = Rim, BorderThickness = new(1), CornerRadius = new(radius), Padding = pad ?? new(24, 20, 24, 20), Child = child };
    public static Style Style(string k) => Get<Style>(k);
    public static Brush Hex(string s) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(s)); b.Freeze(); return b; }
    public static TextBlock T(string s, double size = 15, Brush? c = null, FontWeight? w = null) => new() { Text = s, FontSize = size, Foreground = c ?? Ink, FontWeight = w ?? FontWeights.Normal, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    public static Button B(string s, string style, Action click) { var b = new Button { Content = s, Style = Style(style) }; b.Click += (_, _) => click(); return b; }
    static readonly Geometry Mark = Geometry.Parse("M8 0C3.58 0 0 3.58 0 8c0 3.54 2.29 6.53 5.47 7.59.4.07.55-.17.55-.38 0-.19-.01-.82-.01-1.49-2.01.37-2.53-.49-2.69-.94-.09-.23-.48-.94-.82-1.13-.28-.15-.68-.52-.01-.53.63-.01 1.08.58 1.23.82.72 1.21 1.87.87 2.33.66.07-.52.28-.87.51-1.07-1.78-.2-3.64-.89-3.64-3.95 0-.87.31-1.59.82-2.15-.08-.2-.36-1.02.08-2.12 0 0 .67-.21 2.2.82.64-.18 1.32-.27 2-.27.68 0 1.36.09 2 .27 1.53-1.04 2.2-.82 2.2-.82.44 1.1.16 1.92.08 2.12.51.56.82 1.27.82 2.15 0 3.07-1.87 3.75-3.65 3.95.29.25.54.73.54 1.48 0 1.07-.01 1.93-.01 2.2 0 .21.15.46.55.38A8.013 8.013 0 0 0 16 8c0-4.42-3.58-8-8-8z");
    /// GitHub's own mark, never mirrored by the right-to-left layout.
    public static UIElement GitHub(double size, Brush c) => new System.Windows.Shapes.Path { Data = Mark, Fill = c, Stretch = Stretch.Uniform, Width = size, Height = size, FlowDirection = FlowDirection.LeftToRight, VerticalAlignment = VerticalAlignment.Center };
    public const string Developer = "https://github.com/cyphrys", Project = Developer + "/barghban", Visu = "https://t.me/VISUWEB", GamingHub = "https://t.me/pcgaminghub";
    static readonly Geometry Eagle = Geometry.Parse("M458.38 -536.03C470.35 -533.63 481.72 -534.12 493.16 -537.11C491.47 -537.54 489.8 -538.12 488.08 -538.39C468.96 -541.41 452.11 -550.03 435.69 -559.67C433.91 -560.71 432.35 -562.26 430.99 -563.83C411.75 -585.98 398.54 -611.54 387.66 -639.89C397.83 -633.85 406.78 -628.13 416.1 -623.11C425.29 -618.16 434.85 -613.92 444.25 -609.37C444.56 -609.85 444.87 -610.33 445.18 -610.81C443.56 -612.13 441.97 -613.51 440.3 -614.77C418.67 -631.04 399.91 -650.15 383.63 -671.74C379.74 -676.9 377.45 -682.31 377.23 -689.07C376.16 -722.29 377.03 -755.44 379.71 -789.71C381.06 -788.15 382.02 -787.45 382.41 -786.52C401.16 -742.68 428.21 -704.19 459.38 -668.52C475.31 -650.27 492.28 -632.93 508.91 -615.29C520.7 -602.79 531.41 -589.46 540.08 -574.6C546.23 -564.04 551.23 -553.08 547.41 -540.32C555.81 -539.93 557.72 -541.81 564.9 -557.13C574.3 -561.55 577.12 -570.45 577.2 -579.9C577.29 -590.65 575.82 -601.41 574.98 -612.17C574.82 -614.25 574.48 -616.32 574.19 -618.72C625.57 -667.79 670.32 -721.86 700.36 -787.65C700.77 -783.94 701.45 -780.22 701.53 -776.5C702.14 -748.05 702.57 -719.6 703.2 -691.16C703.39 -682.86 700.72 -675.88 695.63 -669.35C678.67 -647.63 659.67 -628.03 637.24 -611.89C636.07 -611.06 634.93 -610.18 634.09 -608.81C654.67 -616.05 673.56 -626.48 692.64 -639.58C687.24 -624.07 680.7 -610.69 673.5 -597.6C672.62 -595.99 671.53 -594.48 670.72 -592.83C653.65 -558.12 623.73 -542.55 587.32 -536.68C591.38 -534.04 592.65 -533.69 603.81 -533.69C609.79 -533.69 615.77 -534.18 621.79 -534.45C607.67 -510 566.1 -470.37 540.99 -455.69C517.26 -468.39 471.24 -511.9 458.38 -536.03M563.21 -591.19C561.23 -588.7 559.21 -586.3 558.53 -583.13C557.86 -580.03 559.14 -578.37 562.66 -578.18C562.84 -582.57 563.03 -586.88 563.21 -591.19M562.66 -578.18C562.84 -582.57 563.03 -586.88 563.21 -591.18C561.23 -588.7 559.21 -586.3 558.53 -583.13C557.86 -580.03 559.14 -578.37 562.66 -578.18");
    static StackPanel Mid(params UIElement[] k) { var c = Col(0, k); c.VerticalAlignment = VerticalAlignment.Center; return c; }
    static BitmapImage? _hub;
    /// The two supporters, each opening its own Telegram channel.
    public static UIElement Sponsors()
    {
        if (_hub is null) { _hub = new BitmapImage(new Uri("pack://application:,,,/pcgaminghub.png")); _hub.Freeze(); }
        var hub = new Image { Source = _hub, Height = 60, FlowDirection = FlowDirection.LeftToRight }; RenderOptions.SetBitmapScalingMode(hub, BitmapScalingMode.HighQuality);
        var visu = new System.Windows.Shapes.Path { Data = Eagle, Fill = Brushes.White, Stretch = Stretch.Uniform, Height = 50, Width = 50, FlowDirection = FlowDirection.LeftToRight };
        Button Tile(FrameworkElement logo, string name, string at, string url)
        {
            logo.VerticalAlignment = VerticalAlignment.Center; var b = new Button { Style = Style("Tile"), HorizontalContentAlignment = HorizontalAlignment.Left, Content = Row(16, new Border { Width = 66, Height = 60, Child = logo }, Mid(T(name, 16, Ink, FontWeights.Bold), new TextBlock { Text = at, FontSize = 13, Foreground = Quiet, FlowDirection = FlowDirection.LeftToRight, HorizontalAlignment = HorizontalAlignment.Left })), ToolTip = "باز کردن کانال تلگرام" };
            b.Click += (_, _) => Open(url); System.Windows.Automation.AutomationProperties.SetName(b, $"{name}، کانال تلگرام"); return b;
        }
        var g = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2 }; var one = Tile(visu, "VISU", "@VISUWEB", Visu); var two = Tile(hub, "PC Gaming Hub", "@pcgaminghub", GamingHub); one.Margin = new(0, 0, 6, 0); two.Margin = new(6, 0, 0, 0); g.Children.Add(one); g.Children.Add(two);
        return Card(Col(14, T("حامیان", 17, Ink, FontWeights.Bold), g));
    }
    /// Opens one of the fixed addresses above in the user's own browser, only on a click.
    public static void Open(string url) { try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true })?.Dispose(); } catch (System.ComponentModel.Win32Exception) { } }
    /// Steps in order down a line: done ones are ticked, the next one is ringed.
    public static UIElement Steps(IReadOnlyList<(string Name, string Time, bool Done)> steps, Brush done, bool red = false)
    {
        var g = new Grid(); var next = steps.ToList().FindIndex(s => !s.Done); g.ColumnDefinitions.Add(new() { Width = new(20) }); g.ColumnDefinitions.Add(new()); g.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        for (var i = 0; i < steps.Count; i++)
        {
            g.RowDefinitions.Add(new() { Height = new(31) }); void Put(FrameworkElement e, int col) { Grid.SetRow(e, i); Grid.SetColumn(e, col); g.Children.Add(e); }
            if (i < steps.Count - 1) { var bar = new System.Windows.Shapes.Rectangle { Width = 2, Height = 31, Margin = new(0, 15, 0, -15), Fill = steps[i + 1].Done ? done : Hex("#40FFFFFF"), HorizontalAlignment = HorizontalAlignment.Center }; Put(bar, 0); }
        }
        for (var i = 0; i < steps.Count; i++)
        {
            var s = steps[i]; void Put(FrameworkElement e, int col) { Grid.SetRow(e, i); Grid.SetColumn(e, col); g.Children.Add(e); }
            var tick = new System.Windows.Shapes.Path { Data = Geometry.Parse("M0,3 L2.8,6 L8,0.5"), Stroke = red ? Hex("#8E0C1C") : Dark, StrokeThickness = 2, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FlowDirection = FlowDirection.LeftToRight };
            Put(new Border { Width = 18, Height = 18, CornerRadius = new(9), Background = s.Done ? done : Hex(red ? "#6B2A35" : "#1E5A4C"), BorderBrush = s.Done || i == next ? done : Hex("#A6FFFFFF"), BorderThickness = new(i == next ? 3.5 : 1.5), Child = s.Done ? tick : null, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }, 0);
            var name = T(s.Name, 14.5, s.Done ? Quiet : Ink, i == next ? FontWeights.Bold : FontWeights.Normal); name.Margin = new(12, 0, 0, 0); Put(name, 1); var time = T(s.Time, 15.5, Ink, FontWeights.Bold); Put(time, 2);
            System.Windows.Automation.AutomationProperties.SetName(name, $"{s.Name} {s.Time}" + (s.Done ? "، انجام شد" : ""));
        }
        return g;
    }
    public static StackPanel Row(double gap, params UIElement[] kids) => Stack(Orientation.Horizontal, gap, kids);
    public static StackPanel Col(double gap, params UIElement[] kids) => Stack(Orientation.Vertical, gap, kids);
    static StackPanel Stack(Orientation o, double gap, UIElement[] kids)
    {
        var p = new StackPanel { Orientation = o };
        for (var i = 0; i < kids.Length; i++) { if (i > 0 && kids[i] is FrameworkElement f) { var m = f.Margin; f.Margin = o == Orientation.Horizontal ? new(m.Left + gap, m.Top, m.Right, m.Bottom) : new(m.Left, m.Top + gap, m.Right, m.Bottom); } p.Children.Add(kids[i]); }
        return p;
    }
    public static string Span(TimeSpan t) => t.TotalHours >= 1 ? $"{Fa.Digits((int)t.TotalHours)} ساعت" + (t.Minutes > 0 ? $" و {Fa.Digits(t.Minutes)} دقیقه" : "") : $"{Fa.Digits(Math.Max(1, (int)Math.Ceiling(t.TotalMinutes)))} دقیقه";
}

/// Countdown in fixed-width cells so digits never jump.
public sealed class Clock : StackPanel
{
    const double W = 0.68; readonly double _size; readonly Brush _c;
    public Clock(double size, Brush c) { _size = size; _c = c; Orientation = Orientation.Horizontal; FlowDirection = FlowDirection.LeftToRight; }
    public void Set(TimeSpan t)
    {
        if (t < TimeSpan.Zero) t = TimeSpan.Zero; t = TimeSpan.FromSeconds(Math.Ceiling(t.TotalSeconds));
        var s = t.TotalHours >= 1 ? $"{(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}" : $"{t.Minutes:00}:{t.Seconds:00}";
        while (Children.Count > s.Length) Children.RemoveAt(Children.Count - 1);
        while (Children.Count < s.Length) Children.Add(new TextBlock { FontWeight = FontWeights.ExtraBold, FontSize = _size, Foreground = _c, TextAlignment = TextAlignment.Center, LineHeight = _size * 1.2, LineStackingStrategy = LineStackingStrategy.BlockLineHeight });
        for (var i = 0; i < s.Length; i++) { var b = (TextBlock)Children[i]; var ch = Fa.Digits(s[i].ToString()); if (b.Text == ch) continue; b.Width = _size * (s[i] == ':' ? 0.3 : W); b.Text = ch; }
        System.Windows.Automation.AutomationProperties.SetName(this, Fa.Digits(s));
    }
}

/// The night behind the glass: one gradient with two soft lights, red while an outage is close.
public sealed class Backdrop : FrameworkElement
{
    static Brush Lin(string a, string b) { var g = new LinearGradientBrush((Color)ColorConverter.ConvertFromString(a), (Color)ColorConverter.ConvertFromString(b), 90); g.Freeze(); return g; }
    static Brush Glow(string c, double x, double y, double rx, double ry) { var k = (Color)ColorConverter.ConvertFromString(c); var g = new RadialGradientBrush { Center = new(x, y), GradientOrigin = new(x, y), RadiusX = rx, RadiusY = ry }; g.GradientStops.Add(new(k, 0)); g.GradientStops.Add(new(Color.FromArgb((byte)(k.A * 0.42), k.R, k.G, k.B), 0.45)); g.GradientStops.Add(new(Color.FromArgb(0, k.R, k.G, k.B), 1)); g.Freeze(); return g; }
    static readonly Brush[] Night = [Lin("#07382F", "#031512"), Glow("#D916BE90", 0.08, 0.02, 0.62, 0.72), Glow("#8C0D7F86", 0.95, 0.62, 0.6, 0.7)], Red = [Lin("#5C0B1A", "#1F0409"), Glow("#D9F0384C", 0.08, 0.02, 0.62, 0.72), Glow("#80B0204A", 0.95, 0.62, 0.6, 0.7)];
    bool _alarm; public bool Alarm { get => _alarm; set { if (_alarm == value) return; _alarm = value; InvalidateVisual(); } }
    protected override void OnRender(DrawingContext g) { foreach (var b in _alarm ? Red : Night) g.DrawRectangle(b, null, new(0, 0, ActualWidth, ActualHeight)); }
}

/// Time left as a glowing ring: the last 12 hours like a clock face, then the warning minutes, then the outage itself.
public sealed class Ring : FrameworkElement
{
    double _part; bool _red; public void Set(double part, bool red) { part = Math.Clamp(part, 0, 1); if (Math.Abs(part - _part) < 0.0008 && red == _red) return; _part = part; _red = red; InvalidateVisual(); }
    static Pen P(string c, double t) { var p = new Pen(Ui.Hex(c), t) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }; p.Freeze(); return p; }
    static readonly Pen Track = P("#26FFFFFF", 14), Edge = P("#40FFFFFF", 1); static readonly Pen[] Green = [P("#142BE0AC", 40), P("#242BE0AC", 28), P("#FF2BE0AC", 14), P("#99C9FFEC", 3)], Hot = [P("#1AFFFFFF", 40), P("#2BFFFFFF", 28), P("#FFFFFFFF", 14), P("#66FFC9CE", 3)];
    static readonly Brush Inside = Ui.Hex("#0FFFFFFF");
    protected override void OnRender(DrawingContext g)
    {
        double r = Math.Min(ActualWidth, ActualHeight) / 2 - 20; if (r < 20) return; Point c = new(ActualWidth / 2, ActualHeight / 2);
        g.DrawEllipse(Inside, Track, c, r, r); g.DrawEllipse(null, Edge, c, r + 7, r + 7); g.DrawEllipse(null, Edge, c, r - 7, r - 7); if (_part <= 0) return;
        var a = Math.Min(_part, 0.9999) * Math.PI * 2; var s = new StreamGeometry(); using (var x = s.Open()) { x.BeginFigure(new(c.X, c.Y - r), false, false); x.ArcTo(new(c.X + r * Math.Sin(a), c.Y - r * Math.Cos(a)), new(r, r), 0, a > Math.PI, SweepDirection.Clockwise, true, false); } s.Freeze();
        foreach (var p in _red ? Hot : Green) g.DrawGeometry(null, p, s);
    }
}

/// The day as a live power line, right to left. Where power goes out, the line is physically broken.
public sealed class DayLine : FrameworkElement
{
    public IReadOnlyList<Outage> Outages = []; public DateTimeOffset Now = DateTimeOffset.Now; public bool Dim, Alarm;
    static readonly Brush Live = Ui.Hex("#2FE0A8"), Past = Ui.Hex("#59FFFFFF"), Faint = Ui.Hex("#BAD8CD"), Hot = Ui.Hex("#FF7A82"), HotText = Ui.Hex("#FFC2C5"), AlarmPast = Ui.Hex("#E2707C"), AlarmText = Ui.Hex("#FFE3E5");
    public DayLine() { Height = 96; FlowDirection = FlowDirection.LeftToRight; }
    protected override void OnRender(DrawingContext g)
    {
        double w = ActualWidth, y = 40; if (w < 50) return;
        var day = IranTime.DayStart(Now); double span = (IranTime.DayStart(Now, 1) - day).TotalMinutes;
        double X(DateTimeOffset t) => w - Math.Clamp((t - day).TotalMinutes / span, 0, 1) * w;
        FormattedText F(string s, double z, Brush b, bool bold = false) => new(s, System.Globalization.CultureInfo.GetCultureInfo("fa-IR"), FlowDirection.RightToLeft, new Typeface(Ui.Text, FontStyles.Normal, bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal), z, b, VisualTreeHelper.GetDpi(this).PixelsPerDip) { TextAlignment = TextAlignment.Center };
        Pen P(Brush b, double t) => new(b, t) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        for (var h = 3; h < 24; h += 3) { var x = X(day.AddMinutes(h * 60)); g.DrawText(F(Fa.Digits(h), 13, Alarm ? AlarmText : Faint), new(x, y + 24)); g.DrawLine(new Pen(Alarm ? AlarmPast : Past, 1.5), new(x, y + 14), new(x, y + 20)); }
        var cuts = Outages.Where(o => !o.Skipped && o.End > day && o.Start < day.AddMinutes(span)).OrderBy(o => o.Start).ToList();
        var nowX = X(Now); double from = w;
        void Wire(double a, double b)
        {
            if (a - b < 1) return; var live = Alarm ? Brushes.White : Dim ? Past : Live; var past = Alarm ? AlarmPast : Past;
            if (a > nowX) g.DrawLine(P(past, 5), new(a, y), new(Math.Max(b, nowX), y));
            if (b < nowX) g.DrawLine(P(live, 5), new(Math.Min(a, nowX), y), new(b, y));
        }
        foreach (var o in cuts)
        {
            double a = X(o.Start), b = X(o.End); Wire(from, a + 7);
            var hot = Alarm ? Brushes.White : Hot; g.DrawLine(P(hot, 5), new(a + 7, y), new(a - 1, y - 11)); g.DrawLine(P(hot, 5), new(b - 7, y), new(b + 1, y + 11));
            var mid = (a + b) / 2; var label = F($"{IranTime.LocalClock(o.Start)} تا {IranTime.LocalClock(o.End)}", 14, Alarm ? Brushes.White : HotText, true);
            g.DrawText(label, new(Math.Clamp(mid, label.Width / 2, w - label.Width / 2), 0)); from = b - 7;
        }
        Wire(from, 0);
        g.DrawEllipse(Brushes.White, null, new(nowX, y), 7, 7);
        var nl = F("اکنون", 13, Brushes.White, true); g.DrawText(nl, new(Math.Clamp(nowX, nl.Width / 2 + 2, w - nl.Width / 2 - 2), y + 38));
    }
}
