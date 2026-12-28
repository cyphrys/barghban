package app.barghban

import java.time.Instant
import java.time.LocalDate
import java.time.ZoneId
import java.time.ZoneOffset

object Fa {
    /** Latin digits, Persian letter forms, no invisible direction marks. */
    fun normalize(s: String) = buildString(s.length) {
        for (c in s) when (c) {
            in '۰'..'۹' -> append('0' + (c - '۰')); in '٠'..'٩' -> append('0' + (c - '٠'))
            'ي', 'ى' -> append('ی'); 'ك' -> append('ک'); '：' -> append(':'); '\u00A0' -> append(' ')
            '\u200C', '\u200E', '\u200F', '\u061C', '\uFEFF', in '\u202A'..'\u202E', in '\u2066'..'\u2069' -> {}
            else -> append(c)
        }
    }
    fun digits(s: String) = String(CharArray(s.length) { if (s[it] in '0'..'9') '۰' + (s[it] - '0') else s[it] })
    fun digits(n: Int) = digits(n.toString())
    fun span(minutes: Long): String { val h = (minutes / 60).toInt(); val m = (minutes % 60).toInt(); return if (h > 0) "${digits(h)} ساعت" + (if (m > 0) " و ${digits(m)} دقیقه" else "") else "${digits(maxOf(1, m))} دقیقه" }
}

/** Bot messages are always Iran wall time: UTC+3:30 all year since 2022. */
object IranTime {
    private val offset = ZoneOffset.ofHoursMinutes(3, 30)
    private val months = listOf("فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور", "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند")
    private val days = listOf("دوشنبه", "سه‌شنبه", "چهارشنبه", "پنجشنبه", "جمعه", "شنبه", "یکشنبه")
    /** Leap years of the 33-year cycle, which matches the official calendar for 1400 to 1470 (checked against Windows' calendar in the tests). */
    fun leap(y: Int) = (y % 33) in setOf(1, 5, 9, 13, 17, 22, 26, 30)
    fun daysIn(y: Int, m: Int) = if (m <= 6) 31 else if (m <= 11) 30 else if (leap(y)) 30 else 29
    fun firstDay(y: Int): LocalDate { var d = LocalDate.of(2021, 3, 21).toEpochDay(); for (i in 1400 until y) d += if (leap(i)) 366 else 365; return LocalDate.ofEpochDay(d) }
    fun toInstant(y: Int, m: Int, d: Int, h: Int, min: Int): Instant? {
        if (y !in 1400..1470 || m !in 1..12 || d < 1 || d > daysIn(y, m) || min !in 0..59 || h !in 0..24 || (h == 24 && min != 0)) return null
        val day = firstDay(y).toEpochDay() + (if (m <= 7) (m - 1) * 31 else 186 + (m - 7) * 30) + d - 1
        return LocalDate.ofEpochDay(day).atStartOfDay().plusMinutes(h * 60L + min).toInstant(offset)
    }
    fun date(t: Instant): Triple<Int, Int, Int> {
        val g = t.atOffset(offset).toLocalDate(); var y = 1400; while (y < 1471 && !g.isBefore(firstDay(y + 1))) y++
        var n = (g.toEpochDay() - firstDay(y).toEpochDay()).toInt(); var m = 1; while (m < 12 && n >= daysIn(y, m)) { n -= daysIn(y, m); m++ }
        return Triple(y, m, n + 1)
    }
    fun longDate(t: Instant): String { val (_, m, d) = date(t); return "${days[t.atOffset(offset).dayOfWeek.value - 1]} ${Fa.digits(d)} ${months[m - 1]}" }
    fun clock(t: Instant) = t.atOffset(offset).let { Fa.digits("%02d:%02d".format(java.util.Locale.ROOT, it.hour, it.minute)) }
    /** True when the phone already runs on Iran time, so one clock is enough on screen. */
    fun sameClock(t: Instant, z: ZoneId = ZoneId.systemDefault()) = z.rules.getOffset(t) == offset
    fun local(t: Instant, z: ZoneId = ZoneId.systemDefault()) = t.atZone(z).let { Fa.digits("%02d:%02d".format(java.util.Locale.ROOT, it.hour, it.minute)) }
}

data class Outage(val start: Instant, val end: Instant, val manual: Boolean = false, val reason: String = "", val skipped: Boolean = false, val muted: Boolean = false) {
    val id get() = start.epochSecond / 60
    fun overlaps(o: Outage) = start < o.end && o.start < end
}

object Parser {
    private val name = Regex("""مشترک\s*محترم\s*:\s*([^\n]+)""")
    private val date = Regex("""تاریخ[^\n:]*قطع\s*برق\s*:\s*([0-9]{4})\s*[/\-.]\s*([0-9]{1,2})\s*[/\-.]\s*([0-9]{1,2})""")
    private val from = Regex("""ساعت\s*شروع[^\n:]*:\s*([0-9]{1,2})\s*:\s*([0-9]{2})""")
    private val to = Regex("""ساعت\s*پایان[^\n:]*:\s*([0-9]{1,2})\s*:\s*([0-9]{2})""")
    private val why = Regex("""علت\s*قطع\s*برق\s*:\s*([^\n]+)""")
    private val labels = Regex("""(مشترک\s*محترم\s*:|شناسه\s*قبض\s*:|تاریخ[^\n:]{0,20}قطع\s*برق\s*:|ساعت\s*شروع|ساعت\s*پایان|علت\s*قطع\s*برق\s*:|از\s*صبر\s*و)""")
    private fun clean(s: String) = Fa.normalize(s).replace("*", "").replace("…", "").trim(' ', '\r', '\t', '.', '،')

