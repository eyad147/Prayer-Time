# PrayerApp — Agent Guide

## Project Overview
.NET 8 WPF Windows desktop app for Islamic prayer times, alarms, and religious tools. Runs as a system tray application.

## Tech Stack
- .NET 8, WPF, Windows Forms (NotifyIcon)
- No external NuGet packages (uses built-in `System.Text.Json`, `System.Net.Http.Json`)
- No MVVM framework (code-behind with minimal ViewModels)

## Architecture

```
App.xaml.cs         — Entry point, tray icon, service wiring
MainWindow.xaml/cs  — Prayer times UI with live countdown
Views/              — XAML windows (Widget, Alarm, Azkar, Calendar, Quran, Tasbih, Settings)
Models/             — Data models, API response DTOs, static Islamic data
Services/           — Business logic (API, cache, location, alarms, settings, startup)
Themes/             — Light.xaml, Dark.xaml, Ramadan.xaml
Sounds/             — adhan_default.wav
```

## Key Patterns
- **App statics**: Services are `public static` properties on `App` (e.g., `App.FetchService`, `App.Settings`, `App.Alarm`)
- **Settings**: JSON file at `%LOCALAPPDATA%\PrayerApp\settings.json` via `SettingsService`
- **Cache**: Prayer times cached per-date at `%LOCALAPPDATA%\PrayerApp\cache\yyyy-MM-dd.json`
- **APIs**: `ip-api.com` (location) → `api.aladhan.com/v1/timings` (prayer times, method=5)
- **Alarms**: Per-prayer `System.Timers.Timer` scheduled on fetch, with snooze
- **Widget**: Draggable overlay with 3 modes (Compact/Minimal/Full), position persisted
- **Themes**: Resource dictionaries swapped at runtime via `App.ApplyTheme()`
- **Tray**: `NotifyIcon` with context menu for all actions

## Conventions
- **Namespaces**: `PrayerApp`, `PrayerApp.Models`, `PrayerApp.Services`, `PrayerApp.Views`
- **Nullable**: enabled
- **Implicit usings**: enabled
- **Target**: `net8.0-windows`, x64
- **XAML**: UI logic in code-behind, no ViewModel bindings (except `PrayerItemViewModel`)
- **Styles**: DynamicResource keys from theme dictionaries (`WindowBg`, `CardBg`, `Accent`, `TextPrimary`, etc.)

## Islamic Calendar
- `IslamicCalendarHelper` provides months array and event list (Ashura, Mawlid, Ramadan, Eid, etc.)
- Events calculated via simple day arithmetic (30-day months assumption)

## Azkar
- Static list of 22 adhkar in `AzkarData` with Arabic text + transliteration
- Random selection on each popup, configurable interval (default 30min)

## Quran Log
- `QuranReadingTracker` wraps a `Dictionary<string,int>` keyed by `yyyy-MM-dd`
- Supports daily/weekly/monthly totals, streak tracking, juz calculation (20 pages = 1 juz)

## Build & Run
```
dotnet build
dotnet run
```
