package app.barghban

import android.Manifest
import android.app.AlarmManager
import android.app.NotificationManager
import android.content.Intent
import android.net.Uri
import android.os.Build
import android.os.Bundle
import android.provider.Settings as Sys
import androidx.activity.ComponentActivity
import androidx.activity.SystemBarStyle
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.foundation.*
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.selection.selectable
import androidx.compose.foundation.selection.toggleable
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.SolidColor
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.StrokeCap
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.res.painterResource
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.*
import kotlinx.coroutines.delay
import kotlinx.coroutines.launch
import java.time.Instant
import java.time.ZoneId

class MainActivity : ComponentActivity() {
    override fun onCreate(b: Bundle?) { super.onCreate(b); enableEdgeToEdge(SystemBarStyle.dark(0), SystemBarStyle.dark(0)); Alarms.channels(this); Alarms.schedule(this); CheckWorker.start(this); setContent { Theme { Home() } } }
}

@Composable fun Home() {
    val c = LocalContext.current; val store = remember { Store(c) }; var s by remember { mutableStateOf(store.load()) }; var tab by remember { mutableIntStateOf(0) }; var busy by remember { mutableStateOf(false) }; val scope = rememberCoroutineScope()
    // Only the countdown reads the seconds. Everything else reads the minute, or a value that rarely changes, so the screen is not redrawn every second.
    val clock = remember { mutableStateOf(Instant.now()) }; val now by remember { derivedStateOf { Instant.ofEpochSecond(clock.value.epochSecond / 60 * 60) } }
    DisposableEffect(Unit) { val l = store.listen { s = store.load() }; onDispose { store.unlisten(l) } }
    LaunchedEffect(Unit) { while (true) { clock.value = Instant.now(); delay(1000 - System.currentTimeMillis() % 1000) } }
    fun check() { if (s.enabled && !busy && s.uid.isNotEmpty()) scope.launch { busy = true; try { Bale.check(c.applicationContext) } finally { busy = false } } }
    LaunchedEffect(Unit) { if (s.enabled && (s.result != "ok" || Instant.now() >= CheckPlan.next(Instant.now(), s.lastOk, s.outages))) check() }
    fun change(f: (Settings) -> Settings) { s = store.update(f); Alarms.schedule(c); if (!s.enabled) c.getSystemService(NotificationManager::class.java).cancel(Alarms.NOTE) }
    val o by remember { derivedStateOf { if (s.enabled) Schedule.coming(s.outages, clock.value) else null } }; val during by remember { derivedStateOf { o?.let { it.start <= clock.value } == true } }; val red by remember { derivedStateOf { o?.let { !during && it.start.epochSecond - clock.value.epochSecond <= s.warn * 60 } == true } }

    // The first picture holds only what is in view; the cards further down follow one frame later, so the app opens sooner.
    var rest by remember { mutableStateOf(false) }; LaunchedEffect(Unit) { withFrameNanos {}; withFrameNanos {}; rest = true }
    Box(Modifier.fillMaxSize().backdrop(red)) {
        Column(Modifier.fillMaxSize().statusBarsPadding()) {
            Row(Modifier.fillMaxWidth().padding(20.dp, 6.dp, 12.dp, 6.dp), Arrangement.SpaceBetween, Alignment.CenterVertically) {
                Row(verticalAlignment = Alignment.CenterVertically) { Image(painterResource(R.drawable.logo), null, Modifier.size(40.dp)); T("برق‌بان", 22.sp, Ink, FontWeight.ExtraBold, Modifier.padding(start = 10.dp)) }
                Row(verticalAlignment = Alignment.CenterVertically) { Toggle(s.enabled, if (s.enabled) "فعال" else "غیرفعال") { v -> change { it.copy(enabled = v) }; if (v) CheckWorker.start(c) }; Box(Modifier.size(48.dp).clip(CircleShape).clickable(onClickLabel = "برق‌بان در گیت‌هاب", role = Role.Button) { c.open(PROJECT) }, Alignment.Center) { Icon(painterResource(R.drawable.ic_github), "برق‌بان در گیت‌هاب", Modifier.size(23.dp), Ink) } }
            }
            key(tab) { Column(Modifier.weight(1f).fillMaxWidth().verticalScroll(rememberScrollState()).padding(16.dp, 4.dp, 16.dp, 0.dp), Arrangement.spacedBy(12.dp)) {
                Permissions()
                when (tab) {
                    0 -> { Dial(s, o, during, red, clock); if (s.uid.isEmpty()) Setup(s, ::change) else Status(s, now, busy, ::check); if (rest) { Sponsors(); Cable(s, now) } }
                    1 -> Outages(s, now, ::change)
                    else -> Options(s, ::change)
                }
                Spacer(Modifier.navigationBarsPadding().height(92.dp))
            } }
        }
        val bar = if (red) Color(0xFF561722) else Color(0xFF0F4238); val foot = if (red) Color(0xFF1F0409) else Color(0xFF031512)
        Box(Modifier.align(Alignment.BottomCenter).fillMaxWidth().height(116.dp).background(Brush.verticalGradient(0f to foot.copy(0f), 0.6f to foot.copy(0.92f), 1f to foot)))
        Row(Modifier.align(Alignment.BottomCenter).navigationBarsPadding().padding(16.dp, 0.dp, 16.dp, 12.dp).fillMaxWidth().glass(30.dp, Brush.verticalGradient(listOf(bar.copy(red = bar.red + 0.08f, green = bar.green + 0.08f, blue = bar.blue + 0.08f), bar))).padding(5.dp)) {
            listOf("امروز" to R.drawable.ic_today, "خاموشی‌ها" to R.drawable.ic_list, "تنظیمات" to R.drawable.ic_tune).forEachIndexed { i, (t, icon) -> val on = tab == i
                Column(Modifier.weight(1f).heightIn(min = 54.dp).clip(RoundedCornerShape(25.dp)).then(if (on) Modifier.background(Key).border(1.dp, Rim, RoundedCornerShape(25.dp)) else Modifier).selectable(on, role = Role.Tab) { tab = i }.padding(vertical = 5.dp), Arrangement.Center, Alignment.CenterHorizontally) { Icon(painterResource(icon), null, Modifier.size(21.dp), if (on) Ink else Quiet); T(t, 12.5.sp, if (on) Ink else Quiet, if (on) FontWeight.Bold else FontWeight.Normal) } }
        }
    }
}