    /** The name must match on the subscriber line itself; the company line contains the same letters and must never count. */
    fun parse(message: String, nameEnding: String): List<Outage> {
        val want = clean(nameEnding)
        if (message.isBlank() || message.length > 20_000 || want.isEmpty()) return emptyList()
        val t = labels.replace(Fa.normalize(message)) { "\n" + it.value }; val names = name.findAll(t).toList(); val out = ArrayList<Outage>()
        names.forEachIndexed { i, n ->
            if (!clean(n.groupValues[1]).endsWith(want)) return@forEachIndexed
            val block = t.substring(n.range.first, names.getOrNull(i + 1)?.range?.first ?: t.length); val dates = date.findAll(block).toList()
            val reason = why.find(block)?.groupValues?.get(1)?.trim(' ', '*', '\r').orEmpty()
            dates.forEachIndexed inner@{ k, d ->
                val part = block.substring(d.range.first, dates.getOrNull(k + 1)?.range?.first ?: block.length)
                val a = from.findAll(part).toList(); val b = to.findAll(part).toList(); if (a.size != b.size) return@inner
                fun at(m: MatchResult) = IranTime.toInstant(d.groupValues[1].toInt(), d.groupValues[2].toInt(), d.groupValues[3].toInt(), m.groupValues[1].toInt(), m.groupValues[2].toInt())
                for (j in a.indices) {
                    val s = at(a[j]) ?: continue; var e = at(b[j]) ?: continue
                    if (e <= s) e = e.plusSeconds(86_400); if (e.epochSecond - s.epochSecond > 16 * 3600) continue
                    out += Outage(s, e, reason = reason)
                }
            }
        }
        return out
    }
    private val anyDate = Regex("""[0-9]{4}\s*[/\-.]\s*[0-9]{1,2}\s*[/\-.]\s*[0-9]{1,2}""")
    /** The chat opened but its newest notice could not be understood, so "no outage" would be a guess. */
    fun unreadable(texts: List<String>, nameEnding: String): Boolean {
        if (texts.isEmpty()) return true
        for (t in texts.asReversed()) {
            if (parse(t, nameEnding).isNotEmpty()) return false
            val n = Fa.normalize(t); val m = name.find(n)
            if (if (m != null) clean(m.groupValues[1]).endsWith(clean(nameEnding)) else anyDate.containsMatchIn(n)) return true
        }
        return false
    }
    /** A newer message replaces a coming outage it overlaps; separate times on one day are both kept. */
    fun merge(known: List<Outage>, incoming: List<Outage>, now: Instant): List<Outage> {
        val fresh = ArrayList<Outage>(); for (n in incoming) { fresh.removeAll { it.manual == n.manual && it.overlaps(n) }; fresh += n } // old and corrected notice are both still in the chat
        val list = known.toMutableList()
        for (n in fresh) {
            val i = list.indexOfFirst { it.id == n.id }
            if (i >= 0) { if (!list[i].manual || n.manual) list[i] = n.copy(skipped = list[i].skipped, muted = list[i].muted); continue }
            list.removeAll { !it.manual && !n.manual && it.start > now && it.overlaps(n) }; list += n
        }
        return list.sortedBy { it.start }
    }
}

/** When Bale may be opened again. One good check is enough for every day it already covers, two days at most. */
object CheckPlan {
    fun next(now: Instant, lastOk: Long, outages: List<Outage>, z: ZoneId = ZoneId.systemDefault()): Instant {
        val ok = Instant.ofEpochSecond(lastOk); if (lastOk <= 0 || ok > now.plusSeconds(60)) return Instant.EPOCH
        fun day(t: Instant) = t.atZone(z).toLocalDate()
        fun known(d: LocalDate) = outages.any { !it.manual && day(it.start) == d }
        var d = day(now); if (!known(d) && day(ok) == d && known(d.plusDays(1))) d = d.plusDays(1)
        if (!known(d)) return ok.plusSeconds(3 * 3600)
        while (known(d)) d = d.plusDays(1)
        return minOf(d, day(ok).plusDays(2)).atStartOfDay(z).toInstant()
    }
}

/** What the phone must do next. Pure, so it can be tested without a phone. */
object Schedule {
    data class Event(val at: Instant, val outage: Outage, val minute: Int) // minute 0 = the outage ends
    fun next(outages: List<Outage>, warn: Int, now: Instant): Event? = outages.filter { !it.skipped }.flatMap { o ->
        (if (o.muted) emptyList() else (warn downTo 1).map { Event(o.start.minusSeconds(it * 60L), o, it) }) + Event(o.end, o, 0)
    }.filter { it.at > now }.minByOrNull { it.at }
    fun coming(outages: List<Outage>, now: Instant) = outages.filter { !it.skipped && it.end > now }.minByOrNull { it.start }
}
