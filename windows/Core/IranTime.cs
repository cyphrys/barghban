using System.Globalization;
namespace BarghBan.Core;

/// Bot messages are always in Iran wall time. Iran has had no summer time since 2022, so the offset is fixed;
/// Windows' own Iran zone data can be outdated and is deliberately not used.
public static class IranTime
{
    public static readonly TimeSpan Offset = new(3, 30, 0);
    static readonly PersianCalendar Cal = new();
    static readonly string[] Months = ["فروردین","اردیبهشت","خرداد","تیر","مرداد","شهریور","مهر","آبان","آذر","دی","بهمن","اسفند"];
    static readonly string[] Days = ["یکشنبه","دوشنبه","سه‌شنبه","چهارشنبه","پنجشنبه","جمعه","شنبه"];

    public static bool TryToUtc(int y, int m, int d, int hour, int minute, out DateTimeOffset utc)
    {
        utc = default;
        var west = y is >= 2021 and <= 2100; if (!(west || y is >= 1400 and <= 1500) || m is < 1 or > 12 || d < 1 || d > (west ? DateTime.DaysInMonth(y, m) : Cal.GetDaysInMonth(y, m))) return false;
        if (minute is < 0 or > 59 || hour is < 0 or > 24 || (hour == 24 && minute != 0)) return false;
        var wall = (west ? new DateTime(y, m, d) : Cal.ToDateTime(y, m, d, 0, 0, 0, 0)).AddHours(hour).AddMinutes(minute);
        utc = new DateTimeOffset(wall, Offset).ToUniversalTime();
        return true;
    }
    public static (int Y, int M, int D) PersianDate(DateTimeOffset t)
    {
        var w = t.ToOffset(Offset).DateTime;
        return (Cal.GetYear(w), Cal.GetMonth(w), Cal.GetDayOfMonth(w));
    }
    public static string LongDate(DateTimeOffset t)
    {
        var (_, m, d) = PersianDate(t);
        return $"{Days[(int)t.ToOffset(Offset).DayOfWeek]} {Fa.Digits(d)} {Months[m - 1]}";
    }
    public static string Clock(DateTimeOffset t) => Fa.Digits(t.ToOffset(Offset).ToString("HH:mm", CultureInfo.InvariantCulture));
    /// The clock the user lives by. Only read, never changed on the PC.
    public static TimeZoneInfo Zone { get; set; } = TimeZoneInfo.Local;
    public static DateTimeOffset ToLocal(DateTimeOffset t) => TimeZoneInfo.ConvertTime(t, Zone);
    /// True when this PC already runs on Iran time, so one clock is enough on screen.
    public static bool SameClock(DateTimeOffset t) => ToLocal(t).Offset == Offset;
    public static DateTimeOffset DayStart(DateTimeOffset t, int plusDays = 0) { var d = DateTime.SpecifyKind(ToLocal(t).Date.AddDays(plusDays), DateTimeKind.Unspecified); return new(d, Zone.GetUtcOffset(d)); }
    public static string LocalClock(DateTimeOffset t, TimeZoneInfo? z = null) =>
        Fa.Digits(TimeZoneInfo.ConvertTime(t, z ?? Zone).ToString("HH:mm", CultureInfo.InvariantCulture));
}
