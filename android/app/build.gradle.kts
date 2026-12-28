import java.util.Properties
plugins { id("com.android.application"); id("org.jetbrains.kotlin.plugin.compose") }
// The signing key lives outside the source: BARGHBAN_SIGNING points to its properties file. Without it the release build is unsigned.
val signing = Properties().apply { System.getenv("BARGHBAN_SIGNING")?.let { file(it) }?.takeIf { it.exists() }?.inputStream()?.use { load(it) } }
android {
    namespace = "app.barghban"
    compileSdk { version = release(37) { minorApiLevel = 2 } }
    defaultConfig { applicationId = "app.barghban"; minSdk = 26; targetSdk = 36; versionCode = 5; versionName = "1.4.0" }
    if (signing.isNotEmpty()) signingConfigs { create("own") { storeFile = file(signing.getProperty("storeFile")); storePassword = signing.getProperty("storePassword"); keyAlias = signing.getProperty("keyAlias"); keyPassword = signing.getProperty("keyPassword") } }
    buildTypes { release { isMinifyEnabled = true; isShrinkResources = true; proguardFiles(getDefaultProguardFile("proguard-android-optimize.txt")); signingConfigs.findByName("own")?.let { signingConfig = it } } }
    compileOptions { sourceCompatibility = JavaVersion.VERSION_17; targetCompatibility = JavaVersion.VERSION_17 }
    buildFeatures { compose = true; buildConfig = true }
    dependenciesInfo { includeInApk = false; includeInBundle = false }
}
dependencies {
    implementation(platform("androidx.compose:compose-bom:2026.12.00"))
    implementation("androidx.compose.ui:ui"); implementation("androidx.compose.foundation:foundation"); implementation("androidx.compose.material3:material3")
    implementation("androidx.core:core-ktx:1.20.0"); implementation("androidx.activity:activity-compose:1.13.0"); implementation("androidx.work:work-runtime:2.12.0")
    implementation("org.jetbrains.kotlinx:kotlinx-coroutines-android:1.11.0")
    testImplementation("junit:junit:4.13.2")
}
