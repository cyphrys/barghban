package app.barghban

import java.time.Instant

/** Whose notices count. Kept as one line of text: names or bill numbers separated by commas, or "*" for every notice in the chosen chat. */
object Who {
    const val ALL = "*"
    private val mask = Regex("""\.{2,}|[•●∗⁎٭✱×…*]+""")
    private val titles = Regex("""(?<!\p{L})(?:آقای|اقای|خانم|جناب|سرکار)(?!\p{L})""")

    /** Every run of hidden letters becomes one star; spelling variants become one letter; spaces and signs go. */
    private fun squash(s: String, spaces: Boolean = false) = buildString {
        for (c in mask.replace(titles.replace(Fa.normalize(s), " "), "*")) {
            val k = when (c) { 'أ', 'إ', 'آ', 'ٱ' -> 'ا'; 'ة', 'ۀ' -> 'ه'; 'ؤ' -> 'و'; 'ئ' -> 'ی'; else -> c.lowercaseChar() }
            if (k.isLetterOrDigit()) append(k) else if (k == '*') { if (isEmpty() || last() != '*') append(k) } else if (spaces && isNotEmpty() && last() != ' ') append(' ')
        }
    }.trim()
    private fun words(s: String) = " " + squash(s, true).replace('*', ' ') + " "

    /** shown = as the bot writes it, partly hidden. typed = letters after the stars, the full name, or a name picked from the list. */
    fun fits(shown: String, typed: String): Boolean {
        val m = squash(shown); val e = squash(typed); val t = e.trim('*'); if (t.isEmpty() || m.trim('*').isEmpty()) return false
        if (m == e) return true; if ('*' in t) return false
        val seen = m.split('*').filter { it.isNotEmpty() }
        if (seen.any { it.endsWith(t) }) return true
        if (t.length >= 2 && '*' in m && m[0] != '*' && seen[0].startsWith(t)) return true
        if (t.length >= 2 && words(typed) in words(shown)) return true
        // The full name was typed: every visible piece must be in it, in order, and at the right end.
        if ('*' !in m || seen.sumOf { it.length } < 2) return false
        if (m[0] != '*' && !t.startsWith(seen[0]) || m.last() != '*' && !t.endsWith(seen.last())) return false
        var at = 0; for (f in seen) { val i = if (f == seen.last() && m.last() != '*') t.length - f.length else t.indexOf(f, at); if (i < at) return false; at = i + f.length }
        return true
    }
    private fun entries(f: String) = f.split('،', ',', '؛', ';', '\n').map { it.trim() }.filter { it.isNotEmpty() }
    fun match(filter: String, name: String, bill: String) = filter.trim() == ALL || entries(filter).any { e -> val q = squash(e)
        if (q.any { it.isLetter() }) fits(name, e) else q.count { it.isDigit() } >= 4 && bill.isNotEmpty() && (squash(bill) == q || '*' !in q && bill.any { it.isDigit() } && fits(bill, q)) }
    /** What the user typed, tidied; empty when it is too short to tell people apart. */
    fun clean(typed: String) = entries(typed).map { it.trim(' ', '*', '.', '«', '»', ':') }.filter { e -> val q = squash(e); if (q.any { it.isLetter() }) q.count { it.isLetter() } >= 2 else q.count { it.isDigit() } >= 4 }.joinToString("، ")
    /** For the screen. */
    fun show(filter: String) = if (filter.trim() == ALL) "همهٔ پیام‌های این گفت‌وگو" else filter
    fun tidy(name: String) = name.replace('،', ' ').replace(',', ' ').replace('؛', ' ').replace(';', ' ').trim()
}

/** A subscriber seen in the chat, offered to the user as a choice. Entry is what gets saved. */
data class Person(val name: String, val bill: String, val place: String, val entry: String) {
    val label get() = if (name.isEmpty() && bill.isEmpty()) "دنبال کردن پیام‌های این گفت‌وگو" else (if (name.isNotEmpty()) "\u200F$name" else "") + (if (bill.isEmpty()) "" else (if (name.isNotEmpty()) "، " else "") + "قبض \u2066$bill\u2069")
}

