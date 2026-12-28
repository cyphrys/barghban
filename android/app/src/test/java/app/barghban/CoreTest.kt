package app.barghban

import org.junit.Assert.*
import org.junit.Test
import java.time.Instant
import java.time.ZoneId

class CoreTest {
    private val msg = """
*برنامه خاموشی برنامه‌ریزی شده*
شرکت توزیع نیروی برق: شهرستان نمونه
منطقه/امور برق: برق منطقه1
مشترک محترم: **مونه
شناسه قبض: 12*****89
تاریخ احتمالی قطع برق: 1405/10/06
ساعت شروع قطع برق: 15:00
ساعت پایان قطع برق: 17:00
علت قطع برق: مدیریت انرژی
از صبر و شکیبایی شما سپاسگزاریم.""".trim()
    private fun p(m: String) = Parser.parse(m, "مونه")
    private fun i(s: String) = Instant.parse(s)
    private val abroad = ZoneId.of("Europe/Helsinki")
    private val o = p(msg)

    @Test fun realMessage() { assertEquals(1, o.size); assertEquals(i("2026-12-27T11:30:00Z"), o[0].start); assertEquals(i("2026-12-27T13:30:00Z"), o[0].end); assertEquals("مدیریت انرژی", o[0].reason); assertEquals("۱۳:۳۰", IranTime.local(o[0].start, abroad)); assertEquals("۱۵:۰۰", IranTime.clock(o[0].start)); assertEquals("یکشنبه ۶ دی", IranTime.longDate(o[0].start)) }
    @Test fun sameLettersInCompanyLineAreRejected() { assertTrue(p(msg.replace("**مونه", "**دیگر")).isEmpty()); assertTrue(p(msg.replace("مشترک محترم: **مونه\n", "")).isEmpty()) }
    @Test fun formats() { val st = o[0].start; for (m in listOf(msg.replace("**مونه", "****مونه"), msg.replace("*", ""), Fa.digits(msg), msg.replace('ی', 'ي').replace('ک', 'ك'), msg.replace("15:00", "\u200F15\u200E:00\u200F"), msg.replace("\n", " "), msg.replace("\n", "\r\n"), msg.replace(": 15:00", ":\n15:00"))) { val r = p(m); assertEquals(1, r.size); assertEquals(st, r[0].start); assertEquals("مدیریت انرژی", r[0].reason) } }
    @Test fun badValues() { for (m in listOf(msg.replace("1405/10/06", "1405/13/06"), msg.replace("1405/10/06", "1405/07/31"), msg.replace("15:00", "25:00"), msg.replace("15:00", "15:75"), "", "سلام", "ا".repeat(30_000))) assertTrue(p(m).isEmpty()); assertTrue(Parser.parse(msg, " ** ").isEmpty()) }
    private fun checks(from: Int, to: Int, chat: (Instant) -> List<Outage>): List<Instant> {
        val out = ArrayList<Instant>(); var known = emptyList<Outage>(); var ok = 0L
        for (d in from..to) for (m in 0 until 15 * 60) { val t = at(d, 8).plusSeconds(m * 60L); if (t >= CheckPlan.next(t, ok, known, abroad)) { out += t; known = Parser.merge(known, chat(t), t); ok = t.epochSecond } }
        return out
    }
    private fun at(d: Int, h: Int) = java.time.LocalDateTime.of(2026, 12, d, h, 0).atZone(abroad).toInstant()
    private fun b(d: Int, h: Int) = Outage(at(d, h), at(d, h + 2))
    private fun day(t: Instant) = t.atZone(abroad).dayOfMonth
    @Test fun lightChecks() {
        assertEquals(1, checks(27, 27) { listOf(b(27, 13)) }.size); assertEquals(7, checks(20, 26) { listOf(b(day(it), 13)) }.size)
        assertEquals(4, checks(20, 27) { listOf(b(day(it), 13), b(day(it) + 1, 9)) }.size); assertEquals(3, checks(20, 25) { (20..27).map { d -> b(d, 13) } }.size)
        assertEquals(listOf(8, 11, 14, 17, 20), checks(27, 27) { emptyList() }.map { it.atZone(abroad).hour }); assertEquals(1, checks(27, 28) { listOf(b(28, 9)) }.size)
        assertTrue(checks(20, 21) { listOf(b(20, 13), b(22, 13)) }.any { day(it) == 21 })
    }
    @Test fun unreadableChat() { assertFalse(Parser.unreadable(listOf(msg), "مونه")); assertFalse(Parser.unreadable(listOf(msg.replace("**مونه", "**دیگر")), "مونه")); for (m in listOf(msg.replace("ساعت شروع", "زمان آغاز"), msg.replace("مشترک محترم", "مشترک گرامی"))) assertTrue(Parser.unreadable(listOf(m), "مونه")); assertTrue(Parser.unreadable(emptyList(), "مونه")) }
    @Test fun overnightAndPairs() { p(msg.replace("15:00", "23:00").replace("17:00", "01:00"))[0].let { assertEquals(7200, it.end.epochSecond - it.start.epochSecond) }; assertEquals(2, p(msg.replace("علت قطع", "ساعت شروع قطع برق: 20:00\nساعت پایان قطع برق: 22:00\nعلت قطع")).size) }
    @Test fun summerGap() { assertEquals("۱۴:۳۰", IranTime.local(p(msg.replace("1405/10/06", "1405/04/24"))[0].start, abroad)) }
    @Test fun merge() { val now = i("2026-12-27T06:00:00Z"); val moved = p(msg.replace("15:00", "16:00").replace("17:00", "18:00")); val eve = p(msg.replace("15:00", "20:00").replace("17:00", "22:00")); assertEquals(1, Parser.merge(o, o, now).size); val both = o + moved; val one = Parser.merge(emptyList(), both, now).single(); assertEquals(moved[0].start, one.start); assertTrue(Parser.merge(listOf(one.copy(muted = true)), both, now).single().muted); assertEquals(moved[0].start, Parser.merge(o, moved, now).single().start); assertEquals(2, Parser.merge(o, eve, now).size); assertTrue(Parser.merge(listOf(o[0].copy(skipped = true, muted = true)), o, now)[0].let { it.skipped && it.muted }); assertEquals(2, Parser.merge(listOf(o[0].copy(manual = true)), moved, now).size) }
    @Test fun alarmsEveryMinute() { var t = o[0].start.minusSeconds(3600); val got = ArrayList<Int>(); while (true) { val e = Schedule.next(o, 15, t) ?: break; got += e.minute; t = e.at }; assertEquals((15 downTo 0).toList(), got); assertEquals(listOf(0), generateSequence(Schedule.next(listOf(o[0].copy(muted = true)), 15, o[0].start.minusSeconds(3600))) { Schedule.next(listOf(o[0].copy(muted = true)), 15, it.at) }.map { it.minute }.toList()); assertNull(Schedule.next(listOf(o[0].copy(skipped = true)), 15, o[0].start.minusSeconds(3600))) }
    @Test fun calendarMatchesWindows() { val lines = javaClass.getResource("/persian.txt")!!.readText().trim().lines(); assertTrue(lines.size > 840); for (l in lines) { val (y, m, g, n) = l.split(' '); assertEquals(l, java.time.LocalDate.parse(g), IranTime.toInstant(y.toInt(), m.toInt(), 1, 12, 0)!!.atOffset(java.time.ZoneOffset.ofHoursMinutes(3, 30)).toLocalDate()); assertEquals(l, n.toInt(), IranTime.daysIn(y.toInt(), m.toInt())); assertEquals(l, Triple(y.toInt(), m.toInt(), n.toInt()), IranTime.date(IranTime.toInstant(y.toInt(), m.toInt(), n.toInt(), 23, 59)!!)) } }
    @Test fun addressLock() { assertTrue(Bale.allowed("https://web.bale.ai/chat?uid=1")); for (u in listOf("http://web.bale.ai/", "https://web.bale.ai.evil.com/", "https://web.bale.ai@evil.com/", "https://x@web.bale.ai/", "https://web.bale.ai:444/", "file:///x", "javascript:alert(1)", "", null)) assertFalse("$u", Bale.allowed(u)); assertEquals("https://web.bale.ai/", Bale.address("1&x=2")) }
}
