package app.barghban

import android.app.NotificationManager
import android.content.Intent
import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.SystemBarStyle
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.compose.foundation.layout.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.SolidColor
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import kotlinx.coroutines.delay
import java.time.Instant

/** Full-screen red alert, also over the lock screen. It shows only the outage time, nothing private. */
class AlertActivity : ComponentActivity() {
    private var start by mutableLongStateOf(0); private var test by mutableStateOf(false)
    private fun take(i: Intent) { start = i.getLongExtra("start", 0); test = i.getBooleanExtra("test", false) }
    override fun onNewIntent(i: Intent) { super.onNewIntent(i); take(i) }
    override fun onCreate(b: Bundle?) {
        super.onCreate(b); enableEdgeToEdge(SystemBarStyle.dark(0), SystemBarStyle.dark(0)); if (android.os.Build.VERSION.SDK_INT >= 27) { setShowWhenLocked(true); setTurnScreenOn(true) }; take(intent)
        setContent { Theme {
            var now by remember { mutableLongStateOf(Instant.now().epochSecond) }; LaunchedEffect(Unit) { while (true) { now = Instant.now().epochSecond; if (now >= start) finish(); delay(250) } }
            Column(Modifier.fillMaxSize().backdrop(true).systemBarsPadding().padding(28.dp, 40.dp), Arrangement.SpaceBetween) {
                Column { if (test) T("آزمایش است؛ برقی قطع نمی‌شود", 15.sp, Color(0xFFFFD9DC), FontWeight.Medium); T("برق به‌زودی قطع می‌شود", 28.sp, Color.White, FontWeight.ExtraBold) }
                Column { BoxWithConstraints { Countdown(start - now, maxWidth / MINUTES) }; val t = Instant.ofEpochSecond(start); T("ساعت ${IranTime.local(t)}" + if (IranTime.sameClock(t)) "" else "، به وقت ایران ${IranTime.clock(t)}", 18.sp, Color.White, FontWeight.Medium); T("کارهایتان را ذخیره کنید و رایانه و وسایل حساس را خاموش کنید.", 16.sp, Color.White) }
                Column(verticalArrangement = Arrangement.spacedBy(12.dp)) {
                    Main("بستن تا هشدار بعدی", Modifier.fillMaxWidth().height(60.dp), fill = SolidColor(Color.White), fg = Color(0xFF8E0C1C)) { getSystemService(NotificationManager::class.java).cancel(Alarms.NOTE); finish() }
                    if (!test) Side("برای این خاموشی دیگر هشدار نده", Color.White, Modifier.fillMaxWidth().height(60.dp)) { Alarms.mute(this@AlertActivity, start / 60); finish() }
                }
            }
        } }
    }
}