/** The ring with the countdown inside. The only part that changes every second. */
@Composable fun Dial(s: Settings, o: Outage?, during: Boolean, red: Boolean, clock: State<Instant>) = Column(Modifier.fillMaxWidth(), horizontalAlignment = Alignment.CenterHorizontally) {
    BoxWithConstraints(Modifier.fillMaxWidth(), Alignment.Center) {
        val d = minOf(maxWidth * 0.84f, 310.dp); val left = { val n = clock.value.epochSecond; if (o == null) 0L else if (during) o.end.epochSecond - n else o.start.epochSecond - n }
        Ring({ if (o == null) 0f else left().toFloat() / if (during) (o.end.epochSecond - o.start.epochSecond) else if (red) s.warn * 60L else 43_200L }, red, Modifier.size(d))
        Column(Modifier.width(d * 0.74f), horizontalAlignment = Alignment.CenterHorizontally) {
            if (o == null) { T(if (s.enabled) "در برنامهٔ شما" else "بررسی و هشدارها متوقف است", 14.sp, Quiet, a = TextAlign.Center); T(if (s.enabled) "خاموشی ثبت نشده" else "غیرفعال", 25.sp, Ink, FontWeight.Bold, a = TextAlign.Center) }
            else { T(if (during) "برق قطع است؛ تا پایان" else if (IranTime.date(o.start) == IranTime.date(clock.value)) "تا قطع برق امروز" else "تا قطع برق ${IranTime.longDate(o.start)}", 14.sp, Color(0xFFE3F5EE), a = TextAlign.Center); Seconds(left, d * 0.76f); T("از ${IranTime.local(o.start)} تا ${IranTime.local(o.end)}", 14.sp, Color(0xFFE3F5EE)) }
        }
    }
    if (o != null && !IranTime.sameClock(o.start)) T("به وقت ایران ${IranTime.clock(o.start)} تا ${IranTime.clock(o.end)}", 14.sp, Ink)
    else if (o == null && !s.enabled) T("برای شروع دوباره، کلید بالا را روشن کنید.", 14.sp, Ink)
}
@Composable private fun Seconds(left: () -> Long, wide: Dp) { val n = left(); Countdown(n, minOf(wide / (if (n >= 3600) HOURS else MINUTES), 68.dp)) }