object Parser {
    private class Found(val outage: Outage, val name: String, val bill: String, val place: String)

    private val topic = Regex("""قطع|خاموش""")
    private val cancelled = Regex("""(?:لغو|کنسل)\s*(?:شد|گردید|می)""")
    private val service = Regex("""رفع\s*خاموشی|کد\s*(?:ره|پی)گیری|بدهی|پرداخت""")
    private val nameRx = Regex("""(?<!\p{L})(?<!شناسه\s?|شماره\s?|کد\s?|رمز\s?)(?:مشترک\s*(?:محترم|گرامی|عزیز|ارجمند)?|نام(?:\s*و\s*نام\s*خانوادگی)?(?:\s*(?:مشترک|مالک|متقاضی))?)\s*:\s*([^\n]+)|مشترک\s*(?:محترم|گرامی|عزیز|ارجمند)[ ،]+([^\n:،]*(?:[*•●×]|\.\.)[^\n:،]*)""")
    private val billRx = Regex("""(?:شناسه|شماره)\s*(?:قبض|اشتراک|مشترک)[^\n:0-9]{0,12}:?\s*([0-9*•●×]+(?:\.{2,}[0-9]+)?)""")
    private val reasonRx = Regex("""علت[^\n:]{0,24}:\s*([^\n]+)""")
    private val placeRx = Regex("""(?:شرکت\s*توزیع[^\n:]*|شهر(?:ستان)?|آدرس|نشانی)\s*:\s*([^\n]+)""")
    // Labels in order, so a page that drops line breaks still parses.
    private val labels = Regex("""((?:مشترک\s*(?:محترم|گرامی)|نام\s*مشترک)\s*:|شناسه\s*قبض|تاریخ[^\n:0-9]{0,24}:|(?:ساعت|زمان)\s*(?:شروع|پایان|آغاز|اتمام|قطع|وصل)|علت[^\n:]{0,24}:|از\s*صبر\s*و)""")
    private val notName = Regex("""^\s*(?:با\s*)?سلام|^(?:مشترک|نام|شناسه|شماره|تاریخ|ساعت|زمان|علت)[^\n]*:""")

    private const val MONTHS = "فروردین|اردیبهشت|خرداد|تیر|مرداد|امرداد|شهریور|مهر|آبان|ابان|آذر|اذر|دی|بهمن|اسفند"
    private val months = listOf(listOf("فروردین"), listOf("اردیبهشت"), listOf("خرداد"), listOf("تیر"), listOf("مرداد", "امرداد"), listOf("شهریور"), listOf("مهر"), listOf("آبان", "ابان"), listOf("آذر", "اذر"), listOf("دی"), listOf("بهمن"), listOf("اسفند"))
    private val dateRx = Regex("""(?<![0-9/.\-])(?:([0-9]{4})\s?[/\-.]\s?([0-9]{1,2})\s?[/\-.]\s?([0-9]{1,2})|([0-9]{1,2})\s?[/\-.]\s?([0-9]{1,2})\s?[/\-.]\s?([0-9]{4})|([0-9]{2})/([0-9]{1,2})/([0-9]{1,2}))(?![0-9/])|(?<![0-9:/.\-])([0-9]{1,2})\s*(?:ام\s*)?($MONTHS)(?!\p{L})(?:\s*ماه)?(?:\s*(?:سال\s*)?([0-9]{4}))?""")
    private val otherDate = Regex("""صدور|ارسال|ثبت|پرداخت|مهلت|سررسید|قرائت|بدهی|درج|تهیه|به\s*روز\s*رسانی""")

