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