@Composable fun Status(s: Settings, now: Instant, busy: Boolean, check: () -> Unit) {
    val c = LocalContext.current; val bad = s.result == "login" || s.result == "failed" || s.result == "unreadable"
    Card { Row(Modifier.fillMaxWidth(), Arrangement.SpaceBetween, Alignment.CenterVertically) {
        val txt = when { busy -> "در حال خواندن پیام‌های ربات برق…"; s.result == "login" -> "نشست بله بسته شده؛ دوباره وارد شوید"; s.result == "failed" -> "بررسی بله ممکن نشد؛ دوباره تلاش می‌شود"; s.result == "unreadable" -> "گفت‌وگو باز شد ولی پیام خاموشی خوانده نشد"; else -> "بله بررسی شد" + CheckPlan.next(now, s.lastOk, s.outages).let { n -> val z = ZoneId.systemDefault(); val a = n.atZone(z).toLocalDate().toEpochDay() - now.atZone(z).toLocalDate().toEpochDay(); if (n <= now) "" else "؛ بعدی " + when (a) { 0L -> IranTime.local(n); 1L -> "فردا"; else -> "پس‌فردا" } } }
        Column(Modifier.weight(1f).padding(end = 12.dp)) { T(txt, 14.sp, if (bad) Warm else Ink, FontWeight.Medium); if (s.lastOk > 0) T("آخرین بررسی ${Instant.ofEpochSecond(s.lastOk).let { (if (IranTime.date(it) == IranTime.date(now)) "امروز " else IranTime.longDate(it) + "، ") + IranTime.local(it) }}", 12.5.sp, Quiet) }
        if (s.result == "login") Main("ورود به بله") { c.startActivity(Intent(c, BaleActivity::class.java)) } else Side("بررسی دوباره", on = !busy && s.enabled, click = check)
    } }
}

const val DEVELOPER = "https://github.com/cyphrys"; const val PROJECT = "$DEVELOPER/barghban"; const val VISU = "https://t.me/VISUWEB"; const val GAMING_HUB = "https://t.me/pcgaminghub"
/** Opens one of the fixed addresses above in the phone's own app for it, only on a tap. */
fun android.content.Context.open(url: String) { try { startActivity(Intent(Intent.ACTION_VIEW, Uri.parse(url))) } catch (_: android.content.ActivityNotFoundException) {} }
@Composable fun Head(s: String) = T(s, 17.sp, Ink, FontWeight.Bold)
@Composable fun Line() = HorizontalDivider(color = Rule)

/** The two supporters, each opening its own Telegram channel. */
@Composable fun Sponsors() { val c = LocalContext.current; Card {
    Head("حامیان"); Spacer(Modifier.height(10.dp))
    @Composable fun RowScope.Tile(logo: Int, h: Dp, name: String, at: String, url: String) = Column(Modifier.weight(1f).glass(18.dp, Key).clickable(onClickLabel = "باز کردن کانال تلگرام", role = Role.Button) { c.open(url) }.padding(8.dp, 12.dp), horizontalAlignment = Alignment.CenterHorizontally) { Box(Modifier.height(62.dp), Alignment.Center) { Image(painterResource(logo), null, Modifier.height(h)) }; Spacer(Modifier.height(4.dp)); T(name, 14.sp, Ink, FontWeight.Bold); T("\u200E$at", 12.sp, Quiet) }
    Row(horizontalArrangement = Arrangement.spacedBy(10.dp)) { Tile(R.drawable.visu, 54.dp, "VISU", "@VISUWEB", VISU); Tile(R.drawable.pcgaminghub, 62.dp, "PC Gaming Hub", "@pcgaminghub", GAMING_HUB) }
} }

