<div align="center">

<img src="docs/cover.jpg" width="820" alt="BarghBan: know before the power goes. A glass shield with a lightning bolt in front of a dark city; only the windows behind the shield are lit">

# BarghBan · برق‌بان

**Knows when your power goes out, warns you in time, and shuts your PC down safely.**

For people in Iran who get their planned outage notices from [@barghemanbot](https://ble.ir/barghemanbot) in the Bale messenger. Windows and Android.

[**Download**](https://github.com/cyphrys/barghban/releases/latest) · [English](#english) · [فارسی](#فارسی) · by [Cyphrys](https://github.com/cyphrys)

<img src="docs/windows-home.png" width="820" alt="BarghBan on Windows: a countdown ring to today's outage, the steps before it, and the day as a power line">

<sub>All names and outages in the pictures are invented. The app itself is in Persian.</sub>

</div>

## English

BarghBan opens your chat with the bot in its own window, reads the outage times and counts down to them.

| Before the outage | What happens on the PC |
|---|---|
| 15 minutes | A red alert with sound, repeated every minute |
| 9 minutes | Programs are asked to close, so you have time to save |
| 5 minutes | Windows shuts down, even if a program is still open. **Unsaved work in it is lost** |

The phone app gives the same alerts, full screen on a locked phone. It does not control your PC.

- **Your own times.** Every time above can be changed. One button keeps the PC on for a single outage, and one switch turns everything off.
- **Several outages a day.** Each one is handled separately. You can also add one by hand, or paste a text message or a line from your electricity company's site.
- **Any name or city.** You pick your subscriber from the messages, by name or bill number. Nothing has to be typed.
- **Always Iran time.** Bot times are read as UTC+3:30 and also shown in your local time if you live elsewhere. Your clock is never changed.
- **Light.** Once today's notice is found, Bale is not opened again until the first day not yet covered, two days at most.
- **Honest.** If Bale cannot be read, it says so instead of showing "no outage".

<p align="center">
  <img src="docs/phone-setup.png" width="240" alt="Phone: the three setup steps">
  <img src="docs/phone-home.png" width="240" alt="Phone: countdown ring, last check and sponsors">
  <img src="docs/phone-alert.png" width="240" alt="Phone: full-screen red alert">
</p>

### Install on Windows

You need 64-bit Windows 10 or 11 and the free [.NET Desktop Runtime 10 (x64)](https://dotnet.microsoft.com/download/dotnet/10.0).

1. Download `BarghBan-Setup.exe` from the [newest release](https://github.com/cyphrys/barghban/releases/latest) and run it. It needs no administrator rights. The file has no paid certificate, so Windows may ask whether to run it.
2. Press «اتصال به بله», sign in to Bale in BarghBan's window and open the bot's chat.
3. BarghBan lists the subscribers it finds in the messages. Press yours. If the bot has not sent a notice yet, press «همین گفت‌وگو را دنبال کن»; the first one is read when it arrives.
4. Run the test in «تنظیمات». It shows every step in under a minute and closes nothing.

BarghBan then starts with Windows and waits next to the clock.

### Install on Android

You need Android 8 or newer. Open `BarghBan.apk` from the [newest release](https://github.com/cyphrys/barghban/releases/latest), allow the installation and notifications, and follow the same three steps. On Xiaomi, Huawei and Samsung phones, also set the app's battery use to "Unrestricted", or the phone may stop it.

### Privacy and safety

- No server, no account of its own, no tracking and no ads.
- Its Bale window opens only `web.bale.ai`. BarghBan only reads the chat you chose and never sends a message.
- Your Bale sign-in and settings stay on your device. On Windows the settings file is encrypted for your user.
- It uses Windows' normal shutdown. It never starts one after the outage time has passed, and always warns for at least 60 seconds first.

### Good to know

- If the bot changes a notice after it was read, BarghBan sees that only at its next check. Press «بررسی دوباره» to look right away.
- BarghBan understands many wordings, dates and time formats. If a message still cannot be read, it says so; please [open an issue](https://github.com/cyphrys/barghban/issues) with the text, without your name and bill number.
- In some provinces the bot does not announce every outage. Add those by hand.
- The shutdown steps are tested with simulated outages. Save your work when the first alert comes, and don't rely on this app alone for anything critical.
- This is an independent project. It is not connected to Bale, the bot or any electricity company.

### Sponsors

- **VISU**: [t.me/VISUWEB](https://t.me/VISUWEB)
- **PC Gaming Hub**: [t.me/pcgaminghub](https://t.me/pcgaminghub)

### Build it yourself

- `windows/`: .NET 10, WPF and WebView2. Run the tests with `dotnet run --project windows/Tests`. Publish with `dotnet publish windows/App -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:PublishReadyToRun=true -p:IncludeNativeLibrariesForSelfExtract=true -o out/app`, then compile `windows/Setup/setup.nsi` with NSIS 3.
- `android/`: Kotlin and Jetpack Compose. Run `gradlew :app:testDebugUnitTest :app:assembleDebug`.
- Programs that only hide next to the clock when closed can stay open. [Glasschat](https://github.com/cyphrys/glasschat) is closed fully.

[MIT licence](LICENSE). Font: [Estedad](https://github.com/aminabedi68/Estedad), under the [SIL Open Font License](licenses).

---

<div dir="rtl">

## فارسی

**برق‌بان می‌داند برق شما کِی قطع می‌شود، به‌موقع هشدار می‌دهد و رایانه را سالم خاموش می‌کند.**

این برنامه برای کسانی است که پیام خاموشی برنامه‌ریزی‌شده را از ربات [@barghemanbot](https://ble.ir/barghemanbot) در پیام‌رسان بله می‌گیرند. برای ویندوز و اندروید.

برق‌بان گفت‌وگوی شما با ربات را در پنجرهٔ خودش باز می‌کند، ساعت خاموشی را می‌خواند و تا آن زمان شمارش معکوس نشان می‌دهد.

| پیش از قطع برق | روی رایانه چه می‌شود |
|---|---|
| ۱۵ دقیقه | هشدار قرمز و صدادار که هر دقیقه تکرار می‌شود |
| ۹ دقیقه | از برنامه‌ها خواسته می‌شود بسته شوند تا وقت ذخیره داشته باشید |
| ۵ دقیقه | ویندوز خاموش می‌شود، حتی اگر برنامه‌ای باز مانده باشد. **کار ذخیره‌نشدهٔ آن از دست می‌رود** |

برنامهٔ گوشی همین هشدارها را می‌دهد و روی گوشی قفل‌شده تمام‌صفحه است. رایانه را کنترل نمی‌کند.

- **زمان‌ها دست شماست.** همهٔ زمان‌های بالا عوض می‌شوند. با یک دکمه رایانه برای یک خاموشی روشن می‌ماند و با یک کلید همه‌چیز متوقف می‌شود.
- **چند خاموشی در روز.** هرکدام جدا دنبال می‌شود. خاموشی را دستی هم می‌توانید اضافه کنید، یا متن پیامک و سایت شرکت برق را بچسبانید.
- **هر نام و هر شهر.** مشترک خود را از روی نام یا شناسهٔ قبض از میان پیام‌ها انتخاب می‌کنید. لازم نیست چیزی بنویسید.
- **همیشه به وقت ایران.** ساعت‌های ربات به وقت ایران خوانده می‌شود و اگر جای دیگری باشید، به وقت محل شما هم نشان داده می‌شود. ساعت دستگاه هرگز تغییر نمی‌کند.
- **سبک.** وقتی پیام امروز پیدا شد، بله تا اولین روزی که هنوز معلوم نیست دوباره باز نمی‌شود؛ حداکثر دو روز.
- **روراست.** اگر بله خوانده نشود، همین را می‌گوید و به‌اشتباه نمی‌نویسد «خاموشی ندارید».

### نصب روی ویندوز

به ویندوز ۱۰ یا ۱۱ شصت‌وچهار بیتی و [‎.NET Desktop Runtime 10 (x64)‎](https://dotnet.microsoft.com/download/dotnet/10.0) رایگان نیاز دارید.

۱. فایل `BarghBan-Setup.exe` را از [تازه‌ترین نسخه](https://github.com/cyphrys/barghban/releases/latest) بگیرید و اجرا کنید. دسترسی مدیر نمی‌خواهد. چون گواهی پولی ندارد، ممکن است ویندوز بپرسد اجرا شود یا نه.

۲. «اتصال به بله» را بزنید، در پنجرهٔ برق‌بان وارد بله شوید و گفت‌وگوی ربات را باز کنید.

۳. برق‌بان نام مشترک‌هایی را که در پیام‌ها پیدا می‌کند نشان می‌دهد. نام خود را بزنید. اگر ربات هنوز پیامی نفرستاده، «همین گفت‌وگو را دنبال کن» را بزنید؛ اولین پیام که برسد خوانده می‌شود.

۴. در «تنظیمات» آزمایش را اجرا کنید. همهٔ مراحل را در کمتر از یک دقیقه نشان می‌دهد و چیزی را نمی‌بندد.

از آن پس برق‌بان با ویندوز اجرا می‌شود و کنار ساعت می‌ماند.

### نصب روی اندروید

به اندروید ۸ یا بالاتر نیاز دارید. فایل `BarghBan.apk` را از [تازه‌ترین نسخه](https://github.com/cyphrys/barghban/releases/latest) باز کنید، اجازهٔ نصب و اعلان را بدهید و همان سه قدم را انجام دهید. در گوشی‌های شیائومی، هواوی و سامسونگ، مصرف باتری برنامه را هم روی «نامحدود» بگذارید؛ وگرنه گوشی ممکن است آن را متوقف کند.

### حریم خصوصی و ایمنی

- سرور، حساب کاربری جدا، ردیابی و تبلیغ ندارد.
- پنجرهٔ بلهٔ آن فقط `web.bale.ai` را باز می‌کند. برق‌بان فقط گفت‌وگویی را که انتخاب کرده‌اید می‌خواند و هرگز پیامی نمی‌فرستد.
- ورود شما به بله و تنظیمات روی دستگاه خودتان می‌ماند. در ویندوز، فایل تنظیمات برای کاربر شما رمزگذاری می‌شود.
- از خاموش کردن عادی ویندوز استفاده می‌کند. بعد از ساعت قطع برق هرگز رایانه را خاموش نمی‌کند و همیشه دست‌کم ۶۰ ثانیه پیش از آن هشدار می‌دهد.

### خوب است بدانید

- اگر ربات پیامی را بعد از خوانده شدن عوض کند، برق‌بان آن را در بررسی بعدی می‌بیند. برای دیدن فوری، «بررسی دوباره» را بزنید.
- برق‌بان شکل‌های گوناگون پیام، تاریخ و ساعت را می‌فهمد. اگر پیامی باز هم خوانده نشد، همین را می‌گوید؛ لطفاً متن آن را بدون نام و شناسهٔ قبض در [بخش Issues](https://github.com/cyphrys/barghban/issues) بفرستید.
- در بعضی استان‌ها ربات همهٔ خاموشی‌ها را اعلام نمی‌کند. آن‌ها را دستی اضافه کنید.
- مراحل خاموش شدن با خاموشی‌های شبیه‌سازی‌شده آزمایش شده است. با اولین هشدار کارتان را ذخیره کنید و برای کارهای حیاتی فقط به این برنامه تکیه نکنید.
- این پروژه مستقل است و به بله، ربات یا هیچ شرکت برقی وابسته نیست.

### حامیان

- **VISU**: ‎[t.me/VISUWEB](https://t.me/VISUWEB)
- **PC Gaming Hub**: ‎[t.me/pcgaminghub](https://t.me/pcgaminghub)

ساختهٔ [Cyphrys](https://github.com/cyphrys)، رایگان و متن‌باز با [مجوز MIT](LICENSE).

</div>
