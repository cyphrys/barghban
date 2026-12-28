namespace BarghBan.Core;

public enum Phase { Off, Clear, Upcoming, Warning, Closing, Forcing, Outage }

public sealed record Plan(int WarnMinutes = 15, int CloseMinutes = 9, int ForceMinutes = 5,
    bool AutoShutdown = true)
{
    /// Keeps the order warn > close > force whatever was typed or read from disk.
    public Plan Safe()
    {
        var force = Math.Clamp(ForceMinutes, 1, 15);
        var close = Math.Clamp(CloseMinutes, force + 1, 30);
        return this with { ForceMinutes = force, CloseMinutes = close, WarnMinutes = Math.Clamp(WarnMinutes, close, 120) };
    }
}

public sealed record Decision(Phase Phase, Outage? Outage, TimeSpan Left, int? ReminderMinute = null,
    bool AskAppsToClose = false, bool Force = false, DateTimeOffset? CloseAt = null, DateTimeOffset? ForceAt = null);

/// Pure decisions from the clock. It performs nothing; the app carries the result out.
public sealed class Engine
{
    /// If the PC starts or wakes late, the user always gets this long to see the warning first.
    public static readonly TimeSpan Grace = TimeSpan.FromSeconds(60);
    static readonly TimeSpan SleepGap = TimeSpan.FromSeconds(90);
    DateTimeOffset? _last, _awakeSince, _since; string? _sinceId; Plan? _sincePlan;
    readonly HashSet<string> _done = [];

    bool Once(string key) => _done.Add(key);
    /// After a cancel: if the user turns shutdown on again, the closing steps start over. Reminders already shown are not repeated.
    public void ForgetSteps() => _done.RemoveWhere(k => k.EndsWith(":close") || k.EndsWith(":force"));

    /// When this outage first became one that may shut the PC down. New, moved, re-enabled or re-planned outages start again, so they get the full grace too.
    void Track(DateTimeOffset now, Outage? next, Plan plan)
    {
        if (next is null || next.KeepOn || !plan.AutoShutdown) { _since = null; return; }
        if (_since is null || _sinceId != next.Id || _sincePlan != plan) { _since = now; _sinceId = next.Id; _sincePlan = plan; }
    }

    public Decision Tick(DateTimeOffset now, bool enabled, Plan plan, IReadOnlyList<Outage> outages)
    {
        if (_last is null || now - _last > SleepGap || now < _last - SleepGap) _awakeSince = now;
        _last = now;
        if (!enabled) { _since = null; return new(Phase.Off, null, TimeSpan.Zero); }
        plan = plan.Safe();

        var current = outages.FirstOrDefault(o => !o.Skipped && o.Start <= now && now < o.End);
        var next = outages.Where(o => !o.Skipped && o.Start > now).MinBy(o => o.Start);
        Track(now, next, plan);
        // Power still on at (or after) the start time: never shut down from here on.
        if (current is not null && (next is null || next.Start - now > TimeSpan.FromMinutes(plan.WarnMinutes)))
            return new(Phase.Outage, current, current.End - now);
        if (next is null) return new(Phase.Clear, null, TimeSpan.Zero);

        var left = next.Start - now;
        if (left > TimeSpan.FromMinutes(plan.WarnMinutes)) return new(Phase.Upcoming, next, left);

        var minute = (int)Math.Ceiling(left.TotalMinutes);
        int? reminder = Once($"{next.Id}:r{minute}") ? minute : null;
        if (!plan.AutoShutdown || next.KeepOn) return new(Phase.Warning, next, left, reminder);

        var earliest = Max(_awakeSince!.Value, _since!.Value) + Grace;
        var closeAt = Max(next.Start.AddMinutes(-plan.CloseMinutes), earliest);
        var forceAt = Max(next.Start.AddMinutes(-plan.ForceMinutes), closeAt.AddSeconds(30));
        // Too late to do it properly before the power goes: only warn.
        var possible = forceAt < next.Start;
        if (!possible || now < closeAt) return new(Phase.Warning, next, left, reminder, CloseAt: possible ? closeAt : null, ForceAt: possible ? forceAt : null);
        if (now >= forceAt)
            return new(Phase.Forcing, next, left, reminder, Force: Once($"{next.Id}:force"), CloseAt: closeAt, ForceAt: forceAt);
        return new(Phase.Closing, next, left, reminder, AskAppsToClose: Once($"{next.Id}:close"), CloseAt: closeAt, ForceAt: forceAt);
    }
    static DateTimeOffset Max(DateTimeOffset a, DateTimeOffset b) => a > b ? a : b;
}
