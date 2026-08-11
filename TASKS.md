# Tasks — PrayerApp

> **How to add tasks:** Each milestone is a `##` section. Tasks are `- [ ]` items. Add new milestones as needed using the template at the bottom.

---

## M1: Core Prayer Times
- [x] Prayer times fetching from API (Fajr, Sunrise, Dhuhr, Asr, Maghrib, Isha)
- [x] Location detection via ip-api.com
- [x] Daily caching of prayer times
- [x] Daily job to pre-fetch next day at 1 AM
- [x] MainWindow with prayer list and live countdown
- [x] Date, Hijri date, loading/error states

## M2: Widget System
- [x] Draggable overlay widget (Compact / Full / Minimal modes)
- [x] Widget mode switching from context menu
- [x] Widget position and opacity persistence
- [x] Widget close button disables from tray menu
- [x] Live countdown per widget mode
- [x] Ramadan mode (Suhoor/Iftar countdown variants)

## M3: Alarms & Notifications
- [x] Per-prayer `System.Timers.Timer` alarm scheduling
- [x] Alarm popup window with adhan sound
- [x] Adhan sound selection (system / built-in / custom file)
- [ ] Adhan test button (in Settings — M4)
- [x] Snooze functionality (1 / 5 / 10 / 15 / 30 min)
- [x] Per-prayer enable/disable toggle
- [x] Per-prayer offset (0 / 5 / 10 / 15 / 20 / 30 min)
- [x] Reschedule alarms via tray menu

## M4: Settings & Persistence
- [x] JSON settings at `%LOCALAPPDATA%\PrayerApp\settings.json`
- [x] Consolidated settings panel in MainWindow (sidebar tab)
- [x] Theme switching (Dark / Light / Ramadan)
- [x] Widget toggle in settings
- [x] Azkar toggle and interval/dismiss controls
- [x] Calendar and Quran log toggles
- [x] Startup registration via Windows Registry
- [x] Tasbih counter persistence
- [x] Per-prayer alarm offsets with AlarmRow UserControl
- [x] Adhan test button in settings

## M5: Islamic Calendar
- [x] `IslamicCalendarHelper` with 12 months + events data
- [x] Event calculation (30-day months assumption)
- [x] Consolidated calendar panel in MainWindow (sidebar tab)
- [x] Calendar navigation (prev/next month)
- [x] Tray menu entry (guarded by `ShowCalendar` setting)

## M6: Quran Reading Log
- [x] `QuranReadingTracker` with `Dictionary<string,int>` storage
- [x] Daily page logging (max 604 pages)
- [x] Weekly total
- [x] Monthly total
- [x] All-time total and juz calculation (20 pages = 1 juz)
- [x] Streak tracking
- [x] Consolidated Quran panel in MainWindow (sidebar tab)
- [x] Tray menu entry (guarded by `ShowQuranLog` setting)

## M7: Azkar Reminders
- [x] Static collection of 22 adhkar with Arabic + transliteration
- [x] Random selection on each popup
- [x] AzkarPopup auto-dismiss timer
- [x] Toggle from tray menu and settings
- [x] Configurable interval (default 30 min) and dismiss timeout (default 15 sec)
- [x] Timer in `App.xaml.cs`

## M8: Themes
- [x] Light.xaml resource dictionary
- [x] Dark.xaml resource dictionary
- [x] Ramadan.xaml special theme
- [x] Runtime theme swap via `App.ApplyTheme()`

## M9: Tasbih Counter
- [x] Consolidated tasbih panel in MainWindow (sidebar tab) with tap/sub/reset
- [x] Persistence per tasbih name (TasbihTracker)

## M10: Single-Window Consolidation
- [x] Rewrite MainWindow.xaml with sidebar navigation (5 tabs)
- [x] Rewrite MainWindow.xaml.cs with handlers for all sections
- [x] Create AlarmRow UserControl for per-prayer alarm settings rows
- [x] Add NavigateTo() method for programmatic tab switching
- [x] Update tray menu to navigate MainWindow tabs instead of opening separate windows
- [x] Delete orphaned standalone window files (CalendarWindow, QuranLogWindow, TasbihWindow, SettingsWindow, PrayerAlarmRow)
- [x] Fix NullReferenceException on startup (OnSOpacityChanged null guard)
- [x] Single left-click tray icon opens MainWindow directly

