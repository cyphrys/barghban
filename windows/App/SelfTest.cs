#if DEBUG
using System.IO;
using System.Text;
using BarghBan.Core;
using Microsoft.Web.WebView2.Core;
namespace BarghBan;
/// Development only: drives the real classes. Shutdown calls use FakePower, except one timer that is armed for 15 min and cancelled at once.
static class SelfTest
{
    [System.Runtime.InteropServices.DllImport("user32")] static extern nint SendMessageW(nint h, uint m, nint w, nint l);
    [System.Runtime.InteropServices.DllImport("user32")] static extern uint GetWindowThreadProcessId(nint h, out uint pid);
    public static async void Run(App app, string outFile)
    {
        var b = new StringBuilder(); int bad = 0; void Check(string n, bool ok, string more = "") { if (!ok) bad++; b.AppendLine($"{(ok ? "ok  " : "FAIL")} {n} {more}"); }
        try
        {
            var t0 = DateTimeOffset.UtcNow; var start = t0.AddMinutes(20); var o = new Outage { Start = start, End = start.AddHours(2), Source = OutageSource.Bale };
            (List<string> calls, Guard g) Drive(Action<Guard, int>? at = null, Func<bool>? on = null, Func<Outage>? get = null, int until = 1205)
            {
                var p = new FakePower(); var cur = o;
                var g = new Guard(p, true, on ?? (() => true), () => new Plan(), () => false, () => [get?.Invoke() ?? cur], x => cur = x with { KeepOn = true }, _ => { });
                for (var s = 0; s <= until; s++) { g.Tick(t0.AddSeconds(s)); at?.Invoke(g, s); } return (p.Calls, g);
            }
            var full = Drive(); Check("full run", string.Join(",", full.calls) == "abort,arm 240s,ask apps to close,quit tray apps,arm 5s,abort", string.Join(",", full.calls)); full.g.Quit();
            var keep = Drive((g, s) => { if (s == 750) g.ClickKeepOn(); }); Check("cancel while closing", keep.calls[^1] == "abort" && !keep.calls.Contains("arm 5s"), string.Join(",", keep.calls)); keep.g.Quit();
            var on = true; var off = Drive((g, s) => { if (s == 750) on = false; }, () => on); Check("switch off while closing", off.calls[^1] == "abort" && !off.calls.Contains("arm 5s"), string.Join(",", off.calls)); off.g.Quit();
            on = true; var now = Drive((g, s) => { if (s == 400) g.ClickShutNow(); if (s == 410) on = false; }, () => on, until: 500); Check("shut now, then switch off", string.Join(",", now.calls) == "abort,arm 45s,ask apps to close,quit tray apps,abort", string.Join(",", now.calls)); now.g.Quit();
            var k2 = false; var redo = Drive((g, s) => { if (s == 750) k2 = true; if (s == 780) k2 = false; }, get: () => o with { KeepOn = k2 }); Check("cancel, then turn on again", string.Join(",", redo.calls) == "abort,arm 240s,ask apps to close,quit tray apps,abort,abort,arm 59s,ask apps to close,quit tray apps,arm 5s,abort", string.Join(",", redo.calls)); redo.g.Quit();
            void Is(string n, (List<string> calls, Guard g) x, string want) { var c = string.Join(",", x.calls); Check(n, c == want, c); x.g.Quit(); }
            var sec = 0; Outage From(int s) => o with { Skipped = sec < s };
            Is("outage first known 100 s before: 60 s warning first", Drive((g, s) => sec = s + 1, get: () => From(1100)), "abort,arm 30s,ask apps to close,quit tray apps,arm 5s,abort"); sec = 0;
            Is("outage first known 70 s before: warning only", Drive((g, s) => sec = s + 1, get: () => From(1130)), "");
            Is("keep on, then shut down now", Drive((g, s) => { if (s == 480) g.ClickKeepOn(); if (s == 840) g.ClickShutNow(); }, until: 880), "abort,abort,arm 45s,ask apps to close,quit tray apps");
            Is("shut down now just before closing time keeps its own timer", Drive((g, s) => { if (s == 650) g.ClickShutNow(); }, until: 700), "abort,arm 45s,ask apps to close,quit tray apps");
            Is("cancel in the first seconds leaves Glasschat open", Drive((g, s) => { if (s == 670) g.ClickKeepOn(); }), "abort,arm 240s,ask apps to close,abort");
            on = true; Is("switched off before closing time: nothing is armed", Drive((g, s) => { if (s == 630) on = false; }, () => on, until: 700), "");
            var seen = true; Is("alert closed with Alt+F4 comes back next minute", Drive((g, s) => { if (s == 320) { g.Alert!.Close(); seen = !g.Alert.IsVisible; } if (s == 400) seen &= g.Alert!.IsVisible; }, until: 420), ""); Check("  and was hidden in between", seen);
            DateTimeOffset? mark = null; var gm = new Guard(new FakePower(), true, () => true, () => new Plan(), () => false, () => [o], _ => { }, _ => { }) { Armed = x => mark = x }; for (var s = 0; s < 700; s++) gm.Tick(t0.AddSeconds(s)); var held = mark; gm.Quit(); Check("armed mark is saved and cleared", held == start.AddMinutes(-5) && mark is null, held.ToString()!);
            var quit = Drive(until: 750); quit.g.Quit(); Check("quit while closing", quit.calls[^1] == "abort", string.Join(",", quit.calls));
            var skip = Drive(get: () => o with { Skipped = true }); Check("skipped", skip.calls.Count == 0); skip.g.Quit();

            Check("address lock", BaleWindow.Allowed("https://web.bale.ai/chat?uid=1") && !new[] { "http://web.bale.ai/", "https://web.bale.ai.evil.com/", "https://evil.com/web.bale.ai", "https://web.bale.ai@evil.com/", "https://x@web.bale.ai/", "https://web.bale.ai:444/", "file:///c:/a", "javascript:alert(1)", "" }.Any(BaleWindow.Allowed));

            var hosts = new HashSet<string>(); BaleWindow.TestHook = c => { c.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All); c.WebResourceRequested += (_, e) => hosts.Add(new Uri(e.Request.Uri).Host); };
            var dir = Path.Combine(app.Store.Dir, "selftest-" + Environment.ProcessId);
            var real = await BaleWindow.Check(dir, "مونه", "123456"); Check("real Bale, signed out", real.Item1 == ReadResult.LoginNeeded, real.Item1 + ". hosts contacted: " + string.Join(", ", hosts));
            string M(string name, string date, string a, string z) => $"<div aria-label=\"message-item\"><div data-sentry-source-file=\"BaseBubble.tsx\"><div data-sentry-source-file=\"Text.tsx\"><strong>برنامه خاموشی برنامه‌ریزی شده</strong><br>شرکت توزیع نیروی برق: شهرستان نمونه<br>مشترک محترم: {name}<br>شناسه قبض: 12*****89<br>تاریخ احتمالی قطع برق: {date}<br>ساعت شروع قطع برق: {a}<br>ساعت پایان قطع برق: {z}<br>علت قطع برق: مدیریت انرژی<br></div><div data-sentry-source-file=\"Info.tsx\"><p>12:05</p></div></div></div>";
            var page = "<!doctype html><meta charset=utf-8><div aria-label=\"dialog-item\">مشترک محترم: **مونه تاریخ احتمالی قطع برق: 1405/10/09 ساعت شروع قطع برق: 01:00 ساعت پایان قطع برق: 02:00</div>" + M("**دیگر", "1405/10/08", "08:00", "10:00") + "<div aria-label=\"message-item\">سلام</div>" + M("**مونه", "1405/10/06", "15:00", "17:00") + M("**مونه", "۱۴۰۵/۱۰/۰۷", "۰۹:۰۰", "۱۱:۰۰");
            BaleWindow.TestHook = c => { c.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All); c.WebResourceRequested += (_, e) => e.Response = c.Environment.CreateWebResourceResponse(new MemoryStream(Encoding.UTF8.GetBytes(page)), 200, "OK", "Content-Type: text/html; charset=utf-8"); };
            var (r, got) = await BaleWindow.Check(dir, "مونه", "123456"); Check("chat read end to end: only my two notices", r == ReadResult.Ok && got.Count == 2 && got[0].Start == DateTimeOffset.Parse("2026-12-27T11:30:00Z") && got[1].Start == DateTimeOffset.Parse("2026-12-28T05:30:00Z"), $"{r} {got.Count}");
            var good = page; page = good.Replace("مونه", "ناشناس"); var (r3, _) = await BaleWindow.Check(dir, "مونه", "123456"); Check("only other names: said, not hidden", r3 == ReadResult.OnlyOthers, r3.ToString());
            page = "<!doctype html><meta charset=utf-8><div aria-label=\"message-item\">سلام ۱</div>"; var (r4, _) = await BaleWindow.Check(dir, "مونه", "123456"); Check("chat without notices", r4 == ReadResult.Empty, r4.ToString());
            page = good.Replace("aria-label=\"message-item\"", "").Replace("BaseBubble.tsx", "New.tsx"); var (r5, got5) = await BaleWindow.Check(dir, "مونه", "123456"); Check("Bale renamed its parts: still read, chat list ignored", r5 == ReadResult.Ok && got5.Count == 2, $"{r5} {got5.Count}");
            page = good.Replace(":00", "").Replace("۰۰", "").Replace("ساعت شروع", "زمان نامعلوم"); var (r2, got2) = await BaleWindow.Check(dir, "مونه", "123456"); Check("changed message format is reported, not ignored", r2 == ReadResult.Unreadable && got2.Count == 0, r2.ToString());
            BaleWindow.TestHook = null;

