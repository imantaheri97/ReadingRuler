<p align="center"><img src="logo.png" width="82" alt="Reading Ruler"></p>
<h1 align="center">چشم‌یار | Reading Ruler</h1>
<p align="center">A quiet, click-through reading guide for Windows 10 and 11.</p>
<p align="center"><b>Windows desktop · Portable · C# · Offline</b></p>

![Reading Ruler settings with a live Persian reading preview](settings.png)

## راهنمای فارسی

فایل ZIP را در پوشه‌ای با اجازهٔ نوشتن باز کنید. در بستهٔ پرتابل روی **ReadingRuler.exe** و در نسخهٔ سورس پس از اجرای **build.cmd** روی **dist/ReadingRuler.exe** دوبار کلیک کنید. برنامه ابتدا کنار ساعت، احتمالاً زیر فلش آیکون‌های مخفی، اجرا می‌شود. نشانگر را روی خط دلخواه ببرید و **Ctrl + Alt + R** را بزنید.

| میان‌بر پیش‌فرض | عملکرد | Default action |
|---|---|---|
| Ctrl + Alt + R | نمایش یا پنهان کردن | Toggle ruler |
| Ctrl + Alt + L | قفل یا دنبال کردن موس | Lock or follow |
| Ctrl + Alt + ↑ | یک ارتفاع نوار بالا و قفل | Step up and lock |
| Ctrl + Alt + ↓ | یک ارتفاع نوار پایین و قفل | Step down and lock |
| Ctrl + Alt + Esc | فقط پنهان کردن | Hide immediately |

کلیک چپ روی آیکون چشم، نوار را روشن یا خاموش می‌کند. با کلیک راست، تنظیمات، فرمان‌های نوار و خروج در دسترس‌اند. اگر ترکیبی اشغال بود، از دو فهرست روبه‌روی فرمان، کلیدهای کمکی و کلید اصلی را عوض کنید و ذخیره را بزنید. اگر هنگام شروع ثبت میان‌برها شکست بخورد، تا ذخیرهٔ یک مجموعهٔ معتبر از آیکون استفاده کنید. اگر تغییر هنگام اجرا رد شود، مجموعهٔ قبلی فعال می‌ماند.

ارتفاع از ۱۲ تا ۲۰۰ واحد مستقل از DPI، تیرگی از ۰ تا ۸۵ درصد و رنگ لبه قابل تنظیم‌اند. پیش‌فرض‌ها ۴۰، ۲۸ درصد و سبزآبی‌اند. برای متن تیره روی زمینهٔ روشن می‌توانید تیرگی را افزایش دهید. روی زمینهٔ تاریک رنگ لبه را روشن‌تر انتخاب کنید. در حالت قفل نوار روی صفحه ثابت است و متن با اسکرول از زیر آن می‌گذرد. پنهان کردن، قفل را آزاد می‌کند.

پنجرهٔ تنظیمات پیش‌نمایش زنده دارد. روی یکی از پنج رنگ یا دکمهٔ سه‌نقطه برای رنگ سفارشی کلیک کنید. دکمهٔ «پیش‌فرض‌ها» مقادیر اولیه را برمی‌گرداند. تغییرات فقط بعد از ذخیره اعمال می‌شوند.

تنظیمات در ReadingRuler.ini کنار برنامه ذخیره می‌شوند. برای بازگشت به پیش‌فرض‌ها پس از خروج نام آن را عوض کنید. برنامه به نصب، دسترسی مدیر یا اینترنت نیاز ندارد. موقعیت موس را فقط هنگام نمایش می‌خواند. از متن، تصویر صفحه، کلیدهای تایپ‌شده و کلیپ‌بورد اطلاعاتی جمع نمی‌کند. اجرای خودکار یا تغییر تنظیمات ویندوز ندارد.

![Reading demo from version 1.0](demo.png)

## English guide

Extract the archive to a writable folder. Run **ReadingRuler.exe** (after running **build.cmd**, look under **dist** in a source checkout). Look for the eye icon in the notification area or its overflow. Move the pointer to a line and press **Ctrl + Alt + R**. See the shortcut table above.

Left-click the icon to toggle. Right-click for **Settings**, commands or **Exit**. The preview updates before saving. Pick one of five swatches or use the three dots for a custom color. The lower left text button on the white panel restores defaults. The three appearance controls in order are height (12–200 device-independent units), dimming (0–85%) and edge color. Defaults are 40, 28% and teal. Choose modifiers and a key for each command in table order and click **ذخیره تغییرات** (Save) on the bottom right. If a shortcut is unavailable at startup, use the tray until you save a valid set. A rejected edit keeps the previous bindings. Preferences stay in ReadingRuler.ini beside the EXE. Rename it after exiting to reset.

Only the pointer monitor is used. Lock pins the band to that display while the document scrolls underneath. Steps use the configured height. Hide unlocks the ruler and stops the timer. No text detection, screen capture, typing hook, clipboard access, network, startup entry or system changes in the portable app. Exclusive fullscreen is outside scope.

### Build and verify

Windows 10/11 with the built-in .NET Framework 4.x desktop runtime. C# WinForms and Win32 layered windows. Run **build.cmd** from the source bundle to compile locally with the Framework compiler. No package restore. The executable is unsigned.

**build.cmd test** also builds a separate developer utility **dist/Check.exe**. Exit the normal app before testing. This utility captures the sample window rectangle once to create demo.png. Keep it unobstructed. Only the test utility contains capture code. The status window shows visibility, lock and vertical position. Use Exit to finish and check dist/results.txt. The HTML and PDF fixtures are local files.

### دامنهٔ آزمون / Validation

آزمون‌ها با نسخهٔ تست ساخته‌شده از همان سورس، روی یک نمایشگر انجام شد. چند نمایشگر، تغییر DPI و تغییر تم واقعی هنوز به بررسی نیاز دارند.

Version 1.0 integration checks on Windows build 26300, one 2560 × 1440 display. Tests used the same Ruler class in a harness. Verified web input in Chrome, web scroll in Edge, PDF page input and scroll in Edge, and document input and scrolling in Word. Verified toggle, focus, lock, step, emergency hide, shortcut conflict and release on exit. Negative coordinates were synthetic. Still check mixed scaling, monitor removal, light/dark switching, drag selection, tray exit and Windows 10 on hardware.


### Development

Run these commands from a Windows command prompt at the repository root.

~~~bat
build.cmd test
dist\Check.exe --smoke
~~~

The smoke test checks boundaries, duplicate shortcuts, control creation and restoring default height and dimming. It opens its own settings window briefly. Run **dist/Check.exe --preview** to render settings.png from that window. Running the utility without arguments starts the interactive overlay test described above. The sample screenshot in this guide is from 1.0. Version 1.1 uses a slightly cooler shade.

The Windows workflow builds and checks pull requests and uploads a build artifact. It does not create a public release.

## مجوز | License

این پروژه با [مجوز MIT](LICENSE) ارائه می‌شود. استفادهٔ شخصی و تجاری، تغییر و توزیع مجاز است. در نسخه‌ها یا بخش‌های عمدهٔ نرم‌افزار، اعلان حق نشر و متن مجوز را حفظ کنید.

Released under the [MIT License](LICENSE). Keep the copyright and permission notices in copies or substantial portions of the software.
