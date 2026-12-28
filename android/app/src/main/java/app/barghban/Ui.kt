package app.barghban

import androidx.compose.foundation.*
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.alpha
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.drawWithCache
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.*
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.platform.LocalLayoutDirection
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.semantics.clearAndSetSemantics
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.font.Font
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.*

// Night green, the same as the Windows app. The glass is light on a gradient, not a live blur, so scrolling stays smooth on old phones.
val Deep = Color(0xFF06302A); val Green = Color(0xFF2BE0AC); val Ink = Color.White; val Quiet = Color(0xFFBAD8CD); val Rule = Color(0x26FFFFFF); val Bad = Color(0xFFFFB0B6); val Warm = Color(0xFFFFD98A); val Night = Color(0xFF03231C); val Clear = Color.Transparent
val Accent = Brush.verticalGradient(listOf(Color(0xFF5CF2C6), Color(0xFF1CC795))); val Key = Brush.verticalGradient(listOf(Color(0x40FFFFFF), Color(0x1AFFFFFF))); val Rim = Brush.linearGradient(0f to Color(0x80FFFFFF), 0.55f to Color(0x24FFFFFF), 1f to Color(0x40FFFFFF)); val Glass = Brush.linearGradient(listOf(Color(0x30FFFFFF), Color(0x12FFFFFF)))
val Estedad = FontFamily(Font(R.font.estedad_regular), Font(R.font.estedad_medium, FontWeight.Medium), Font(R.font.estedad_bold, FontWeight.Bold), Font(R.font.estedad_extrabold, FontWeight.ExtraBold))

@Composable fun Theme(content: @Composable () -> Unit) = MaterialTheme(darkColorScheme(primary = Green, onPrimary = Night, background = Deep, surface = Deep, onSurface = Ink)) { CompositionLocalProvider(LocalLayoutDirection provides LayoutDirection.Rtl, LocalTextStyle provides TextStyle(fontFamily = Estedad), content = content) }
@Composable fun T(s: String, size: TextUnit = 15.sp, c: Color = Ink, w: FontWeight = FontWeight.Normal, m: Modifier = Modifier, a: TextAlign? = null) = Text(s, m, c, fontSize = size, fontWeight = w, fontFamily = Estedad, lineHeight = size * 1.6f, textAlign = a)

/** The night behind the glass: one gradient and two soft lights, drawn once and kept. Red while an outage is close. */
fun Modifier.backdrop(red: Boolean) = drawWithCache {
    val base = Brush.verticalGradient(if (red) listOf(Color(0xFF5C0B1A), Color(0xFF1F0409)) else listOf(Color(0xFF07382F), Color(0xFF031512))); val a = if (red) Color(0xFFF0384C) else Color(0xFF16BE90); val b = if (red) Color(0xFFB0204A) else Color(0xFF0D7F86)
    fun glow(c: Color, k: Float, x: Float, y: Float, r: Float) = Brush.radialGradient(0f to c.copy(k), 0.45f to c.copy(k * 0.42f), 1f to c.copy(0f), center = Offset(size.width * x, size.height * y), radius = size.maxDimension * r)
    val one = glow(a, 0.85f, 0.92f, 0f, 0.46f); val two = glow(b, 0.55f, 0f, 0.55f, 0.42f)
    onDrawBehind { drawRect(base); drawRect(one); drawRect(two) }
}
fun Modifier.glass(r: Dp = 24.dp, fill: Brush = Glass) = clip(RoundedCornerShape(r)).background(fill).border(1.dp, Rim, RoundedCornerShape(r))
@Composable fun Card(m: Modifier = Modifier, pad: PaddingValues = PaddingValues(18.dp, 16.dp), content: @Composable ColumnScope.() -> Unit) = Column(m.fillMaxWidth().glass().padding(pad), content = content)

@Composable private fun Press(s: String, m: Modifier, on: Boolean, fill: Brush, edge: Brush, fg: Color, w: FontWeight, icon: Int?, click: () -> Unit) = Row(m.heightIn(min = 48.dp).alpha(if (on) 1f else 0.42f).clip(RoundedCornerShape(17.dp)).background(fill).border(1.dp, edge, RoundedCornerShape(17.dp)).clickable(on, role = Role.Button, onClick = click).padding(horizontal = 18.dp), Arrangement.Center, Alignment.CenterVertically) {
    if (icon != null) { Icon(androidx.compose.ui.res.painterResource(icon), null, Modifier.size(18.dp), fg); Spacer(Modifier.width(8.dp)) }; T(s, 14.5.sp, fg, w) }
@Composable fun Main(s: String, m: Modifier = Modifier, on: Boolean = true, fill: Brush = Accent, fg: Color = Night, click: () -> Unit) = Press(s, m, on, fill, SolidColor(Color(0x8CFFFFFF)), fg, FontWeight.Bold, null, click)
@Composable fun Side(s: String, fg: Color = Ink, m: Modifier = Modifier, on: Boolean = true, icon: Int? = null, click: () -> Unit) = Press(s, m, on, Key, Rim, fg, FontWeight.Medium, icon, click)

/** Fixed-width digit cells, so the countdown never jumps. Size follows the space, not the phone's font setting. */
const val HOURS = 4.7f; const val MINUTES = 3.05f
@Composable fun Countdown(seconds: Long, size: Dp, c: Color = Color.White) {
    val s = maxOf(0, seconds); val t = (if (s >= 3600) "%02d:%02d:%02d".format(java.util.Locale.ROOT, s / 3600, s / 60 % 60, s % 60) else "%02d:%02d".format(java.util.Locale.ROOT, s / 60, s % 60)); val z = with(LocalDensity.current) { size.toSp() }
    CompositionLocalProvider(LocalLayoutDirection provides LayoutDirection.Ltr) { Row(Modifier.clearAndSetSemantics { contentDescription = Fa.span((s + 59) / 60) }, verticalAlignment = Alignment.CenterVertically) { t.forEach { Text(Fa.digits(it.toString()), Modifier.width(size * (if (it == ':') 0.3f else 0.68f)), c, fontSize = z, lineHeight = z * 1.25f, fontFamily = Estedad, fontWeight = FontWeight.ExtraBold, textAlign = TextAlign.Center) } } }
}

/** Time left as a glowing ring: the last 12 hours like a clock face, then the warning minutes, then the outage itself. */
@Composable fun Ring(part: () -> Float, red: Boolean, m: Modifier) = Canvas(m) {
    val w = 13.dp.toPx(); val pad = 18.dp.toPx(); val box = Size(size.width - pad * 2, size.height - pad * 2); val at = Offset(pad, pad); val r = box.width / 2; val c = if (red) Color.White else Green
    drawCircle(Color(0x0FFFFFFF), r); drawCircle(Color(0x26FFFFFF), r, style = Stroke(w)); drawCircle(Color(0x40FFFFFF), r + w / 2, style = Stroke(1.dp.toPx())); drawCircle(Color(0x40FFFFFF), r - w / 2, style = Stroke(1.dp.toPx()))
    val sweep = part().coerceIn(0f, 1f) * 360; if (sweep > 0) listOf(c.copy(0.09f) to w * 2.8f, c.copy(0.15f) to w * 1.95f, c to w, Color(0x99E9FFF8) to w * 0.2f).forEach { (k, t) -> drawArc(k, -90f, sweep, false, at, box, style = Stroke(t, cap = StrokeCap.Round)) }
}
