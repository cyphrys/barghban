using BarghBan.Core;
namespace BarghBan;

/// Carries out the engine's decisions for one stream of outages (real or test).
public sealed class Guard(IPower power, bool test, Func<bool> enabled, Func<Plan> plan, Func<bool> sound, Func<IReadOnlyList<Outage>> outages, Action<Outage> keepOn, Action<string> log)
{
    readonly Engine _engine = new(); AlertWindow? _alert; string? _armedFor; bool _byUser, _keptBefore, _refused; DateTimeOffset _userAt, _now; DateTimeOffset? _trayAt;
    public Decision Last { get; private set; } = new(Phase.Clear, null, TimeSpan.Zero);
    /// Remembers on disk that Windows holds a timer of ours, so a restarted app can take it back.
    public Action<DateTimeOffset?> Armed { get; init; } = _ => { };

    public void Tick(DateTimeOffset now)
    {
        _now = now; var d = Last = _engine.Tick(now, enabled(), plan(), outages()); var keep = d.Outage?.KeepOn == true;
        // Cancelled, skipped, edited, switched off, or the outage time has come while a shutdown was armed: take it back.
        if (_armedFor is not null && (d.Outage?.Id != _armedFor || d.Phase is not (Phase.Closing or Phase.Forcing))) Disarm("خاموش شدن رایانه لغو شد");
        // After "shut down now", only a new decision to keep the PC on counts, not one made before it.
        _keptBefore &= keep;
        if (_byUser && (d.Phase is Phase.Off or Phase.Clear or Phase.Upcoming || (keep && !_keptBefore))) Disarm("خاموش شدن رایانه لغو شد");
        if (d.Phase is not (Phase.Warning or Phase.Closing or Phase.Forcing)) { CloseAlert(); return; }

        if (!_byUser) Power(d, now); // the user's own, shorter timer is never replaced by a longer one
        if (_trayAt <= now) { _trayAt = null; power.QuitTrayApps(); }

        if (d.ReminderMinute is int m)
        {
            _alert ??= new AlertWindow(test, KeepOn, ShutNow); _alert.Show(); _alert.Topmost = false; _alert.Topmost = true;
            if (sound()) Chime.Play(m <= plan().CloseMinutes);
            log($"هشدار {Fa.Digits(m)} دقیقه مانده به قطع برق");
        }
        var note = _refused ? "ویندوز اجازهٔ خاموش کردن نداد. همین حالا خودتان رایانه را خاموش کنید."
            : _byUser ? $"به درخواست شما رایانه تا {Fa.Digits(Math.Max(0, (int)(_userAt - DateTimeOffset.UtcNow).TotalSeconds))} ثانیهٔ دیگر خاموش می‌شود. برای لغو، «این بار روشن بماند» را بزنید." : null;
        _alert?.Update(d, plan().AutoShutdown && !keep, now, note);
    }
    void Power(Decision d, DateTimeOffset now)
    {
        if (d.AskAppsToClose)
        {
            // Windows holds the timer from here, so the PC still turns off if this app is closed on the way.
            var ok = Arm(now, d.ForceAt!.Value - now, "برق‌بان: برق به‌زودی قطع می‌شود. رایانه خاموش می‌شود.");
            _armedFor = d.Outage!.Id; _trayAt = now.AddSeconds(20); power.AskAppsToClose();
            log(ok ? "از برنامه‌ها خواسته شد بسته شوند و خاموش شدن زمان‌بندی شد" : "ویندوز اجازهٔ خاموش کردن نداد؛ خودتان رایانه را خاموش کنید");
        }
        // Windows' own timer ends at this moment. This is only a second try in case that timer was lost, so it must not abort a shutdown already under way.
        if (d.Force) { power.Arm(TimeSpan.FromSeconds(5), "برق‌بان: رایانه اکنون خاموش می‌شود."); log("مهلت تمام شد؛ رایانه خاموش می‌شود"); }
    }
    bool Arm(DateTimeOffset now, TimeSpan delay, string message)
    {
        power.Abort(); Armed(now + delay); var ok = power.Arm(delay, message); _refused = !ok; if (!ok) Armed(null); return ok;
    }
    internal void ClickKeepOn() => KeepOn(); internal void ClickShutNow() => ShutNow();
    void KeepOn() { if (Last.Outage is { } o) { keepOn(o); Disarm("این بار رایانه روشن می‌ماند"); CloseAlert(); } }
    void ShutNow()
    {
        if (Last.Outage is not { } o || _byUser) return;
        if (!Arm(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(45), "برق‌بان: به درخواست شما رایانه خاموش می‌شود.")) { log("ویندوز اجازهٔ خاموش کردن نداد؛ خودتان رایانه را خاموش کنید"); return; }
        _byUser = true; _armedFor = null; _keptBefore = o.KeepOn; _userAt = DateTimeOffset.UtcNow.AddSeconds(45);
        power.AskAppsToClose(); _trayAt = _now.AddSeconds(10); log("به درخواست شما رایانه خاموش می‌شود");
    }
    public void Disarm(string why) { power.Abort(); Armed(null); _engine.ForgetSteps(); _armedFor = null; _trayAt = null; _byUser = false; _refused = false; log(why); }
    public void Quit() { if (_armedFor is not null || _byUser) Disarm("برنامه بسته شد و خاموش شدن لغو شد"); CloseAlert(); }
    void CloseAlert() { _alert?.Done(); _alert = null; }
    public AlertWindow? Alert => _alert;
}
