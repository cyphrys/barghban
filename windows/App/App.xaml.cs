using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using BarghBan.Core;
using WF = System.Windows.Forms;
namespace BarghBan;

public partial class App : Application
{
    Mutex? _one; EventWaitHandle? _show, _quit; WF.NotifyIcon? _tray; MainWindow? _main; Guard _guard = null!; Guard? _test; bool _checking, _dry; DateTimeOffset _nextCheck; string _tip = "";
    public Store Store { get; private set; } = null!; public State State => Store.State; public string CheckText { get; private set; } = ""; public bool CheckBad { get; private set; } public bool Checking => _checking; public bool Dry => _dry; public bool Testing => _test is not null;
    public Decision Now => _guard.Last;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        GraphicsCard(false);
        // Used by the installer: asks the running copy to close itself, which also cancels an armed shutdown.
        if (e.Args.Contains("--quit"))
        {
            var ok = true;
            if (EventWaitHandle.TryOpenExisting("BarghBan.Quit", out var q)) { q.Set(); ok = false; for (var i = 0; i < 40 && !ok; i++) { Thread.Sleep(250); if (Mutex.TryOpenExisting("BarghBan.One", out var m)) m.Dispose(); else ok = true; } }
            Shutdown(ok ? 0 : 1); return;
        }
        _dry = e.Args.Contains("--dry-run"); var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), _dry ? "BarghBan-test" : "BarghBan");
        _one = new Mutex(true, _dry ? "BarghBan.Test" : "BarghBan.One", out var first); _show = new EventWaitHandle(false, EventResetMode.AutoReset, _dry ? "BarghBan.Test.Show" : "BarghBan.Show");
        if (!first) { _show.Set(); Shutdown(); return; }
        ThreadPool.RegisterWaitForSingleObject(_show, (_, _) => Dispatcher.BeginInvoke(ShowMain), null, -1, false);
        if (!_dry) { _quit = new EventWaitHandle(false, EventResetMode.AutoReset, "BarghBan.Quit"); ThreadPool.RegisterWaitForSingleObject(_quit, (_, _) => Dispatcher.BeginInvoke(QuitApp), null, -1, true); }
        DispatcherUnhandledException += (_, x) => { x.Handled = true; Store?.Log("خطای داخلی: " + x.Exception.GetType().Name); };
        Store = new Store(dir);
#if DEBUG
        if (e.Args.Contains("--selftest")) { SelfTest.Run(this, e.Args[^1]); return; }
        if (e.Args.Contains("--shots")) { Shots.Run(this, e.Args[^1]); return; }
