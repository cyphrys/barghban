package app.barghban

import android.app.AlarmManager
import android.app.Notification
import android.app.NotificationChannel
import android.app.NotificationManager
import android.app.PendingIntent
import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent
import android.media.AudioAttributes
import android.net.Uri
import android.os.Build
import java.time.Instant

object Alarms {
    private const val LOUD = "alert"; private const val QUIET = "alert-quiet"; private const val INFO = "info"; const val NOTE = 7; const val INFO_NOTE = 8
    private fun pi(c: Context, i: Intent, code: Int) = PendingIntent.getBroadcast(c, code, i, PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_IMMUTABLE)
    private fun open(c: Context, k: Class<*>, code: Int, f: Intent.() -> Unit = {}) = PendingIntent.getActivity(c, code, Intent(c, k).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK or Intent.FLAG_ACTIVITY_CLEAR_TOP).apply(f), PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_IMMUTABLE)

    /** One alarm at a time: the next minute that matters. Each alarm sets the following one. */
    fun schedule(c: Context) {
        val am = c.getSystemService(AlarmManager::class.java); val s = Store(c).load(); val i = Intent(c, AlarmReceiver::class.java).setAction("tick")
        val e = if (s.enabled) Schedule.next(s.outages, s.warn, Instant.now()) else null
        if (e == null) { am.cancel(pi(c, i, 1)); return }
        i.putExtra("id", e.outage.id).putExtra("minute", e.minute); set(c, am, e.at.toEpochMilli(), pi(c, i, 1))
    }
    private fun set(c: Context, am: AlarmManager, at: Long, p: PendingIntent) {
        if (Build.VERSION.SDK_INT < 31 || am.canScheduleExactAlarms()) am.setAlarmClock(AlarmManager.AlarmClockInfo(at, open(c, MainActivity::class.java, 2)), p) else am.setAndAllowWhileIdle(AlarmManager.RTC_WAKEUP, at, p)
    }
    fun test(c: Context) = set(c, c.getSystemService(AlarmManager::class.java), System.currentTimeMillis() + 5_000, pi(c, Intent(c, AlarmReceiver::class.java).setAction("test"), 3))

    fun channels(c: Context) {
        val n = c.getSystemService(NotificationManager::class.java); val chime = Uri.parse("android.resource://${c.packageName}/${R.raw.chime}")
        n.createNotificationChannel(NotificationChannel(LOUD, "هشدار قطع برق", NotificationManager.IMPORTANCE_HIGH).apply { setSound(chime, AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_ALARM).build()); enableVibration(true); vibrationPattern = longArrayOf(0, 500, 200, 500, 200, 500); lockscreenVisibility = Notification.VISIBILITY_PUBLIC })
        n.createNotificationChannel(NotificationChannel(QUIET, "هشدار قطع برق، بی‌صدا", NotificationManager.IMPORTANCE_HIGH).apply { setSound(null, null); enableVibration(true); lockscreenVisibility = Notification.VISIBILITY_PUBLIC })
        n.createNotificationChannel(NotificationChannel(INFO, "خبرهای برنامه", NotificationManager.IMPORTANCE_DEFAULT))
    }
    fun alert(c: Context, start: Instant, minute: Int, test: Boolean) {
        channels(c); val s = Store(c).load(); val n = c.getSystemService(NotificationManager::class.java)
        val full = open(c, AlertActivity::class.java, 4) { putExtra("start", start.epochSecond); putExtra("test", test) }
        val text = if (test) "این یک آزمایش است." else "ساعت ${IranTime.local(start)} (ایران ${IranTime.clock(start)}). رایانه و وسایل حساس را خاموش کنید."
        val red = android.widget.RemoteViews(c.packageName, R.layout.alert_note).apply {
            setTextViewText(R.id.title, "${Fa.digits(minute)} دقیقه تا قطع برق"); setTextViewText(R.id.text, text)
            setChronometer(R.id.clock, android.os.SystemClock.elapsedRealtime() + start.toEpochMilli() - System.currentTimeMillis(), null, true); setChronometerCountDown(R.id.clock, true)
        }
        val b = Notification.Builder(c, if (s.sound) LOUD else QUIET).setSmallIcon(R.drawable.ic_bolt).setColor(0xFFC4162A.toInt()).setColorized(true).setCategory(Notification.CATEGORY_ALARM).setVisibility(Notification.VISIBILITY_PUBLIC)
            .setContentTitle("${Fa.digits(minute)} دقیقه تا قطع برق").setContentText(text).setStyle(Notification.DecoratedCustomViewStyle()).setCustomContentView(red).setCustomHeadsUpContentView(red).setCustomBigContentView(red).setContentIntent(full).setFullScreenIntent(full, true).setAutoCancel(true)
            .setWhen(start.toEpochMilli()).setUsesChronometer(true).setChronometerCountDown(true).setShowWhen(true).setTimeoutAfter(maxOf(1_000L, start.toEpochMilli() - System.currentTimeMillis()))
        if (!test) b.addAction(Notification.Action.Builder(null, "برای این خاموشی دیگر هشدار نده", pi(c, Intent(c, AlarmReceiver::class.java).setAction("mute").putExtra("id", start.epochSecond / 60), 5)).build())
        n.cancel(NOTE); n.notify(NOTE, b.build()) // cancel first, so every minute rings again
    }
    fun info(c: Context, title: String, text: String) {
        channels(c); c.getSystemService(NotificationManager::class.java).notify(INFO_NOTE, Notification.Builder(c, INFO).setSmallIcon(R.drawable.ic_bolt).setColor(0xFF007A5C.toInt()).setContentTitle(title).setContentText(text).setStyle(Notification.BigTextStyle().bigText(text)).setContentIntent(open(c, MainActivity::class.java, 6)).setAutoCancel(true).build())
    }
    fun mute(c: Context, id: Long) { Store(c).update { s -> s.copy(outages = s.outages.map { if (it.id == id) it.copy(muted = true) else it }) }; c.getSystemService(NotificationManager::class.java).cancel(NOTE); schedule(c) }
    fun accept(c: Context, found: List<Outage>, result: String) {
        val now = Instant.now(); val old = Store(c).load().outages.map { it.id }.toSet()
        val s = Store(c).update { it.copy(outages = Parser.merge(it.outages, found, now), lastOk = now.epochSecond, lastTry = now.epochSecond, result = result, fails = 0) }; schedule(c)
        s.outages.filter { it.id !in old && it.start > now && !it.manual }.takeIf { it.isNotEmpty() }?.let { n -> info(c, "خاموشی تازه در برنامه", n.joinToString("\n") { "${IranTime.longDate(it.start)}، ${IranTime.local(it.start)} تا ${IranTime.local(it.end)} (ایران ${IranTime.clock(it.start)})" }) }
    }
}