/** First run: three steps in order. The next one is open, finished ones are ticked. */
@Composable fun Setup(s: Settings, change: ((Settings) -> Settings) -> Unit) {
    val c = LocalContext.current; var name by remember { mutableStateOf(s.name) }; var short by remember { mutableStateOf(false) }; val named = s.name.isNotEmpty()
    @Composable fun Step(n: String, done: Boolean, open: Boolean, title: String, sub: String, act: @Composable () -> Unit = {}) = Row(Modifier.padding(bottom = 18.dp)) {
        Box(Modifier.size(30.dp).clip(CircleShape).background(if (done || open) Accent else SolidColor(Clear)).border(1.5.dp, Color(0x99FFFFFF), CircleShape), Alignment.Center) { T(if (done) "✓" else n, 14.sp, if (done || open) Night else Quiet, FontWeight.Bold) }
        Column(Modifier.padding(start = 12.dp).weight(1f)) { T(title, 16.sp, Ink, FontWeight.Bold); T(sub, 13.sp, Quiet); if (open) { Spacer(Modifier.height(8.dp)); act() } } }
    Card(pad = PaddingValues(16.dp, 18.dp, 16.dp, 2.dp)) {
        Step("۱", named, !named, "نام مشترک", if (named) "فقط پیام‌هایی خوانده می‌شود که نام مشترکشان به «${s.name}» ختم شود. در تنظیمات عوض می‌شود." else "ربات نام شما را نیمه‌پنهان می‌نویسد، مثل «****مونه». فقط حروف بعد از ستاره‌ها را بنویسید.") {
            OutlinedTextField(name, { name = it.take(40); short = false }, Modifier.fillMaxWidth(), singleLine = true, shape = RoundedCornerShape(14.dp), colors = fields(), textStyle = androidx.compose.ui.text.TextStyle(fontFamily = Estedad, fontSize = 16.sp, color = Ink)); if (short) T("دست‌کم دو حرف آخر نام را بنویسید.", 13.sp, Bad, FontWeight.Medium); Spacer(Modifier.height(8.dp))
            Main("ذخیره") { val n = name.replace("*", "").trim(); if (n.length >= 2) change { it.copy(name = n) } else short = true } }
        Step("۲", false, named, "اتصال به بله", "وارد بله شوید و گفت‌وگوی ربات برق را باز کنید. ورود شما فقط روی همین گوشی می‌ماند.") { Main("اتصال به بله") { c.startActivity(Intent(c, BaleActivity::class.java)) } }
        Step("۳", false, false, "آزمایش هشدار", "بعد از اتصال، در تنظیمات یک هشدار نمونه ببینید.")
    }
}

@Composable fun fields() = OutlinedTextFieldDefaults.colors(focusedBorderColor = Green, unfocusedBorderColor = Color(0x80FFFFFF), focusedContainerColor = Color(0x3D001A14), unfocusedContainerColor = Color(0x3D001A14), focusedLabelColor = Green, unfocusedLabelColor = Quiet, cursorColor = Green)
@Composable fun Toggle(on: Boolean, label: String, name: String = "", set: (Boolean) -> Unit) = Row(Modifier.toggleable(on, role = Role.Switch, onValueChange = set).then(if (name.isEmpty()) Modifier else Modifier.semantics { contentDescription = name }).heightIn(min = 48.dp), verticalAlignment = Alignment.CenterVertically) { if (label.isNotEmpty()) T(label, 14.sp, Ink, m = Modifier.padding(end = 10.dp))
    Box(Modifier.size(50.dp, 29.dp).clip(CircleShape).background(if (on) Accent else SolidColor(Color(0x2EFFFFFF))).border(1.dp, Color(0x99FFFFFF), CircleShape).padding(4.dp), if (on) Alignment.CenterEnd else Alignment.CenterStart) { Box(Modifier.size(21.dp).clip(CircleShape).background(Color.White)) } }

