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
- [x] SettingsWindow with all toggles and sliders
- [x] Theme switching (Dark / Light / Ramadan)
- [x] Widget toggle in settings
- [x] Azkar toggle and interval/dismiss controls
- [x] Calendar and Quran log toggles
- [x] Startup registration via Windows Registry
- [x] Tasbih counter persistence

## M5: Islamic Calendar
- [x] `IslamicCalendarHelper` with 12 months + events data
- [x] Event calculation (30-day months assumption)
- [x] CalendarWindow popup window
- [x] Tray menu entry (guarded by `ShowCalendar` setting)

## M6: Quran Reading Log
- [x] `QuranReadingTracker` with `Dictionary<string,int>` storage
- [x] Daily page logging (max 604 pages)
- [x] Weekly total
- [x] Monthly total
- [x] All-time total and juz calculation (20 pages = 1 juz)
- [x] Streak tracking
- [x] QuranReadingLogWindow popup
- [x] Tray menu entry (guarded by `ShowQuranLog` setting)

## M7: Azkar Reminders
- [x] Static collection of 22 adhkar with Arabic + transliteration
- [x] Random selection on each popup
- [x] AzkarPopup auto-dismiss timer
- [x] Toggle from tray menu and settings
- [x] Configurable interval (default 30 min) and dismiss timeout (default 15 sec)
- [x] Timer in `App.xaml.cs`

## M8: Themes
- [] Light.xaml resource dictionary
- [] Dark.xaml resource dictionary
- [] Ramadan.xaml special theme
- [] Runtime theme swap via `App.ApplyTheme()`

## M9: Tasbih Counter
- [x] TasbihWindow with counter
- [x] Persistence per tasbih name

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