#if DEBUG
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using BarghBan.Core;
namespace BarghBan;
/// Development only: draws the real windows to image files. Not part of the release build.
static class Shots
{
    public static async void Run(App app, string dir)
    {
        IranTime.Zone = TimeZoneInfo.CreateCustomTimeZone("iran", IranTime.Offset, "Iran", "Iran"); var s = app.State; var now = DateTimeOffset.UtcNow; Directory.CreateDirectory(dir);
        async Task Shot(Window w, string n) { w.Show(); await Task.Delay(350); await w.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle); var e = (FrameworkElement)w.Content; var b = new RenderTargetBitmap((int)e.ActualWidth, (int)e.ActualHeight, 96, 96, System.Windows.Media.PixelFormats.Pbgra32); b.Render(e); var p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(new TransformedBitmap(b, new System.Windows.Media.ScaleTransform(-1, 1)))); using var f = File.Create(Path.Combine(dir, n + ".png")); p.Save(f); }
        Outage O(double inMin, double h, OutageSource src = OutageSource.Bale) => new() { Start = now.AddMinutes(inMin), End = now.AddMinutes(inMin + h * 60), Source = src, Reason = src == OutageSource.Bale ? "مدیریت انرژی" : "" };
        s.Outages = []; s.Log = []; s.ChatUid = ""; s.LastOk = null; s.Enabled = true; app.UseForShots(now); var m = new MainWindow(app); await Shot(m, "1-empty"); s.NameEnding = "مونه";
        string Msg(string n, string k) => $"مشترک محترم: {n}\nشناسه قبض: {k}\nتاریخ قطع برق: 1405/10/20\nساعت شروع: 15:00\nساعت پایان: 17:00";
        foreach (var (f, t) in new[] { ("1-pick-one", new[] { Msg("**مونه", "12*****89") }), ("1-pick-many", new[] { Msg("**مونه", "12*****89"), Msg("**دیگر", "55*****10"), Msg("**مونه", "77*****31") }), ("1-pick-none", Array.Empty<string>()) })
        { var w = new BaleWindow(app.Store.Dir, "", false); w.Offer(new("chat", "1", 3, t), true, MessageParser.People(t)); await Shot(w, f); w.Close(); }
        m.Rebuild();
        s.ChatUid = "1"; s.LastOk = now; s.Outages = [O(-60 * 24, 2), O(82, 2), O(60 * 7, 1.5, OutageSource.Manual)]; app.UseForShots(now); app.ShotText(); m.Rebuild(); m.Refresh(now); await Shot(m, "2-upcoming");
        double Took(Action a) { var t = System.Diagnostics.Stopwatch.StartNew(); a(); m.UpdateLayout(); return t.Elapsed.TotalMilliseconds; }
        var times = new List<double>(); for (var i = 0; i < 20; i++) { times.Add(Took(() => m.Tab("set"))); times.Add(Took(() => m.Tab("list"))); } times.Sort(); File.WriteAllText(Path.Combine(dir, "times.txt"), $"tab change: median {times[20]:0.0} ms, slowest {times[^1]:0.0} ms");
        static System.Windows.Controls.ScrollViewer? Find(DependencyObject o) { for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(o); i++) { var c = System.Windows.Media.VisualTreeHelper.GetChild(o, i); if (c is System.Windows.Controls.ScrollViewer v && v.IsVisible && v.Content is System.Windows.Controls.StackPanel) return v; if (Find(c) is { } f) return f; } return null; }
        if (Find(m) is { } l) { l.ScrollToEnd(); await Shot(m, "2-upcoming2"); } m.Tab("set"); await Shot(m, "3-settings"); if (Find(m) is { } v) { v.ScrollToVerticalOffset(520); await Shot(m, "3-settings2"); v.ScrollToEnd(); await Shot(m, "3-settings3"); } m.Tab("log"); await Shot(m, "3-log"); m.Tab("list");
        s.Outages = [O(12.4, 2)]; app.UseForShots(now); m.Refresh(now); await Shot(m, "4-warning");
        foreach (var (left, n) in new[] { (12.3, "5-alert"), (7.4, "6-alert-closing") })
        { var a = new AlertWindow(false, () => { }, () => { }); var o = O(left, 2); a.Update(new(left > 9 ? Phase.Warning : Phase.Closing, o, o.Start - now, CloseAt: o.Start.AddMinutes(-9), ForceAt: o.Start.AddMinutes(-5)), true, now); await Shot(a, n); a.Close(); }
        s.Enabled = false; app.UseForShots(now); m.Refresh(now); await Shot(m, "7-off"); app.Shutdown();
    }
}
#endif