#endif
        if (!_dry) ApplyAutostart();
        KeepAliveOnCancelledShutdown(SaveBeforeEnd);
        IPower power = _dry ? new FakePower() : new WindowsPower();
        // This app was ended while Windows held our timer: take it back and start the steps afresh, with a new warning.
        if (State.ArmedUntil is { } until) { if (until > DateTimeOffset.UtcNow) power.Abort(); State.ArmedUntil = null; Store.Save(); }
        if (State.DeleteBale) DeleteBale();
        _guard = MakeGuard(power);
        SetupTray(); _nextCheck = DateTimeOffset.UtcNow.AddSeconds(e.Args.Contains("--background") ? 25 : 2);
        SystemEvents.PowerModeChanged += (_, m) => { if (m.Mode == PowerModes.Resume) Dispatcher.BeginInvoke(() => _nextCheck = DateTimeOffset.UtcNow.AddSeconds(15)); };
        var t = new DispatcherTimer(DispatcherPriority.Send) { Interval = TimeSpan.FromSeconds(1) }; t.Tick += (_, _) => Tick(); t.Start(); Tick();
        Describe(State.ChatUid == "" ? ReadResult.NotConnected : PlannedCheck(DateTimeOffset.UtcNow) > DateTimeOffset.UtcNow ? ReadResult.Ok : null);
        if (!e.Args.Contains("--background") || State.ChatUid == "") ShowMain();
    }
    Guard MakeGuard(IPower p) => new(p, p.Simulated, () => State.Enabled, () => State.Plan, () => State.Sound, () => State.Outages, KeepOn, Store.Log)
        { Armed = t => { State.ArmedUntil = t; Store.Save(); } };
    internal void UseForShots(DateTimeOffset now) { _guard = MakeGuard(new FakePower()); _guard.Tick(now); }

    internal void ShotText() => Describe(ReadResult.Ok);

    void Tick()
    {
        var now = DateTimeOffset.UtcNow; _guard.Tick(now);
        if (State.Enabled && !_checking && State.ChatUid != "" && now >= _nextCheck && now >= PlannedCheck(now) && _guard.Last.Phase is not (Phase.Closing or Phase.Forcing)) _ = CheckBale();
        _main?.Refresh(now);
        var d = _guard.Last; var tip = d.Phase switch { Phase.Off => "برق‌بان: غیرفعال", Phase.Outage => "برق‌بان: زمان قطع برق", Phase.Clear => "برق‌بان: خاموشی ثبت نشده", _ => "برق‌بان: " + Ui.Span(d.Left) + " تا قطع برق" };
        if (State.Enabled && CheckBad) tip = "برق‌بان: " + CheckText;
        if (_tray is not null && tip != _tip) _tray.Text = _tip = tip;
    }

    /// _nextCheck only spaces out starts and retries; the plan decides whether a check is needed at all.
    DateTimeOffset PlannedCheck(DateTimeOffset now) => CheckPlan.Next(now, State.LastOk, State.Outages, TimeZoneInfo.Local);

    public async Task CheckBale()
    {
        if (_checking || !State.Enabled) return; _checking = true; State.LastTry = DateTimeOffset.UtcNow; _nextCheck = DateTimeOffset.UtcNow.AddMinutes(5);
        try
        {
            var (who, chat) = (State.NameEnding, State.ChatUid); var (r, found) = await BaleWindow.Check(Store.Dir, who, chat); var now = DateTimeOffset.UtcNow;
            if (!State.Enabled) return; // switched off meanwhile
            if (who != State.NameEnding || chat != State.ChatUid) { _nextCheck = now; return; } // another subscriber was chosen meanwhile: look again for that one
            if (r is ReadResult.Ok or ReadResult.Empty) State.LastOk = now; if (found.Count > 0) Accept(found);
            Describe(r); Store.Log("بررسی بله: " + CheckText); Tell(r, now);
            // After a failure: three quick tries, then once an hour.
            _nextCheck = now.AddMinutes(r is ReadResult.Ok or ReadResult.Empty ? 1 : r is ReadResult.OnlyOthers or ReadResult.Unreadable ? 180 : r == ReadResult.LoginNeeded || _fails > 3 ? 60 : 5);
        }
        catch (Exception x) { Store.Log("خطای داخلی: " + x.GetType().Name); Describe(ReadResult.Failed); Tell(ReadResult.Failed, DateTimeOffset.UtcNow); } // never silent: the user has to know Bale was not read
        finally { _checking = false; Slim(); }
    }
    /// Gives the memory of a closed window or a finished check back to Windows.
    static void Slim() => Current.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () => { GC.Collect(2, GCCollectionMode.Aggressive, true, true); GC.WaitForPendingFinalizers(); GC.Collect(2, GCCollectionMode.Aggressive, true, true); });
    int _fails; DateTimeOffset _told;
    /// A check that keeps failing must not stay hidden behind a tray icon.
    void Tell(ReadResult r, DateTimeOffset now)
    {
        if (r is ReadResult.Ok or ReadResult.Empty) { _fails = 0; _told = default; return; }
        if ((++_fails < 3 && r == ReadResult.Failed) || now - _told < TimeSpan.FromHours(r is ReadResult.OnlyOthers or ReadResult.Unreadable ? 24 : 3)) return;
        _told = now; _tray?.ShowBalloonTip(20000, "برق‌بان خاموشی‌ها را نمی‌بیند", CheckText + ". تا آن زمان، خاموشی را دستی اضافه کنید.", WF.ToolTipIcon.Warning);
    }
    void Accept(List<Outage> found)
    {
        var now = DateTimeOffset.UtcNow; var before = State.Outages.Select(o => o.Id).ToHashSet();
        State.Outages = MessageParser.Merge(State.Outages, found.Where(o => o.End > now.AddDays(-60)), now);
        foreach (var o in State.Outages.Where(o => o.Start > now && !before.Contains(o.Id))) Store.Log($"خاموشی تازه: {IranTime.LongDate(o.Start)}، ساعت {IranTime.Clock(o.Start)} تا {IranTime.Clock(o.End)} ایران");
        Store.Save();
    }
    string NextText()
    {
        var now = DateTimeOffset.UtcNow; var n = PlannedCheck(now); if (n <= now) return "";
        return "؛ بررسی بعدی " + (n < IranTime.DayStart(now, 1) ? "ساعت " + IranTime.LocalClock(n) : n < IranTime.DayStart(now, 2) ? "فردا" : "پس‌فردا");
    }
    void Describe(ReadResult? r)
    {
        CheckBad = r is ReadResult.LoginNeeded or ReadResult.Failed or ReadResult.NotConnected or ReadResult.Unreadable or ReadResult.OnlyOthers;
        CheckText = r switch
        {
            ReadResult.NotConnected => "هنوز به بله وصل نشده‌اید", ReadResult.LoginNeeded => "نشست بله بسته شده؛ دوباره وارد شوید", ReadResult.Failed => "بررسی بله ممکن نشد؛ دوباره تلاش می‌شود", ReadResult.Unreadable => "گفت‌وگو باز شد ولی پیام خاموشی خوانده نشد؛ خودتان بله را ببینید",
            ReadResult.OnlyOthers => $"پیام‌های خاموشی به نام «{Who.Show(State.NameEnding)}» نیست؛ در تنظیمات، مشترک را از پیام‌ها انتخاب کنید", ReadResult.Empty => "بله بررسی شد؛ در این گفت‌وگو هنوز پیام خاموشی نیست" + NextText(),
            ReadResult.Ok => (State.Outages.Any(o => o.Source == OutageSource.Bale && o.End > DateTimeOffset.UtcNow) ? "پیام خاموشی از بله خوانده شد" : "بله بررسی شد؛ پیام تازه‌ای نبود") + NextText(),
            _ => "در انتظار نخستین بررسی امروز"
        };
    }

    BaleWindow? _bale;
    public async void ConnectBale()
    {
        if (_bale is not null) { _bale.Activate(); return; }
        var w = _bale = new BaleWindow(Store.Dir, State.NameEnding, hidden: false) { Owner = _main }; w.Closed += (_, _) => _bale = null;
        w.Pinned += (uid, who, found) => { SetWho(who); State.ChatUid = uid; State.LastOk = DateTimeOffset.UtcNow; Accept(found); _fails = 0; _told = default; Describe(found.Count > 0 ? ReadResult.Ok : ReadResult.Empty); Store.Log("گفت‌وگوی ربات برق ذخیره شد"); _main?.Rebuild(); };
        State.DeleteBale = false; w.Show();
        try { await w.Start(State.ChatUid); w.WatchForPin(); }
        catch (Exception x) when (x is Microsoft.Web.WebView2.Core.WebView2RuntimeNotFoundException or System.Runtime.InteropServices.COMException or IOException) { w.Close(); CheckText = "پنجرهٔ بله باز نشد؛ Microsoft Edge WebView2 را به‌روز کنید"; CheckBad = true; }
    }
    /// Another subscriber: coming outages of the old one go, and Bale is read again right away instead of after the planned days.
    public void SetWho(string who)
    {
        if (who == State.NameEnding) return; State.NameEnding = who; var now = DateTimeOffset.UtcNow;
        State.Outages.RemoveAll(o => o.Source == OutageSource.Bale && o.Start > now && !Who.Match(who, o.Subscriber, o.Bill));
        State.LastOk = null; _nextCheck = now.AddSeconds(2); Store.Save();
    }
    public void DisconnectBale()
    {
        State.ChatUid = ""; State.DeleteBale = true; Store.Save(); Describe(ReadResult.NotConnected); DeleteBale();
    }
    void DeleteBale()
    {
        var dir = Path.Combine(Store.Dir, "bale");
        try { if (Directory.Exists(dir)) Directory.Delete(dir, true); State.DeleteBale = false; Store.Log("نشست بله از این رایانه پاک شد"); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Store.Log("پاک کردن نشست کامل نشد؛ با شروع بعدی برنامه تمام می‌شود"); }
    }
    public void CheckSoon() { if (State.Enabled && State.ChatUid != "" && !_checking) _ = CheckBale(); }
    void KeepOn(Outage o) => Change(o, x => x with { KeepOn = true });
    public void Change(Outage o, Func<Outage, Outage?> f)
    {
        var i = State.Outages.FindIndex(x => x.Id == o.Id); if (i < 0) return;
        if (f(State.Outages[i]) is { } n) State.Outages[i] = n; else State.Outages.RemoveAt(i);
        Store.Save(); _main?.Rebuild();
    }
    public void AddManual(IEnumerable<Outage> list) { State.Outages = MessageParser.Merge(State.Outages, list, DateTimeOffset.UtcNow); Store.Log("خاموشی دستی اضافه شد"); _main?.Rebuild(); }
    public void SetEnabled(bool on) { State.Enabled = on; Store.Log(on ? "برق‌بان فعال شد" : "برق‌بان غیرفعال شد؛ بررسی، هشدار و خاموش کردن متوقف است"); Tick(); }

    /// Plays the whole 15 minutes in about 50 seconds with a fake power control. It cannot shut anything down.
    public void RunTest()
    {
        if (_test is not null) return; var p = State.Plan.Safe(); var real = DateTimeOffset.UtcNow; var speed = p.WarnMinutes * 60 / 50.0; var start = real.AddMinutes(p.WarnMinutes).AddSeconds(speed); var keep = false;
        var o = new Outage { Start = start, End = start.AddHours(2), Source = OutageSource.Test };
        var g = _test = new Guard(new FakePower(), true, () => true, () => p with { AutoShutdown = true }, () => State.Sound, () => [o with { KeepOn = keep }], _ => keep = true, s => Store.Log("آزمایش: " + s));
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        t.Tick += (_, _) => { var now = real + (DateTimeOffset.UtcNow - real) * speed; if (now >= start || keep) { t.Stop(); g.Quit(); _test = null; Store.Log("آزمایش تمام شد"); _main?.Rebuild(); return; } g.Tick(now); };
        t.Start();
    }

    public void ApplyAutostart()
    {
        if (_dry) return;
        using var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
        if (State.StartWithWindows) k.SetValue("BarghBan", $"\"{Environment.ProcessPath}\" --background"); else k.DeleteValue("BarghBan", false);
    }
    void SetupTray()
    {
        using var s = GetResourceStream(new Uri("pack://application:,,,/app.ico")).Stream; var m = new WF.ContextMenuStrip { RightToLeft = WF.RightToLeft.Yes };
        m.Items.Add("باز کردن برق‌بان", null, (_, _) => ShowMain()); m.Items.Add("بررسی بله", null, (_, _) => CheckSoon()); m.Items.Add("بستن کامل برنامه", null, (_, _) => QuitApp());
        _tray = new WF.NotifyIcon { Icon = new System.Drawing.Icon(s), Text = "برق‌بان", Visible = true, ContextMenuStrip = m }; _tray.DoubleClick += (_, _) => ShowMain(); _tray.BalloonTipClicked += (_, _) => ShowMain();
    }
    public void QuitApp() { _guard.Quit(); _test?.Quit(); _tray?.Dispose(); Store.Save(); Shutdown(); }
    void SaveBeforeEnd() { Store.Save(); _tray?.Dispose(); }

    // WPF quits as soon as Windows asks "may I shut down?", even if another app or the user then cancels it.
    // Answer yes but stay; leave only when Windows says the session really ends.
    delegate nint SubclassProc(nint h, uint m, nint w, nint l, nuint id, nuint data);
    [System.Runtime.InteropServices.DllImport("comctl32")] static extern bool SetWindowSubclass(nint h, SubclassProc p, nuint id, nuint data);
    [System.Runtime.InteropServices.DllImport("comctl32")] static extern nint DefSubclassProc(nint h, uint m, nint w, nint l);
    [System.Runtime.InteropServices.DllImport("user32")] static extern bool EnumThreadWindows(uint t, ThreadProc f, nint l);
    delegate bool ThreadProc(nint h, nint l);
    [System.Runtime.InteropServices.DllImport("kernel32")] static extern uint GetCurrentThreadId();
    static SubclassProc? _end;
    internal static List<nint> KeepAliveOnCancelledShutdown(Action ending)
    {
        _end = (h, m, w, l, _, _) => { if (m == 0x0011) return 1; if (m == 0x0016) { if (w != 0) ending(); return 0; } return DefSubclassProc(h, m, w, l); };
        var list = new List<nint>(); EnumThreadWindows(GetCurrentThreadId(), (h, _) => { list.Add(h); return true; }, 0);
        foreach (var h in list) SetWindowSubclass(h, _end, 1, 0); return list;
    }
    /// The open window is drawn by the graphics card so it stays smooth; in the tray and for the small alert no graphics memory is held.
    static void GraphicsCard(bool on) => System.Windows.Media.RenderOptions.ProcessRenderMode = on ? System.Windows.Interop.RenderMode.Default : System.Windows.Interop.RenderMode.SoftwareOnly;
    void ShowMain() { if (_main is null) { GraphicsCard(true); _main = new MainWindow(this); _main.Closed += (_, _) => { _main = null; GraphicsCard(false); Slim(); }; } _main.Show(); if (_main.WindowState == WindowState.Minimized) _main.WindowState = WindowState.Normal; _main.Activate(); }
}