    private const val PART = """(?:\s*(صبح|بامداد|بعد\s*از\s*ظهر|ظهر|عصر|شب|ب\.ظ|ق\.ظ|[ap]m)(?!\p{L}))?"""
    private val timeRx = Regex("""(?<![0-9:/])([0-9]{1,2})\s?:\s?([0-9]{2})(?:\s?:\s?[0-9]{2})?(?![0-9:/])$PART""" +
        """|(?<=(?:ساعت|از|تا|الی|لغایت|بین|و)\s{0,3}:?\s{0,3})(?<![0-9])([0-9]{1,2})(?![0-9])(?!\s*[:/.\-]\s*[0-9])(?!\s*(?:روز|ماه|ساعت|دقیقه|درصد|$MONTHS)(?!\p{L}))(?:\s*و\s*([0-9]{1,2})\s*دقیقه|\s*و\s*(نیم)(?!\p{L}))?$PART""", RegexOption.IGNORE_CASE)
    private val hourDash = Regex("""(ساعت\s*:?\s*[0-9]{1,2})\s*-\s*([0-9]{1,2})(?![0-9:/\-.])""")
    private val hourDot = Regex("""((?:ساعت|تا|الی)\s*:?\s*[0-9]{1,2})\.([0-9]{2})(?![0-9./])""")
    private val joins = Regex("""^\s*(?:تا|الی|لغایت|-)\s*(?:ساعت)?\s*:?\s*$|^[\s|]*$""")
    private val endWord = Regex("""پایان|اتمام|خاتمه|وصل|انتها|تا\s*ساعت|لغایت|الی|(?<!\p{L})تا\s*:?\s*$""")
    private val startWord = Regex("""شروع|آغاز|ابتدا|(?:ساعت|زمان)\s*(?:قطع|خاموشی)""")
    private val fromWord = Regex("""(?<!\p{L})از\s*(?:ساعت)?\s*:?\s*$""")
    private val space = Regex("""\s""")
    private val clockWord = Regex("ساعت|زمان")

    private enum class Role { None, Start, End }
    private class Clock(val at: Int, val stop: Int, val h: Int, val m: Int, val part: String) { var role = Role.None; var joined = false; var sure = false }
    private data class Day(val at: Int, val y: Int, val m: Int, val d: Int)

    private val morning = setOf("صبح", "بامداد", "ق.ظ", "am")
    private fun hour(h: Int, part: String) = when (part) { "" -> h; in morning -> if (h == 12) 0 else h; "ظهر" -> if (h in 1..4) h + 12 else h; "شب" -> if (h == 12) 24 else if (h in 6..11) h + 12 else h; else -> if (h < 12) h + 12 else h }
    /** Start of the line that holds this place; the line above when nothing is written before it. */
    private fun line(b: String, at: Int): Int { val l = b.lastIndexOf('\n', maxOf(0, at - 1)) + 1; return if (l > 1 && b.substring(minOf(l, at), at).isBlank()) b.lastIndexOf('\n', l - 2) + 1 else minOf(l, at) }
    private fun MatchResult.g(i: Int) = groups[i]?.value

    private fun days(b: String, now: Instant): List<Day> {
        val all = ArrayList<Pair<Day, Boolean>>()
        for (m in dateRx.findAll(b)) { fun i(k: Int): Int { return m.g(k)!!.toInt() }
            val at = m.range.first
            val d = if (m.g(1) != null) Day(at, i(1), i(2), i(3)) else if (m.g(4) != null) Day(at, i(6), i(5), i(4)) else if (m.g(7) != null) Day(at, 1400 + i(7), i(8), i(9)) else {
                val mon = months.indexOfFirst { m.g(11) in it } + 1; val (ty, tm, _) = IranTime.date(now)
                Day(at, if (m.g(12) != null) i(12) else if (mon - tm > 6) ty - 1 else if (tm - mon > 6) ty + 1 else ty, mon, i(10)) } // no year written: the nearest one
            var l = line(b, at); all.lastOrNull()?.let { if (it.first.at >= l) l = it.first.at }
            all += d to otherDate.containsMatchIn(b.substring(l, at))
        }
        return all.filter { !it.second }.map { it.first }
    }

