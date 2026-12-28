namespace BarghBan.Core;

/// When Bale may be opened again. One good check is enough for every day it already covers, two days at most.
public static class CheckPlan
{
    public static readonly TimeSpan NothingYet = TimeSpan.FromHours(3);

    public static DateTimeOffset Next(DateTimeOffset now, DateTimeOffset? lastOk, IReadOnlyList<Outage> outages, TimeZoneInfo zone)
    {
        if (lastOk is not { } ok || ok > now.AddMinutes(1)) return DateTimeOffset.MinValue;
        DateTime Day(DateTimeOffset t) => TimeZoneInfo.ConvertTime(t, zone).Date;
        bool Known(DateTime d) => outages.Any(o => o.Source == OutageSource.Bale && Day(o.Start) == d);
        var day = Day(now);
        // Today was looked at and has none, but tomorrow is already known: today is settled too.
        if (!Known(day) && Day(ok) == day && Known(day.AddDays(1))) day = day.AddDays(1);
        if (!Known(day)) return ok + NothingYet;
        while (Known(day)) day = day.AddDays(1);
        var limit = Day(ok).AddDays(2); if (day > limit) day = limit;
        return new DateTimeOffset(day, zone.GetUtcOffset(day));
    }
}
