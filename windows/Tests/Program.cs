using BarghBan.Core;
int pass = 0, fail = 0;
void Check(string name, bool ok) { if (ok) pass++; else { fail++; Console.WriteLine("FAIL " + name); } }
const string Msg = """
*برنامه خاموشی برنامه‌ریزی شده*
برنامه خاموشی‌ها
خاموشی برنامه‌ریزی شده
شرکت توزیع نیروی برق: شهرستان نمونه
منطقه/امور برق: برق منطقه1
با سلام و احترام
مشترک محترم: **مونه
شناسه قبض: 12*****89
تاریخ احتمالی قطع برق: 1405/10/06
ساعت شروع قطع برق: 15:00
ساعت پایان قطع برق: 17:00
علت قطع برق: مدیریت انرژی
از صبر و شکیبایی شما سپاسگزاریم.
برای مشاهده و دریافت برنامه خاموشی‌های خود به سامانه برق من مراجعه نمایید.
""";
DateTimeOffset U(string s) => DateTimeOffset.Parse(s + "Z", System.Globalization.CultureInfo.InvariantCulture);
var abroad = TimeZoneInfo.FindSystemTimeZoneById("Europe/Helsinki");
List<Outage> P(string m) => MessageParser.Parse(m, "مونه");

// --- reader
var o = P(Msg);
Check("real message: one outage", o.Count == 1);
Check("15:00 Iran = 11:30 UTC", o[0].Start == U("2026-12-27T11:30:00") && o[0].End == U("2026-12-27T13:30:00"));
Check("winter: 13:30 at UTC+2", IranTime.LocalClock(o[0].Start, abroad) == "۱۳:۳۰");
Check("still shows 15:00 Iran", IranTime.Clock(o[0].Start) == "۱۵:۰۰");
Check("date text", IranTime.LongDate(o[0].Start) == "یکشنبه ۶ دی");
Check("bill and reason", o[0].Bill == "12*****89" && o[0].Reason == "مدیریت انرژی");
Check("other subscriber, same letters in the company line: rejected", P(Msg.Replace("**مونه", "**دیگر")).Count == 0);
Check("missing name line: rejected", P(Msg.Replace("مشترک محترم: **مونه\n", "").Replace("مشترک محترم: **مونه\r\n", "")).Count == 0);
Check("four stars", P(Msg.Replace("**مونه", "****مونه")).Count == 1);
Check("stars eaten by bold formatting", P(Msg.Replace("*", "")).Count == 1);
Check("Persian digits", P(Fa.Digits(Msg)).SequenceEqual(o.Select(x => x with { Bill = "12*****89" })));
Check("Arabic digits and letters", P(new string(Msg.Select(c => c is >= '0' and <= '9' ? (char)('٠' + (c - '0')) : c == 'ی' ? 'ي' : c == 'ک' ? 'ك' : c).ToArray())).Count == 1);
Check("direction marks", P(Msg.Replace("15:00", "\u200F15\u200E:00\u200F")).Count == 1);
Check("no line breaks at all", P(Msg.Replace("\r", "").Replace("\n", " ")) is [var flat] && flat.Start == o[0].Start && flat.End == o[0].End);
Check("CRLF", P(Msg.Replace("\r", "").Replace("\n", "\r\n")).Count == 1);
Check("label and value on separate lines", P(Msg.Replace(": 1405", ":\n1405").Replace(": 15:00", ":\n15:00")).Count == 1);
Check("overnight", P(Msg.Replace("15:00", "23:00").Replace("17:00", "01:00")) is [var n] && n.End - n.Start == TimeSpan.FromHours(2));
Check("ends 24:00", P(Msg.Replace("15:00", "22:00").Replace("17:00", "24:00")) is [var m24] && m24.End - m24.Start == TimeSpan.FromHours(2));
Check("bad month", P(Msg.Replace("1405/10/06", "1405/13/06")).Count == 0);
Check("bad day", P(Msg.Replace("1405/10/06", "1405/07/31")).Count == 0);
Check("bad hour", P(Msg.Replace("15:00", "25:00")).Count == 0);
Check("bad minute", P(Msg.Replace("15:00", "15:75")).Count == 0);
Check("empty, junk, huge", P("").Count + P("سلام").Count + P(new string('ا', 30_000)).Count == 0);
Check("empty name filter matches nothing", MessageParser.Parse(Msg, " ** ").Count == 0);
Check("two subscribers in one text: only mine", P(Msg.Replace("**مونه", "**دیگر").Replace("15:00", "09:00").Replace("17:00", "11:00") + "\n" + Msg) is [var mine] && mine.Start == o[0].Start);
Check("two time pairs in one message", P(Msg.Replace("علت قطع", "ساعت شروع قطع برق: 20:00\nساعت پایان قطع برق: 22:00\nعلت قطع")).Count == 2);
var summer = P(Msg.Replace("1405/10/06", "1405/04/24"));
Check("summer: gap to UTC+3 is 30 min", IranTime.LocalClock(summer[0].Start, abroad) == "۱۴:۳۰");
Check("European clock-change day (28 Mar 2027)", IranTime.TryToUtc(1406, 1, 8, 15, 0, out var dst) && IranTime.LocalClock(dst, abroad) == "۱۴:۳۰");
Check("30 Esfand only in leap year", IranTime.TryToUtc(1403, 12, 30, 1, 0, out _) && !IranTime.TryToUtc(1405, 12, 30, 1, 0, out _));