    private fun clocks(b: String): List<Clock> {
        val l = timeRx.findAll(b).map { m -> val full = m.g(1) != null; val part = space.replace((if (full) m.g(3) else m.g(7)).orEmpty(), "").lowercase()
            Clock(m.range.first, m.range.last + 1, (if (full) m.g(1) else m.g(4))!!.toInt(), if (full) m.g(2)!!.toInt() else m.g(5)?.toInt() ?: if (m.g(6) != null) 30 else 0, part) }.toList()
        var i = 0
        while (i + 1 < l.size) {
            val mid = b.substring(l[i].stop, l[i + 1].at); val from = minOf(l[i].at, b.lastIndexOf('\n', maxOf(0, l[i].at - 1)) + 1)
            if (joins.containsMatchIn(mid) || mid.trim().let { it == "و" || it == "و ساعت" } && "بین" in b.substring(from, l[i].at)) { l[i].role = Role.Start; l[i + 1].role = Role.End; l[i].joined = true; l[i + 1].joined = true; i++ }
            i++
        }
        l.forEachIndexed { k, c -> if (!c.joined) {
            val left = b.substring(minOf(c.at, maxOf(line(b, c.at), if (k > 0) l[k - 1].stop else 0)), c.at)
            if (endWord.containsMatchIn(left)) c.role = Role.End else if (startWord.containsMatchIn(left)) { c.role = Role.Start; c.sure = true } else if (fromWord.containsMatchIn(left)) c.role = Role.Start
        } }
        return l
    }

    private fun read(message: String, now: Instant = Instant.now(), pasted: Boolean = false): List<Found> {
        val out = ArrayList<Found>(); if (message.isBlank() || message.length > 20_000) return out
        var t = Fa.normalize(message); if (!pasted && !topic.containsMatchIn(t) || cancelled.containsMatchIn(t)) return out
        t = labels.replace(t) { "\n" + it.value }; t = hourDash.replace(t) { it.groupValues[1] + " تا " + it.groupValues[2] }; t = hourDot.replace(t) { it.groupValues[1] + ":" + it.groupValues[2] }
        val names = nameRx.findAll(t).map { it.range.first to (it.g(1) ?: it.g(2)).orEmpty().trim() }.filter { !notName.containsMatchIn(it.second) }.toList()
        val request = service.containsMatchIn(t); val place = placeRx.find(t)?.g(1).orEmpty().trim(' ', '*', '\r')
        for (i in 0 until maxOf(1, names.size)) {
            val b = t.substring(if (i == 0) 0 else names[i].first, names.getOrNull(i + 1)?.first ?: t.length)
            val name = names.getOrNull(i)?.second.orEmpty(); val bill = billRx.find(b)?.g(1).orEmpty(); val why = reasonRx.find(b)?.g(1).orEmpty().trim(' ', '*', '\r')
            val days = days(b, now); val clocks = clocks(b); if (days.isEmpty() || clocks.isEmpty()) continue
            val dayFirst = days[0].at < clocks[0].at
            fun on(c: Clock) = if (dayFirst) days.last { it.at < c.at } else days.firstOrNull { it.at > c.at } ?: days.last()
            fun utc(d: Day, h: Int, m: Int) = IranTime.toInstant(d.y, d.m, d.d, h, m)
            fun add(s: Clock, e: Clock?) {
                var h = hour(s.h, s.part); val z = if (e == null) 0 else hour(e.h, e.part)
                if (e != null && s.part.isEmpty() && e.part.isNotEmpty() && e.part !in morning && h < 12 && h + 12 < z) h += 12 // "from 2 to 4 in the afternoon"
                val d = on(s); val a = utc(d, h, s.m) ?: return; var o = a.plusSeconds(7200)
                if (e != null) { val d2 = if (dayFirst) on(e) else d; o = utc(d2, z, e.m) ?: return; if (o <= a) { if (d2 != d) o = utc(d, z, e.m) ?: return; if (o <= a) o = o.plusSeconds(86_400) } }
                if (o.epochSecond - a.epochSecond > 16 * 3600) return
                out += Found(Outage(a, o, reason = why, name = name, bill = bill), name, bill, place)
            }
            var open: Clock? = null; var early: Clock? = null
            fun alone() { open?.let { if (it.sure || !request) add(it, null) }; open = null } // no end written: outages last two hours at most
            for (c in clocks) when (c.role) {
                Role.Start -> { alone(); val e = early; if (e != null && !c.joined && on(e) == on(c)) add(c, e) else open = c; early = null }
                Role.End -> { val s = open; if (s != null) { add(s, c); open = null } else early = c }
                Role.None -> {}
            }
            alone()
        }
        return out
    }