## M11: Prayer Times Enhancements
- [x] Calculation method selector (currently hardcoded to method 5 — add Shafi, Hanafi, Hanbali, Maliki, etc.)
- [x] Manual time override for each individual prayer
- [x] Pre-prayer notification (configurable alert X minutes before each prayer)
- [x] 12h / 24h time format toggle in settings

## M12: Quran Reader & Audio
- [x] Full surah list with Arabic names, English names, ayah counts, and revelation type
- [x] Surah/ayah search and quick navigation
- [x] Bookmarking system (last read position + custom bookmarks)
- [x] Daily ayah notification with brief tafsir
- [x] Audio recitation player (stream or download recitations per surah/ayah)

## M13: Islamic Calendar Enhancements
- [x] Calendar grid view showing actual days of the month (like a wall calendar)
- [x] Gregorian-to-Hijri date converter tool
- [x] Replace 30-day assumption with proper astronomical calculation or API-based dates (still hardcoded `DaysInMonth = 30`) — moved to M26
- [x] Countdown display to next major Islamic event

## M14: Azkar Enhancements
- [x] Morning/Evering adhkar as separate categorized collections
- [x] Additional azkar categories (after prayer, sleep, entering/leaving home, etc.)
- [x] Repetition counter within the Azkar popup (tap to count 33x)

## M15: Quran Log Enhancements
- [x] Daily page goal setting with progress bar visualization
- [x] Weekly/monthly chart (bar or line) showing pages over time
- [x] Khatm (complete Quran reading) counter — track how many times you've finished
- [x] Reading time tracker (log minutes per session alongside pages)
- [x] Export reading log data to CSV/JSON

## M16: Alarms & Notifications Enhancements
- [x] Custom alarm sound picker via file dialog (.wav/.mp3 support)
- [x] Volume control per alarm or global volume slider (setting exists but `SoundPlayer` never applies it) — moved to M21
- [x] Fajr special alarm behavior (silent mode override, early wake-up sequence with multiple alerts)
- [x] Alarm sound fade-in effect (setting exists but unimplemented, requires MediaPlayer) — moved to M21

## M17: Widget System Enhancements
- [x] Additional widget themes/styles (e.g., translucent, bordered, minimalist)
- [x] Lock position toggle to prevent accidental dragging
- [x] Multi-monitor awareness (remember which monitor widget is on)
- [x] Always-on-top toggle accessible from the widget itself
- [x] Show Hijri date and next Islamic event in widget display

## M18: General & Quality-of-Life
- [x] Multiple language support (Arabic, Urdu, French, Turkish, etc.) via resource files (setting exists but culture is never applied) — moved to M24
- [x] Backup/restore all settings and user data
- [x] Automatic update checker (check GitHub releases for new versions)
- [x] Statistics dashboard (prayer consistency, Quran streaks, tasbih totals)
- [x] Export prayer times table to CSV/PDF for printing
- [x] Keyboard shortcuts for all major actions (Ctrl+W widget, Ctrl+1-5 tabs, Esc minimize)
- [x] Multiple city profiles / saved locations with quick switching

## M19: UI/UX Polish
- [x] Custom accent color picker in settings
- [x] Font size customization for main window and widget
- [x] Background image/theming support (user-selectable wallpaper) — accent color system added
- [x] Touch mode / accessibility improvements (larger targets, screen reader support)
- [x] General window sizing and layout polish (responsive sections, consistent spacing)

## M20: Alarm Engine Reliability (Critical)
- [x] Replace per-prayer one-shot `System.Timers.Timer` with a single 1-second master scheduler ticker
- [x] Scheduler recomputes due times each tick → survives sleep/wake, DST, and system clock changes
- [x] Catch-up logic: fire a missed alarm as soon as possible after resume (never silently skip Fajr) — 30-min window
- [x] Alarm popup is always-on-top (`Topmost`) so alarms are not missed (already in XAML, + `Activate()` on show)
- [x] Prevent overlapping adhan playback when multiple alarms fire at once (single active sound, others queue)