@Composable fun Permissions() {
    val c = LocalContext.current; var tick by remember { mutableIntStateOf(0) }; val ask = rememberLauncherForActivityResult(ActivityResultContracts.RequestPermission()) { ok -> tick++; if (!ok) c.startActivity(Intent(Sys.ACTION_APP_NOTIFICATION_SETTINGS).putExtra(Sys.EXTRA_APP_PACKAGE, c.packageName)) }
    LaunchedEffect(Unit) { while (true) { delay(2000); tick++ } }
    val nm = c.getSystemService(NotificationManager::class.java); val item = remember(tick) { when {
        !nm.areNotificationsEnabled() -> 1; Build.VERSION.SDK_INT >= 31 && !c.getSystemService(AlarmManager::class.java).canScheduleExactAlarms() -> 2; Build.VERSION.SDK_INT >= 34 && !nm.canUseFullScreenIntent() -> 3; else -> 0 } }
    if (item == 0) return; val pkg = Uri.parse("package:${c.packageName}")
    Card {
        T(when (item) { 1 -> "بدون اجازهٔ اعلان، هشدار قطع برق دیده نمی‌شود."; 2 -> "بدون اجازهٔ زنگ دقیق، هشدار ممکن است دیر برسد."; else -> "برای هشدار تمام‌صفحه روی گوشی قفل‌شده، این اجازه لازم است." }, 14.sp, Warm); Spacer(Modifier.height(8.dp))
        Main("اجازه بده") { when (item) { 1 -> if (Build.VERSION.SDK_INT >= 33) ask.launch(Manifest.permission.POST_NOTIFICATIONS) else c.startActivity(Intent(Sys.ACTION_APP_NOTIFICATION_SETTINGS).putExtra(Sys.EXTRA_APP_PACKAGE, c.packageName)); 2 -> if (Build.VERSION.SDK_INT >= 31) c.startActivity(Intent(Sys.ACTION_REQUEST_SCHEDULE_EXACT_ALARM, pkg)); else -> if (Build.VERSION.SDK_INT >= 34) c.startActivity(Intent(Sys.ACTION_MANAGE_APP_USE_FULL_SCREEN_INTENT, pkg)) } }
    }
}

/** The day as a power cable down the screen. Where power goes out the cable is cut, and the details sit in the gap. */
@Composable fun Cable(s: Settings, now: Instant) = Card {
    val zone = ZoneId.systemDefault(); val z0 = now.atZone(zone); val first = z0.toLocalDate().atTime(z0.hour / 3 * 3, 0).atZone(zone); val from = first.toInstant(); val to = from.plusSeconds(86_400)
    val cuts = s.outages.filter { !it.skipped && it.end > from && it.start < to }; val total = (to.epochSecond - from.epochSecond).toFloat(); val h = 23.dp * 24
    fun y(t: Instant) = ((t.epochSecond - from.epochSecond) / total).coerceIn(0f, 1f)
    val hot = Color(0xFFFF7A82); val done = Color(0x66FFFFFF); val chip = Color(0xFF14584A); val live = if (s.enabled) Green else done
    Head("۲۴ ساعت پیش رو"); Spacer(Modifier.height(16.dp))
    Box(Modifier.fillMaxWidth().height(h + 24.dp)) {
        Canvas(Modifier.fillMaxWidth().height(h)) {
            val x = size.width - 58.dp.toPx(); val w = 6.dp.toPx(); val g = 8.dp.toPx(); val ny = y(now) * size.height
            fun wire(a: Float, b: Float) { if (b - a < 1) return; if (a < ny) drawLine(done, Offset(x, a), Offset(x, minOf(b, ny)), w, StrokeCap.Round)
                if (b > ny) drawLine(live, Offset(x, maxOf(a, ny)), Offset(x, b), w, StrokeCap.Round) }
            for (i in 0..24 step 3) { val yy = size.height * i / 24; drawLine(Rule, Offset(0f, yy), Offset(x - 16.dp.toPx(), yy), 1.dp.toPx()) }
            var p = 0f; cuts.forEach { val a = y(it.start) * size.height; val b = y(it.end) * size.height; wire(p, a - g); drawLine(hot, Offset(x, a - g), Offset(x - 12.dp.toPx(), a + 2.dp.toPx()), w, StrokeCap.Round); drawLine(hot, Offset(x, b + g), Offset(x + 12.dp.toPx(), b - 2.dp.toPx()), w, StrokeCap.Round); p = b + g }; wire(p, size.height)
            drawCircle(Color(0x4DFFFFFF), 13.dp.toPx(), Offset(x, ny)); drawCircle(Ink, 7.dp.toPx(), Offset(x, ny))
        }
        for (i in 0..24 step 3) { val at = from.plusSeconds(i * 3600L).atZone(zone); T(Fa.digits(at.hour), 13.sp, Quiet, m = Modifier.width(34.dp).offset(y = h * (i / 24f) - 10.dp)); if (i > 0 && at.hour < 3) Box(Modifier.padding(start = 84.dp).offset(y = h * (i / 24f) - 12.dp).clip(CircleShape).background(chip).padding(horizontal = 10.dp)) { T("فردا، ${IranTime.longDate(at.toInstant())}", 13.sp, Quiet, FontWeight.Medium) } }
        cuts.forEach { o -> val a = h * y(o.start); val b = h * y(o.end); Box(Modifier.padding(start = 84.dp).offset(y = a).fillMaxWidth().height(maxOf(b - a, 48.dp)).clip(RoundedCornerShape(14.dp)).background(Color(0xFF7A2A38)).border(1.dp, Color(0x80FF9AA2), RoundedCornerShape(14.dp)).padding(horizontal = 14.dp), Alignment.CenterStart) { Column { T("بدون برق ${IranTime.local(o.start)} تا ${IranTime.local(o.end)}", 15.sp, Ink, FontWeight.Bold); if (!IranTime.sameClock(o.start)) T("به وقت ایران ${IranTime.clock(o.start)} تا ${IranTime.clock(o.end)}", 12.sp, Color(0xFFFFD9DC)) } } }
        if (cuts.none { it.start <= now && now < it.end }) Box(Modifier.padding(start = 84.dp).offset(y = h * y(now) - 14.dp).clip(CircleShape).background(chip).padding(horizontal = 10.dp)) { T("اکنون ${IranTime.local(now)}", 14.sp, Ink, FontWeight.Bold) }
    }
}