// --- many wordings, shared with the Android tests
var samples = new StreamReader(typeof(Program).Assembly.GetManifestResourceStream("messages.txt")!).ReadToEnd().Replace("\r", "");
foreach (var part in samples.Split("\n### ").Skip(1))
{
    var cut = part.IndexOf('\n'); var head = part[..cut].Split('|').Select(x => x.Trim()).ToArray(); var body = part[(cut + 1)..].Trim();
    var want = head[2].Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(x =>
    {
        var v = System.Text.RegularExpressions.Regex.Matches(x, "[0-9]+").Select(y => int.Parse(y.Value)).ToArray(); IranTime.TryToUtc(v[0], v[1], v[2], 0, 0, out var day);
        return (day.AddHours(v[3]).AddMinutes(v[4]), day.AddHours(v[5]).AddMinutes(v[6]));
    }).ToList();
    List<(DateTimeOffset, DateTimeOffset)> Got(string m) => MessageParser.Parse(m, head[1]).Select(x => (x.Start, x.End)).ToList();
    Check("wording: " + head[0] + " -> " + string.Join(", ", Got(body)), Got(body).SequenceEqual(want));
    Check("wording in Persian digits: " + head[0], Got(Fa.Digits(body)).SequenceEqual(want));
}

// --- merge
var now = U("2026-12-27T06:00:00");
var moved = P(Msg.Replace("15:00", "16:00").Replace("17:00", "18:00"));
var evening = P(Msg.Replace("15:00", "20:00").Replace("17:00", "22:00"));
Check("same message twice", MessageParser.Merge(o, o, now).Count == 1);
Check("moved outage replaces", MessageParser.Merge(o, moved, now) is [var mv] && mv.Start == moved[0].Start);
Check("second outage same day kept", MessageParser.Merge(o, evening, now).Count == 2);
Check("skip choice survives re-read", MessageParser.Merge([o[0] with { Skipped = true, KeepOn = true }], o, now)[0] is { Skipped: true, KeepOn: true });
var both = o.Concat(moved).ToList(); var chosen = MessageParser.Merge([], both, now); Check("old and moved notice together: only the moved one", chosen is [var c1] && c1.Start == moved[0].Start);
Check("choice on a moved outage survives re-reads", MessageParser.Merge([chosen[0] with { KeepOn = true }], both, now) is [{ KeepOn: true }]);
Check("manual entry not erased by bot", MessageParser.Merge([o[0] with { Source = OutageSource.Manual }], moved, now).Count == 2);

