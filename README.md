<p align="center"><img src="logo.png" width="82" alt="Reading Ruler"></p>
<h1 align="center">چشم‌یار | Reading Ruler</h1>
<p align="center">An offline, click-through reading guide for Windows 10 and 11.</p>
<p align="center"><b>1.2.0 · Portable · C# · MIT</b></p>

![تنظیمات چشم‌یار با پیش‌نمایش تعاملی](settings.png)

## شروع مطالعه

فایل ZIP ویندوز را در یک پوشهٔ قابل نوشتن استخراج کن و **ReadingRuler.exe** را اجرا کن. آیکون چشم کنار ساعت یا داخل فهرست آیکون‌های مخفی است. نشانگر را روی سطر دلخواه ببر و **Ctrl + Alt + R** را بزن.

برای ارتقا از ۱.۱ ابتدا از منوی کنار ساعت «خروج» را بزن. برای حفظ تنظیمات، فایل ReadingRuler.ini قبلی را کنار برنامهٔ جدید نگه دار. نسخهٔ ۱.۲ قالب قدیمی را می‌خواند و هنگام ذخیره قالب جدید را می‌نویسد. اگر می‌خواهی بعداً به نسخهٔ قبلی برگردی، یک کپی از تنظیمات قبلی نگه دار.

### چهار حالت مطالعه

| حالت | کاربرد | Mode |
|---|---|---|
| تمرکز | اطراف سطر تیره می‌شود. خود متن بین دو لبه بدون تغییر می‌ماند. | Focus |
| ماژیک | یک نوار رنگی شفاف روی سطر می‌افتد. | Highlight |
| زیرخط | فقط زیر سطر یک خط با ضخامت دلخواه می‌بینی. | Underline |
| پرده | فقط پایین سطر تیره می‌شود و متن قبلی خوانا می‌ماند. | Curtain |

- **کلیک چپ روی آیکون چشم** نوار را روشن و خاموش می‌کند. **کلیک با دکمهٔ وسط موس** به حالت بعدی می‌رود.
- **راست‌کلیک روی آیکون** برای انتخاب مستقیم «حالت مطالعه»، باز کردن «تنظیمات» و خروج است.
- در تب **نمایش**، موس را روی متن نمونه حرکت بده. ارتفاع نوار و رنگ بین حالت‌ها مشترک‌اند. شدت هر افکت جدا ذخیره می‌شود. با چرخ موس روی لغزنده یا دکمه‌های مثبت و منفی می‌توانی مقدار را دقیق تنظیم کنی.
- دکمهٔ ماه و خورشید فقط پوستهٔ تنظیمات و نمونهٔ مطالعه را عوض می‌کند. تغییرات پنجره پس از «ذخیره تغییرات» اعمال می‌شوند. هنگام ویرایش، نوار اصلی موقتاً پنهان می‌شود و پس از بستن پنجره، قفل قبلی حفظ می‌شود.

### میان‌برها

| پیش‌فرض | عملکرد | Action |
|---|---|---|
| Ctrl + Alt + R | نمایش یا پنهان کردن | Toggle |
| Ctrl + Alt + L | قفل یا دنبال کردن موس | Lock or follow |
| Ctrl + Alt + ↑ | یک ارتفاع نوار بالا و قفل | Step up and lock |
| Ctrl + Alt + ↓ | یک ارتفاع نوار پایین و قفل | Step down and lock |
| Ctrl + Alt + Esc | پنهان کردن فوری | Hide immediately |
| Off | رفتن به حالت بعدی | Cycle reading modes |

برای فعال کردن فرمان ششم در تب «میان‌برها» برای «حالت بعدی» به‌جای Off یک کلید و سپس کلیدهای کمکی را انتخاب کن. اگر ترکیبی اشغال بود، آن را تغییر بده و دوباره ذخیره کن. در شروع برنامه اگر ثبت میان‌برها ممکن نباشد، آیکون کنار ساعت همچنان کار می‌کند.

![Dark theme with Highlight mode](night.png)

## English guide

Extract the Windows ZIP into a writable folder and run **ReadingRuler.exe**. If upgrading, exit the previous tray instance first. Keep its ReadingRuler.ini next to the executable to import your settings. Back up the old INI before saving if you plan to downgrade.

Use **Ctrl + Alt + R** to toggle the ruler. Left-click the eye in the notification area to toggle, middle-click to cycle modes, or right-click for mode selection, Settings and Exit. You can also launch the app with the `--settings` argument. The interface is in Persian.

**From right to left** the four cards choose Focus (dim above and below), Highlight (tint the line), Underline (guide below the line) and Curtain (dim only below the line). Hover over the sample text to preview. The first slider adjusts the shared band height (12–200 logical pixels). The second controls the current mode, with separate values for focus dimming (0–85%), highlight strength (5–65%), underline thickness (1–8 logical pixels) and curtain dimming (0–85%). Use the wheel or +/− for fine adjustments. The multicolor button opens the custom color picker. The moon/sun button changes the settings theme.

**Shortcuts** are on the keyboard tab. See the table above. Cycle is unassigned by default. Change the last row from Off to a key, then select its modifiers. The bottom-right button saves, the adjacent one cancels and the bottom-left one restores defaults in the editor. An unavailable shortcut leaves previous bindings in place.

Only the monitor under the pointer is used. Lock pins the position on that display. The step commands move by one band height and lock. Editing settings temporarily suspends the overlay. Hiding unlocks the ruler and stops its timer.

### Privacy and build

The portable app has no screen capture, OCR, keyboard recording, clipboard access, network access, startup entry or system font installation. It only registers the chosen shortcuts. Exclusive fullscreen is outside scope. This Windows executable is unsigned.

Build from the source ZIP with the Windows .NET Framework 4.x MSBuild and compiler. The WPF settings and fonts are packaged inside the executable. WinForms and Win32 manage the tray and click-through panes. No NuGet restore is needed.

~~~bat
build.cmd test
dist\Check.exe --smoke
dist\Check.exe --overlay
dist\Check.exe --preview
~~~

- **build.cmd** alone produces dist/ReadingRuler.exe.
- **--smoke** checks settings, font loading, button feedback, keyboard options, legacy preferences, and simulated layouts.
- **--overlay** runs a local interactive-desktop check using a test window. It checks actual pane bounds, focus, hit testing, lock, mode switching, settings suspension and hide. Close other always-on-top windows for this check.
- **--preview** renders the settings views to PNGs under dist. Combine flags in one invocation to keep a single dist/results.txt.
- Running **Check.exe without flags** starts the older interactive demo test. It captures the sample rectangle once for demo.png. Keep the sample unobstructed. Only the test utility contains capture code.

The Windows workflow builds the app and runs the smoke checks. Real mixed-DPI displays, monitor unplugging and Windows 10 need separate hardware checks.

## مجوز | License

کد چشم‌یار با [مجوز MIT](LICENSE) منتشر می‌شود. نام و مجوز فونت وزیرمتن در [مجوز فونت](Fonts/OFL.txt) آمده است.

Code is covered by the [MIT License](LICENSE). Keep the copyright and permission notices when redistributing it. The bundled [Vazirmatn](https://github.com/rastikerdar/vazirmatn/tree/v33.003) Regular and Bold fonts are copyright 2015 The Vazirmatn Project Authors and are distributed under the [SIL Open Font License 1.1](Fonts/OFL.txt).