@Composable fun Outages(s: Settings, now: Instant, change: ((Settings) -> Settings) -> Unit) {
    var add by remember { mutableStateOf(false) }; if (add) AddForm(s, { add = false }) { n -> change { it.copy(outages = Parser.merge(it.outages, n, now)) }; add = false }
    val next = s.outages.filter { it.end > now }; val past = s.outages.filter { it.end <= now }.reversed().take(30)
    Card {
        Row(Modifier.fillMaxWidth(), Arrangement.SpaceBetween, Alignment.CenterVertically) { Head("پیش رو"); Side("افزودن دستی", on = !add) { add = true } }
        if (next.isEmpty()) T("خاموشی پیش رو ندارید. می‌توانید چند خاموشی برای یک روز اضافه کنید.", 14.sp, Quiet, m = Modifier.padding(vertical = 10.dp))
        next.forEachIndexed { i, o -> if (i > 0) Line(); Column(Modifier.padding(vertical = 12.dp)) { T("${IranTime.longDate(o.start)}، ${IranTime.local(o.start)} تا ${IranTime.local(o.end)}", 16.sp, if (o.skipped) Quiet else Ink, FontWeight.Bold); T((if (IranTime.sameClock(o.start)) "" else "به وقت ایران ${IranTime.clock(o.start)} تا ${IranTime.clock(o.end)}. ") + (if (o.manual) "دستی" else "از پیام بله") + (if (o.reason.isNotEmpty()) "، ${o.reason}" else "") + (if (o.muted) ". هشدار خاموش است" else ""), 13.sp, Quiet); Spacer(Modifier.height(8.dp))
            Row(horizontalArrangement = Arrangement.spacedBy(10.dp)) { if (o.manual) Side("حذف") { change { it.copy(outages = it.outages.filter { x -> x.id != o.id }) } } else Side(if (o.skipped) "دوباره دنبال کن" else "نادیده بگیر") { change { it.copy(outages = it.outages.map { x -> if (x.id == o.id) x.copy(skipped = !x.skipped) else x }) } }; if (o.muted && !o.skipped) Side("هشدار را روشن کن") { change { it.copy(outages = it.outages.map { x -> if (x.id == o.id) x.copy(muted = false) else x }) } } } } }
    }
    if (past.isNotEmpty()) Card { val m = past.filter { !it.skipped && IranTime.date(it.start).second == IranTime.date(now).second }.sumOf { it.end.epochSecond - it.start.epochSecond } / 60; Head("گذشته" + if (m > 0) "، این ماه ${Fa.span(m)}" else ""); past.forEachIndexed { i, o -> if (i > 0) Line(); T("${IranTime.longDate(o.start)}، ${IranTime.local(o.start)} تا ${IranTime.local(o.end)}", 14.sp, Quiet, m = Modifier.padding(vertical = 9.dp)) } }
}