// --- engine: run whole days second by second
var plan = new Plan(); var start = o[0].Start;
(List<int> rem, DateTimeOffset? close, DateTimeOffset? force, int forceCount) Run(DateTimeOffset from, IReadOnlyList<Outage> list, Plan p, bool on = true, int step = 1)
{
    var e = new Engine(); List<int> r = []; DateTimeOffset? a = null, f = null; int fc = 0;
    for (var t = from; t < start.AddMinutes(5); t = t.AddSeconds(step))
    {
        var d = e.Tick(t, on, p, list);
        if (d.ReminderMinute is int m) r.Add(m);
        if (d.AskAppsToClose) a ??= t; if (d.Force) { f ??= t; fc++; }
    }
    return (r, a, f, fc);
}
var full = Run(start.AddMinutes(-30), o, plan);
Check("15 reminders, one per minute, 15 to 1", full.rem.SequenceEqual(Enumerable.Range(1, 15).Reverse()));
Check("close at 9, shutdown at 5", full.close == start.AddMinutes(-9) && full.force == start.AddMinutes(-5));
Check("force fires once", full.forceCount == 1);
var slow = Run(start.AddMinutes(-30), o, plan, step: 7);
Check("slow ticks lose nothing", slow.rem.Count == 15 && slow.close is not null && slow.force is not null);
var off = Run(start.AddMinutes(-30), o, plan, on: false);
Check("master switch off: nothing happens", off.rem.Count == 0 && off.close is null && off.force is null);
var skip = Run(start.AddMinutes(-30), [o[0] with { Skipped = true }], plan);
Check("skipped outage: nothing happens", skip.rem.Count == 0 && skip.close is null && skip.force is null);
var keep = Run(start.AddMinutes(-30), [o[0] with { KeepOn = true }], plan);
Check("keep-on: reminders only", keep.rem.Count == 15 && keep.close is null && keep.force is null);
var noAuto = Run(start.AddMinutes(-30), o, plan with { AutoShutdown = false });
Check("auto shutdown off: reminders only", noAuto.rem.Count == 15 && noAuto.close is null && noAuto.force is null);
var late = Run(start.AddMinutes(-4), o, plan);
Check("start 4 min before: 60 s grace first", late.close == start.AddMinutes(-3) && late.force == start.AddSeconds(-150));
var late90 = Run(start.AddSeconds(-90), o, plan);
Check("start 90 s before: too late to close properly, warns only", late90.rem.Count >= 1 && late90.close is null && late90.force is null);
foreach (var lead in new[] { 30, 80, 100, 200, 290 })
{   // the app has been running for long; the outage becomes known, or is switched on, only now
    foreach (var how in new[] { "found", "enabled", "keep-on undone" })
    {
        var e = new Engine(); DateTimeOffset? cl = null, fo = null; var known = start.AddSeconds(-lead);
        for (var t = start.AddMinutes(-20); t < start.AddMinutes(1); t = t.AddSeconds(1))
        {
            var yes = t >= known; var d = e.Tick(t, how != "enabled" || yes, plan, how == "found" && !yes ? [] : how == "keep-on undone" && !yes ? [o[0] with { KeepOn = true }] : o);
            if (d.AskAppsToClose) cl ??= t; if (d.Force) fo ??= t;
        }
        var fine = lead < 91 ? cl is null && fo is null : cl >= known.AddSeconds(60) && fo >= cl.Value.AddSeconds(30) && fo < start;
        Check($"{how} {lead} s before: 60 s warning, 30 s to save, or warning only", fine);
    }
}
Check("readable chat", !MessageParser.Unreadable([Msg], "مونه"));
Check("only another subscriber is not an error", !MessageParser.Unreadable([Msg.Replace("**مونه", "**دیگر")], "مونه"));
Check("another time label is read too", !MessageParser.Unreadable([Msg.Replace("ساعت شروع", "زمان آغاز")], "مونه") && P(Msg.Replace("ساعت شروع", "زمان آغاز")).SequenceEqual(o));
Check("times nobody can read are an error", MessageParser.Unreadable([Msg.Replace("15:00", "سه").Replace("17:00", "پنج")], "مونه"));
Check("another name label is read too", P(Msg.Replace("مشترک محترم", "مشترک گرامی")).SequenceEqual(o));
Check("a chat without notices is not an error", !MessageParser.Unreadable([], "مونه") && !MessageParser.OnlyOthers([], "مونه"));
var other = Msg.Replace("**مونه", "**دیگر").Replace("12*****89", "55*****10");
Check("a general announcement is not an error", !MessageParser.Unreadable([Msg, "اطلاعیه: خاموشی‌ها از تاریخ 1405/10/06 کمتر می‌شود. ساعت کاری تغییر نکرد."], "مونه"));
Check("a name that fits nobody is reported", MessageParser.OnlyOthers([Msg, other], "شهرستان") && !MessageParser.OnlyOthers([Msg, other], "مونه"));
Check("the chat offers its subscribers, newest first", MessageParser.People([Msg, other, Msg]) is [{ Entry: "**مونه" }, { Entry: "**دیگر" }]);
Check("same name twice: offered by bill", MessageParser.People([Msg, Msg.Replace("12*****89", "77*****31")]) is [{ Entry: "77*****31" }, { Entry: "12*****89" }]);
Check("every offered choice finds its own notice only", new[] { Msg, other, Msg.Replace("12*****89", "77*****31") } is var chat3 && MessageParser.People(chat3).All(p => chat3.Count(t => MessageParser.Parse(t, p.Entry).Count > 0) == 1));
Check("no name at all: the whole chat is offered", MessageParser.People(["قطع برق 1405/10/06 ساعت 15:00 تا 17:00"]) is [{ Entry: Who.All }]);
Check("two homes cut at overlapping times: both kept", MessageParser.Merge(MessageParser.Parse(Msg, "*"), MessageParser.Parse(other.Replace("15:00", "16:00").Replace("17:00", "18:00"), "*"), now).Count == 2);
Check("pasted text counts under any name", MessageParser.ParsePasted(other, "مونه").Count == 1 && MessageParser.ParsePasted("1405/10/06 15:00 17:00", "").Count == 1 && MessageParser.ParsePasted(Msg + "\n" + other.Replace("15:00", "09:00").Replace("17:00", "11:00"), "مونه") is [var pm] && pm.Start == o[0].Start);
Check("typed names are tidied", Who.Clean(" ****مونه ") == "مونه" && Who.Clean("*") == "" && Who.Clean("م") == "" && Who.Clean("12") == "" && Who.Clean("مونه, دیگر") == "مونه، دیگر");
var rnd = new Random(7); var bits = new[] { "قطع برق", "خاموشی", "1405/10/06", "15:00", "تا", "ساعت", "شروع", "پایان", ":", "-", "و", "مشترک محترم:", "**", "مونه", "\n", " ", "6 دی", "99:99", "٫", "\ud800", "🔌", "نام", "12", "." };
var clock = System.Diagnostics.Stopwatch.StartNew(); var sane = true;
for (var i = 0; i < 20_000; i++) { var junk = string.Concat(Enumerable.Range(0, rnd.Next(1, 40)).Select(_ => bits[rnd.Next(bits.Length)])); foreach (var x in MessageParser.Parse(junk, "*").Concat(MessageParser.ParsePasted(junk, "مونه"))) sane &= x.End > x.Start && x.End - x.Start <= TimeSpan.FromHours(16); MessageParser.Unreadable([junk], "مونه"); MessageParser.People([junk]); }
Check($"20,000 scrambled messages: no crash, no absurd outage ({clock.ElapsedMilliseconds} ms)", sane);
clock.Restart(); foreach (var s in new[] { " ", "1", "ساعت ", "مشترک ", "15:00 ", "*", "قطع\n" }) MessageParser.Parse("قطع " + string.Concat(Enumerable.Repeat(s, 19_000 / s.Length)), "*"); Check($"huge repetitive text stays quick ({clock.ElapsedMilliseconds} ms)", clock.ElapsedMilliseconds < 4000);
var late50 = Run(start.AddSeconds(-50), o, plan);
Check("start 50 s before: warns, never shuts down", late50.rem.Count >= 1 && late50.close is null && late50.force is null);
var during = Run(start.AddSeconds(10), o, plan);
Check("start during outage: no alert, no shutdown", during.rem.Count == 0 && during.close is null && during.force is null);
{   // PC sleeps from T-20 to T-4
    var e = new Engine(); e.Tick(start.AddMinutes(-20), true, plan, o);
    var w = e.Tick(start.AddMinutes(-4), true, plan, o);
    Check("wake at 4 min: warning, not instant close", w.Phase == Phase.Warning && !w.AskAppsToClose);
}
{   // cancelled during closing
    var e = new Engine(); for (var t = start.AddMinutes(-16); t < start.AddMinutes(-7); t = t.AddSeconds(1)) e.Tick(t, true, plan, o);
    bool any = false; for (var t = start.AddMinutes(-7); t < start; t = t.AddSeconds(1)) { var d = e.Tick(t, true, plan, [o[0] with { KeepOn = true }]); any |= d.Force || d.AskAppsToClose || d.Phase is Phase.Closing or Phase.Forcing; }
    Check("cancel during closing stops force", !any);
}
var two = MessageParser.Merge(o, evening, now); var e2 = new Engine(); var closes = 0; var rems = 0;
for (var t = start.AddHours(-1); t < start.AddHours(8); t = t.AddSeconds(1)) { var d = e2.Tick(t, true, plan, two); if (d.AskAppsToClose) closes++; if (d.ReminderMinute is not null) rems++; }
Check("two outages in a day: both handled", closes == 2 && rems == 30);
var back = P(Msg.Replace("15:00", "17:05").Replace("17:00", "19:00")); var b2 = new Engine(); var bw = 0;
for (var t = start; t < start.AddHours(3); t = t.AddSeconds(1)) if (b2.Tick(t, true, plan, [o[0], back[0]]).ReminderMinute is not null) bw++;
Check("next outage 5 min after this one still warned", bw == 15);
var silly = new Plan(1, 0, 9).Safe();
Check("nonsense settings are put in order", silly.WarnMinutes >= silly.CloseMinutes && silly.CloseMinutes > silly.ForceMinutes && silly.ForceMinutes >= 1);
// --- how often Bale is opened: simulate days, PC on from 08:00 to 23:00, two hours ahead of UTC
{
    var tz = TimeZoneInfo.FindSystemTimeZoneById("Europe/Helsinki"); DateTimeOffset T(int day, int h, int m = 0) => new(new DateTime(2026, 12, day, h, m, 0), TimeSpan.FromHours(2));
    Outage B(int day, int h) => new() { Start = T(day, h), End = T(day, h + 2) };
    List<DateTimeOffset> Sim(int from, int to, Func<DateTimeOffset, List<Outage>> chat)
    {
        List<DateTimeOffset> checks = []; List<Outage> known = []; DateTimeOffset? ok = null;
        for (var d = from; d <= to; d++) for (var t = T(d, 8); t < T(d, 23); t = t.AddMinutes(1))
            if (t >= CheckPlan.Next(t, ok, known, tz)) { checks.Add(t); known = MessageParser.Merge(known, chat(t), t); ok = t; }
        return checks;
    }
    Check("today's notice found: one check that day", Sim(27, 27, _ => [B(27, 13)]).Count == 1);
    Check("a notice each morning: one check a day", Sim(20, 26, t => [B(t.Day, 13)]).Count == 7);
    Check("two days in one notice: one check in two days", Sim(20, 27, t => [B(t.Day, 13), B(t.Day + 1, 9)]).Count == 4);
    Check("a whole week in the chat: still looks every two days", Sim(20, 25, _ => Enumerable.Range(20, 8).Select(d => B(d, 13)).ToList()).Count == 3);
    Check("nothing yet: 08, 11, 14, 17, 20", Sim(27, 27, _ => []).Select(t => t.ToOffset(TimeSpan.FromHours(2)).Hour).SequenceEqual([8, 11, 14, 17, 20]));
    Check("notice arrives 12:30: found at 14, then quiet", Sim(27, 27, t => t < T(27, 12, 30) ? [] : [B(27, 18)]).SequenceEqual([T(27, 8), T(27, 11), T(27, 14)]));
    Check("only tomorrow known: quiet today and tomorrow", Sim(27, 28, _ => [B(28, 9)]).Count == 1);
    Check("gap day is not skipped", Sim(20, 21, _ => [B(20, 13), B(22, 13)]).Any(t => t >= T(21, 0)));
    Check("own entry does not stop the reading", CheckPlan.Next(T(27, 12), T(27, 8), [B(27, 13) with { Source = OutageSource.Manual }], tz) == T(27, 11));
    Check("clock set back: checks again", CheckPlan.Next(T(27, 8), T(28, 8), [B(27, 13)], tz) == DateTimeOffset.MinValue);
}
Console.WriteLine($"{pass} passed, {fail} failed"); return fail == 0 ? 0 : 1;