    /** One chat message in, zero or more outages out, only for the chosen subscriber. The company line never counts as a name. */
    fun parse(message: String, filter: String) = read(message).filter { Who.match(filter, it.name, it.bill) }.map { it.outage }
    /** Text the user pasted or typed on purpose: it counts whatever name it carries. With several subscribers in it, the chosen one goes first. */
    fun parsePasted(text: String, filter: String): List<Outage> { val all = read(text, pasted = true); return all.filter { Who.match(filter, it.name, it.bill) }.ifEmpty { all }.map { it.outage } }
    /** Everyone whose notices are in the chat, newest first, ready to choose from. */
    fun people(texts: List<String>): List<Person> {
        val l = ArrayList<Person>()
        for (f in texts.asReversed().flatMap { read(it) }) { val p = Person(Who.tidy(f.name), f.bill, f.place, ""); if (l.none { it.name == p.name && it.bill == p.bill }) l += p }
        return l.map { p -> p.copy(entry = if (p.name.isNotEmpty() && l.none { it !== p && Who.match(p.name, it.name, "") }) p.name else if (p.bill.count { it.isDigit() } >= 4) p.bill else p.name.ifEmpty { Who.ALL }) }.distinctBy { it.entry }
    }
    /** The newest notice could not be understood, so "no outage" would be a guess. An empty list is not a notice. */
    fun unreadable(texts: List<String>, filter: String): Boolean {
        for (t in texts.asReversed()) {
            if (parse(t, filter).isNotEmpty()) return false; if (read(t).isNotEmpty()) continue
            val n = Fa.normalize(t); if (topic.containsMatchIn(n) && !service.containsMatchIn(n) && !cancelled.containsMatchIn(n) && (nameRx.containsMatchIn(n) || billRx.containsMatchIn(n)) && dateRx.containsMatchIn(n) && clockWord.containsMatchIn(n)) return true
        }
        return false
    }
    /** Notices were read, but every one belongs to somebody else: most likely the name was typed differently from the bot's. */
    fun onlyOthers(texts: List<String>, filter: String) = texts.any { read(it).isNotEmpty() } && texts.none { parse(it, filter).isNotEmpty() }

    private fun samePerson(a: Outage, b: Outage) = if (a.bill.isNotEmpty() && b.bill.isNotEmpty()) a.bill == b.bill || Who.match(a.bill, "", b.bill) else a.name.isEmpty() || b.name.isEmpty() || Who.fits(a.name, b.name)

    /** A newer message replaces a coming outage it overlaps; separate times on one day are both kept. */
    fun merge(known: List<Outage>, incoming: List<Outage>, now: Instant): List<Outage> {
        val fresh = ArrayList<Outage>(); for (n in incoming) { fresh.removeAll { it.manual == n.manual && it.overlaps(n) && samePerson(it, n) }; fresh += n } // old and corrected notice are both still in the chat
        val list = known.toMutableList()
        for (n in fresh) {
            val i = list.indexOfFirst { it.id == n.id }
            if (i >= 0) { if (!list[i].manual || n.manual) list[i] = n.copy(skipped = list[i].skipped, muted = list[i].muted); continue }
            list.removeAll { !it.manual && !n.manual && it.start > now && it.overlaps(n) && samePerson(it, n) }; list += n
        }
        return list.sortedBy { it.start }
    }
}