@Composable fun AddForm(s: Settings, close: () -> Unit, save: (List<Outage>) -> Unit) {
    val (y, m, d) = remember { IranTime.date(Instant.now()) }; var date by remember { mutableStateOf(Fa.digits("%d/%02d/%02d".format(java.util.Locale.ROOT, y, m, d))) }; var a by remember { mutableStateOf("۱۵:۰۰") }; var b by remember { mutableStateOf("۱۷:۰۰") }; var msg by remember { mutableStateOf("") }; var err by remember { mutableStateOf("") }
    @Composable fun F(v: String, l: String, mod: Modifier, lines: Int = 1, set: (String) -> Unit) = OutlinedTextField(v, set, mod, label = { Text(l, fontFamily = Estedad) }, singleLine = lines == 1, minLines = lines, maxLines = lines + 1, shape = RoundedCornerShape(14.dp), colors = fields(), textStyle = androidx.compose.ui.text.TextStyle(fontFamily = Estedad, fontSize = 16.sp, color = Ink, textAlign = if (lines == 1) TextAlign.Center else TextAlign.Start))
    Card { Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
        T("ساعت‌ها را به وقت ایران بنویسید", 16.sp, Ink, FontWeight.Bold); F(date, "تاریخ", Modifier.fillMaxWidth()) { date = it }; Row(horizontalArrangement = Arrangement.spacedBy(10.dp)) { F(a, "شروع", Modifier.weight(1f)) { a = it }; F(b, "پایان", Modifier.weight(1f)) { b = it } }
        F(msg, "یا متن کامل پیام ربات", Modifier.fillMaxWidth(), 3) { msg = it }; if (err.isNotEmpty()) T(err, 14.sp, Bad, FontWeight.Medium)
        Row(horizontalArrangement = Arrangement.spacedBy(10.dp)) { Main("افزودن خاموشی") { val got = if (msg.isNotBlank()) Parser.parse(msg, s.name) else Parser.parse("مشترک محترم: دستی\nتاریخ احتمالی قطع برق: $date\nساعت شروع قطع برق: $a\nساعت پایان قطع برق: $b", "دستی"); err = when { msg.isNotBlank() && s.name.isEmpty() -> "اول حروف آخر نام مشترک را در تنظیمات بنویسید."; got.isEmpty() && msg.isNotBlank() -> "پیام خاموشی با نام مشترکی که به «${s.name}» ختم شود پیدا نشد."; got.isEmpty() -> "تاریخ را مثل ۱۴۰۵/۱۰/۰۶ و ساعت را مثل ۱۵:۰۰ بنویسید."; got.all { it.end <= Instant.now() } -> "این خاموشی گذشته است؛ تاریخ و ساعت را بررسی کنید."; else -> { save(got.map { it.copy(manual = true) }); "" } } }; Side("انصراف", click = close) }
    } }
}