            app.State.Outages = [o]; app.State.ChatUid = "77"; app.Store.Save(); app.Store.Save(); var raw = File.ReadAllBytes(Path.Combine(app.Store.Dir, "state.dat")); var again = new Store(app.Store.Dir);
            Check("saved file is encrypted and reloads", !Encoding.UTF8.GetString(raw).Contains("Outages") && again.State.Outages[0].Id == o.Id && again.State.ChatUid == "77");
            // A separate Glasschat with its own empty data; the user's own copy is never touched.
            var exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Glasschat", "Glasschat.exe");
            if (File.Exists(exe)) { // only where Glasschat is installed
            var before = System.Diagnostics.Process.GetProcessesByName("Glasschat").Select(p => p.Id).ToHashSet();
            var si = new System.Diagnostics.ProcessStartInfo(exe) { UseShellExecute = false }; si.Environment["GX_USER_DATA"] = Path.Combine(app.Store.Dir, "gx-test"); System.Diagnostics.Process.Start(si); await Task.Delay(7000);
            bool Mine(System.Diagnostics.Process p) => !before.Contains(p.Id); int Count() => System.Diagnostics.Process.GetProcessesByName("Glasschat").Count(Mine);
            var opened = Count(); foreach (var h in WindowsPower.Windows()) { GetWindowThreadProcessId(h, out var pid); try { using var p = System.Diagnostics.Process.GetProcessById((int)pid); if (p.ProcessName == "Glasschat" && Mine(p)) SendMessageW(h, 0x0010, 0, 0); } catch (ArgumentException) { } }
            await Task.Delay(3000); var hidden = Count(); var how = await TrayApps.Quit(Mine); for (var i = 0; i < 10 && Count() > 0; i++) await Task.Delay(500);
            Check("test copy of Glasschat: only hides on close, then really quits", opened > 0 && hidden > 0 && Count() == 0, $"processes {opened} > {hidden} > {Count()}, {how}"); Check("the user's own Glasschat still runs as before", before.All(i => System.Diagnostics.Process.GetProcessesByName("Glasschat").Any(p => p.Id == i)), before.Count + " processes");
            }
            Check("no Glasschat running: nothing to do", await TrayApps.Quit(_ => false) == "not running");
            var od = Path.Combine(app.Store.Dir, "old-plan"); var os = new Store(od); os.State.PlanVersion = 0; os.State.Plan = new Plan(20, 5, 2, true); os.State.ChatUid = "55"; os.Save(); var ns = new Store(od).State; Check("old saved times move to 9/5, other choices stay", ns.Plan == new Plan(20, 9, 5, true) && ns.ChatUid == "55", ns.Plan.ToString());
            var os2 = new Store(od); os2.State.Plan = new Plan(15, 6, 3); os2.Save(); Check("later changes by the user are kept", new Store(od).State.Plan == new Plan(15, 6, 3));
            Check("window list finds normal windows", WindowsPower.Windows().Count > 0, WindowsPower.Windows().Count + " windows, none touched");
            File.WriteAllBytes(Path.Combine(app.Store.Dir, "state.dat"), new byte[300]); Check("state destroyed by a power cut comes back from the backup", new Store(app.Store.Dir).State.ChatUid == "77");
            var hw = App.KeepAliveOnCancelledShutdown(() => { }); foreach (var h in hw) SendMessageW(h, 0x0011, 0, 0); foreach (var h in hw) SendMessageW(h, 0x0016, 0, 0); await Task.Delay(500); Check("survives a cancelled Windows shutdown", hw.Count > 0 && !app.Dispatcher.HasShutdownStarted, hw.Count + " windows");
            var w = new WindowsPower(); var armed = w.Arm(TimeSpan.FromMinutes(15), "BarghBan self-test. Cancelled immediately."); w.Abort(); await Task.Delay(300); var second = w.Arm(TimeSpan.FromMinutes(15), "BarghBan self-test. Cancelled immediately."); w.Abort();
            Check("real Windows timer arms and cancels, twice", armed && second, $"{armed} {second}");
        }
        catch (Exception x) { bad++; b.AppendLine("FAIL exception " + x); }
        b.AppendLine(bad == 0 ? "ALL OK" : bad + " FAILED"); File.WriteAllText(outFile, b.ToString()); app.Shutdown(bad);
    }
}
#endif