class AlarmReceiver : BroadcastReceiver() {
    override fun onReceive(c: Context, i: Intent) {
        val now = Instant.now()
        when (i.action) {
            "tick" -> {
                val s = Store(c).load(); val o = s.outages.find { it.id == i.getLongExtra("id", -1) }
                if (s.enabled && o != null && !o.skipped) {
                    if (i.getIntExtra("minute", -1) == 0) { if (now >= o.end) Alarms.info(c, "زمان خاموشی تمام شد", "طبق برنامه برق باید برگشته باشد. پیش از روشن کردن رایانه چند دقیقه صبر کنید.") }
                    else if (!o.muted && o.start > now) Alarms.alert(c, o.start, ((o.start.epochSecond - now.epochSecond + 59) / 60).toInt(), false)
                }
                Alarms.schedule(c)
            }
            "test" -> Alarms.alert(c, now.plusSeconds(300), 5, true)
            "mute" -> Alarms.mute(c, i.getLongExtra("id", -1))
        }
    }
}
class BootReceiver : BroadcastReceiver() {
    override fun onReceive(c: Context, i: Intent) { if (i.action in setOf(Intent.ACTION_BOOT_COMPLETED, Intent.ACTION_MY_PACKAGE_REPLACED, Intent.ACTION_TIME_CHANGED, Intent.ACTION_TIMEZONE_CHANGED, "android.app.action.SCHEDULE_EXACT_ALARM_PERMISSION_STATE_CHANGED")) { Alarms.schedule(c); CheckWorker.start(c) } }
}