@Composable fun Options(s: Settings, change: ((Settings) -> Settings) -> Unit) {
    val c = LocalContext.current; var name by remember { mutableStateOf(s.name) }; var sent by remember { mutableStateOf(false) }; var ask by remember { mutableStateOf(false) }
    @Composable fun R(t: String, sub: String, side: @Composable () -> Unit) { Row(Modifier.fillMaxWidth().padding(vertical = 12.dp), Arrangement.SpaceBetween, Alignment.CenterVertically) { Column(Modifier.weight(1f).padding(end = 12.dp)) { T(t, 16.sp, Ink, FontWeight.Medium); T(sub, 13.sp, Quiet) }; side() } }
    Card { Head("هشدار")
    R("شروع هشدارها", "از این زمان، هر دقیقه یک هشدار قرمز می‌آید.") { Row(verticalAlignment = Alignment.CenterVertically) { Side("−", on = s.warn > 2) { change { it.copy(warn = it.warn - 1) } }; T(Fa.digits(s.warn), 18.sp, Ink, FontWeight.Bold, Modifier.width(38.dp).wrapContentWidth()); Side("+", on = s.warn < 60) { change { it.copy(warn = it.warn + 1) } } } }
    Line(); R("صدای هشدار", "حتی در حالت بی‌صدا با صدای زنگ ساعت پخش می‌شود.") { Toggle(s.sound, "", "صدای هشدار") { v -> change { it.copy(sound = v) } } }
    Line(); R("آزمایش هشدار", if (sent) "تا ۵ ثانیهٔ دیگر می‌آید. گوشی را قفل کنید تا هشدار تمام‌صفحه را ببینید." else "یک هشدار نمونه، ۵ ثانیه بعد.") { Side("آزمایش") { sent = true; Alarms.test(c) } } }
    Card { Head("پیام‌های بله")
    Column(Modifier.padding(vertical = 12.dp)) { T("نام مشترک به این ختم شود", 16.sp, Ink, FontWeight.Medium); T("فقط سطر «مشترک محترم» پیام بررسی می‌شود.", 13.sp, Quiet); OutlinedTextField(name, { name = it.take(40); val n = it.replace("*", "").trim(); if (n.length >= 2) change { x -> x.copy(name = n) } }, Modifier.fillMaxWidth(), singleLine = true, shape = RoundedCornerShape(14.dp), colors = fields(), textStyle = androidx.compose.ui.text.TextStyle(fontFamily = Estedad, fontSize = 16.sp, color = Ink)) }
    if (s.uid.isNotEmpty()) { Line(); Column(Modifier.padding(vertical = 12.dp)) { T("نشست بله", 16.sp, Ink, FontWeight.Medium); T("ورود شما فقط روی همین گوشی نگه داشته می‌شود.", 13.sp, Quiet); Spacer(Modifier.height(8.dp)); Row(horizontalArrangement = Arrangement.spacedBy(10.dp)) { Side("باز کردن بله") { c.startActivity(Intent(c, BaleActivity::class.java)) }; Side("خروج و پاک کردن", Bad) { ask = true } } } } }
    Card { Head("دربارهٔ برق‌بان")
    Row(Modifier.fillMaxWidth().padding(vertical = 12.dp), verticalAlignment = Alignment.CenterVertically) { Image(painterResource(R.drawable.cyphrys), null, Modifier.size(56.dp).clip(CircleShape)); Column(Modifier.padding(start = 14.dp)) { T("ساختهٔ Cyphrys", 17.sp, Ink, FontWeight.Bold); T("نسخهٔ ${Fa.digits(BuildConfig.VERSION_NAME)}، رایگان و متن‌باز", 13.sp, Quiet) } }
    Row(Modifier, Arrangement.spacedBy(10.dp)) { Side("صفحهٔ سازنده", icon = R.drawable.ic_github) { c.open(DEVELOPER) }; Side("کد برنامه", icon = R.drawable.ic_github) { c.open(PROJECT) } } }
    Sponsors()
    if (ask) AlertDialog({ ask = false }, { Main("پاک کن", fill = SolidColor(Color(0xFFC4162A)), fg = Ink) { ask = false; android.webkit.WebStorage.getInstance().deleteAllData(); android.webkit.CookieManager.getInstance().removeAllCookies(null); change { it.copy(uid = "", result = "none", lastOk = 0) } } }, containerColor = Color(0xFF0F4238), dismissButton = { Side("انصراف") { ask = false } }, title = { T("نشست بله پاک شود؟", 18.sp, Ink, FontWeight.Bold) }, text = { T("برای بررسی خودکار باید دوباره وارد بله شوید. خاموشی‌های ثبت‌شده می‌مانند.", c = Quiet) })
}
