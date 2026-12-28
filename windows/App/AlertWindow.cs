using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using BarghBan.Core;
namespace BarghBan;

/// Red alert. Never takes keyboard focus, so a stray Enter or Space cannot press a button.
public sealed class AlertWindow : Window
{
    bool _done;
    public void Done() { _done = true; Close(); }
    /// Alt+F4 or "Close window" only hides it until the next minute.
    protected override void OnClosing(System.ComponentModel.CancelEventArgs e) { if (!_done) { e.Cancel = true; Hide(); } base.OnClosing(e); }
    readonly Clock _clock = new(96, Brushes.White); readonly TextBlock _title = Ui.T("", 23, Brushes.White, FontWeights.Bold), _what = Ui.T("", 16, Brushes.White);
    public AlertWindow(bool test, Action keepOn, Action shutNow)
    {
        Title = "هشدار قطع برق"; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; AllowsTransparency = true; Background = Brushes.Transparent; Topmost = true; ShowInTaskbar = true; ShowActivated = false;
        Width = 576; SizeToContent = SizeToContent.Height; FontFamily = Ui.Text; FlowDirection = FlowDirection.RightToLeft; WindowStartupLocation = WindowStartupLocation.Manual;
        var hide = Ui.B("بستن تا هشدار بعدی", "OnRedPlain", Hide); hide.BorderBrush = hide.Background = Brushes.Transparent; hide.Padding = new(8, 9, 8, 9);
        var body = Ui.Col(6, _title, _clock, _what, Ui.Row(10, Ui.B("الان خاموش کن", "OnRed", shutNow), Ui.B("این بار روشن بماند", "OnRedPlain", keepOn), hide));
        ((FrameworkElement)body.Children[3]).Margin = new(0, 22, 0, 0); _clock.HorizontalAlignment = HorizontalAlignment.Left; _clock.Margin = new(0, 6, 0, 0);
        if (test) body.Children.Insert(0, Ui.T("آزمایش است؛ رایانه خاموش نمی‌شود", 14, Ui.Hex("#FFD9DC"), FontWeights.Medium));
        var back = new Backdrop { Alarm = true }; back.SizeChanged += (_, _) => back.Clip = new RectangleGeometry(new(0, 0, back.ActualWidth, back.ActualHeight), 28, 28);
        var glass = Ui.Card(body, new(30, 24, 30, 28), 28); glass.BorderThickness = new(1.5); var all = new Grid(); all.Children.Add(back); all.Children.Add(glass); Content = all;
        SizeChanged += (_, _) => Place();
    }
    void Place() { var a = SystemParameters.WorkArea; Left = a.Right - ActualWidth - 20; Top = a.Bottom - ActualHeight - 20; }
    public void Update(Decision d, bool willShutDown, DateTimeOffset now, string? note = null)
    {
        _clock.Set(d.Left);
        _title.Text = d.Phase switch { Phase.Closing => "برنامه‌ها در حال بسته شدن هستند", Phase.Forcing => "رایانه همین حالا خاموش می‌شود", _ => "برق به‌زودی قطع می‌شود" };
        var at = $"قطع برق ساعت {IranTime.LocalClock(d.Outage!.Start)} (ایران {IranTime.Clock(d.Outage.Start)})"; if (IranTime.SameClock(d.Outage.Start)) at = $"قطع برق ساعت {IranTime.Clock(d.Outage.Start)}";
        _what.Text = d.Phase switch
        {
            Phase.Closing => $"{at}. کارهایتان را ذخیره کنید؛ رایانه ساعت {IranTime.LocalClock(d.ForceAt ?? now)} خاموش می‌شود.",
            Phase.Forcing => $"{at}. کار ذخیره‌نشده از دست می‌رود.",
            _ when willShutDown && d.CloseAt is { } c => $"{at}. کارهایتان را ذخیره کنید؛ ساعت {IranTime.LocalClock(c)} برنامه‌ها بسته می‌شوند و ساعت {IranTime.LocalClock(d.ForceAt ?? c)} رایانه خاموش می‌شود.",
            _ => $"{at}. رایانه خودکار خاموش نمی‌شود؛ خودتان خاموشش کنید."
        };
        if (note is not null) _what.Text = note;
    }
}