## M21: Alarm Audio (Volume / Fade-in / mp3)
- [x] Replace `SoundPlayer` with WPF `MediaPlayer` (supports volume, mp3, wav)
- [x] Implement `AlarmVolume` setting (currently stored but never applied)
- [x] Implement `AlarmFadeIn` setting (gradually increasing volume) (currently stored but never applied)
- [x] Restrict custom sound browse filter to actually-supported formats (.wav only, or .wav/.mp3 after MediaPlayer migration)

## M22: Location & Fetch Reliability
- [x] Apply auto-detected location: write detected lat/lon into `App.Settings` and refetch prayer times (currently display-only)
- [x] Use HTTPS for ip-api.com (`http://` → `https://`)
- [x] Offline fallback: when today's cache miss + fetch fails, fall back to most recent cached day (`GetLastCachedDate()` exists but is unused)
- [x] Retry failed API fetches with backoff (e.g., 3 attempts)
- [ ] Dedupe the double network fetch on startup (`LoadPrayerTimes` + `RefreshFromApiAsync` fetch the same day twice) — moved to M27
- [x] Set `HttpClient.Timeout` + cancellation support

## M23: Data Integrity & Concurrency
- [x] Single-instance guard via named `Mutex` (two instances currently cause duplicate alarms/sounds)
- [x] Atomic file writes (temp file + `File.Replace`) for settings.json and all tracker files
- [x] Thread-safe `Settings.Save()` (locking) — currently called from multiple threads/timers
- [x] Throttle widget position saves (save on mouse-up instead of every drag-move tick ≈ 60 writes/sec)
- [x] Clamp widget position to current `WorkArea` on load (widget can be lost off-screen after monitor changes)
- [x] Add `SchemaVersion` to settings.json with a migration path

## M24: Culture & Localization Fixes
- [x] Use `InvariantCulture` for all `TimeSpan` parsing/formatting (Arabic systems can currently fail to parse times)
- [x] Apply `Language` setting to `CurrentCulture`/`CurrentUICulture` (currently stored but never applied)
- [x] Culture-independent date/time formatting in popups (AlarmPopup `hh:mm tt`, etc.)

## M25: Observability & Error Handling
- [x] Minimal file logger (`%LOCALAPPDATA%\PrayerApp\logs\app.log`) — currently every catch is silent
- [x] Surface last error in UI (status text) instead of silent catch-all
- [x] On corrupt settings/cache, back up the bad file before resetting to defaults

## M26: Islamic Calendar Accuracy
- [x] Fetch real Hijri calendar per year (aladhan `/v1/hijriCalendar`) instead of the 30-day assumption
- [x] Real Gregorian↔Hijri converters via API (`/gToHijri`, `/hijriToGregorian`) — current converters are approximate formulas
- [x] Mark `M13` 30-day-assumption task as complete once this lands

## M27: Code Maintainability
- [ ] Split `MainWindow.xaml.cs` (~935 lines) into per-section UserControls (Prayer, Calendar, Quran, Tasbih, Settings)
- [ ] Extract shared scheduler/countdown logic into a service (shared by MainWindow + WidgetWindow)
- [ ] Dedupe the double network fetch on startup (from M22)

## M28: Automated Testing
- [x] Add test project (xUnit, no external packages beyond test SDK)
- [x] Unit tests: scheduler due-time math, time parsing, QuranReadingTracker, TasbihTracker, settings round-trip
- [ ] Simulated-clock tests for alarm firing across sleep/DST scenarios

## M29: Delivery & CI
- [ ] GitHub Actions workflow (build + test on push/PR)
- [ ] Publish profile (single-file / self-contained option)
- [ ] Assembly versioning (`AssemblyInfo.cs` + update checker reads real version instead of hardcoded "1.0")
- [ ] Installer (Inno Setup or MSIX)
- [ ] Real auto-update mechanism (download + apply release)

---

## How to Add New Tasks

Copy this template and append above this section:

```markdown
## M10: <Milestone Name>
- [ ] Task description
- [ ] Another task
  - [ ] Sub-task (indented)
  - [ ] Sub-task
```