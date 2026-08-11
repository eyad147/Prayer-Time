using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using PrayerApp.Models;
using PrayerApp.Services;

namespace PrayerApp;

public partial class MainWindow : Window
{
    // ---- Prayer Times ----
    private readonly ObservableCollection<PrayerItemViewModel> _prayerItems = [];
    private PrayerTimings? _currentTimings;
    private DispatcherTimer? _countdownTimer;

    // ---- Calendar ----
    private int _calYear, _calMonth;

    // ---- Quran ----
    private readonly QuranReadingTracker _qTracker = new();
    private readonly QuranBookmarkService _qBookmarkService = new();
    private bool _qIgnoreText;
    private int _qSelectedSurah = 1;
    private string _qSearchFilter = "";

    // ---- Tasbih ----
    private readonly TasbihTracker _tTracker = new();
    private string _tasbihName = "";

    public void NavigateTo(string section)
    {
        PrayerSection.Visibility = section == "prayer" ? Visibility.Visible : Visibility.Collapsed;
        CalendarSection.Visibility = section == "calendar" ? Visibility.Visible : Visibility.Collapsed;
        QuranSection.Visibility = section == "quran" ? Visibility.Visible : Visibility.Collapsed;
        TasbihSection.Visibility = section == "tasbih" ? Visibility.Visible : Visibility.Collapsed;
        SettingsSection.Visibility = section == "settings" ? Visibility.Visible : Visibility.Collapsed;
    }

    private readonly Dictionary<string, System.Timers.Timer> _preNotifTimers = [];
    private bool _preNotifScheduled;

    public MainWindow()
    {
        InitializeComponent();
        PrayerList.ItemsSource = _prayerItems;
        _qTracker.Load();
        _qBookmarkService.Load();
        _tTracker.Load();

        foreach (var (id, name) in FetchService.CalculationMethods)
            SMethod.Items.Add(new ComboBoxItem { Content = name, Tag = id });

        LoadPrayerTimes();
        InitCalendar();
        InitQuran();
        InitTasbih();
        LoadSettings();
    }

    // ====================================================================
    // NAVIGATION
    // ====================================================================
    private void OnNavClick(object sender, RoutedEventArgs e)
    {
        var tag = (sender as System.Windows.Controls.Button)?.Tag as string;
        if (tag != null) NavigateTo(tag);
    }

    // ====================================================================
    // PRAYER TIMES
    // ====================================================================
    private void SetError(string? message)
    {
        if (string.IsNullOrEmpty(message))
        {
            ErrorStatus.Text = "";
            ErrorStatus.Visibility = Visibility.Collapsed;
        }
        else
        {
            ErrorStatus.Text = message;
            ErrorStatus.Visibility = Visibility.Visible;
        }
    }

    private void StartCountdownTimer()
    {
        _countdownTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _countdownTimer.Tick += (_, _) => UpdatePrayerStatus();
        _countdownTimer.Start();
    }

    private async void LoadPrayerTimes()
    {
        StatusText.Text = "Loading prayer times...";
        try
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var cached = App.CacheService.Load(today);
            PrayerTimings? timings = null;
            if (cached != null) timings = App.FetchService.ParseTimings(cached);
            if (timings == null)
            {
                var json = await App.FetchService.FetchRawJsonAsync(App.Settings.Latitude, App.Settings.Longitude, App.Settings.CalculationMethod);
                if (json != null) { App.CacheService.Save(today, json); timings = App.FetchService.ParseTimings(json); }
            }
            if (timings == null)
            {
                // Offline fallback: reuse the newest cached day
                var fallback = App.CacheService.LoadLatestAvailable(today);
                if (fallback != null)
                {
                    timings = App.FetchService.ParseTimings(fallback);
                    if (timings != null)
                        StatusText.Text = "Offline — showing times from the last cached day.";
                }
            }
            if (timings != null)
            {
                _currentTimings = timings;
                BindPrayerTimes(timings);
                App.AlarmService.ScheduleAlarms(timings);
                SchedulePreNotifications(timings);
                StartCountdownTimer();
                StatusText.Text = "";
                SetError(null);
                _ = DetectLocationAsync();
                _ = RefreshFromApiAsync(today);
            }
            else
            {
                StatusText.Text = "Could not load prayer times. Check your connection.";
                SetError("Could not load prayer times. Check your connection.");
            }
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Error: {ex.Message}";
            SetError($"Could not load prayer times: {ex.Message}");
        }
    }

    private void BindPrayerTimes(PrayerTimings timings)
    {
        LocationText.Text = App.Settings.ManualCity ?? "Prayer Times";
        DateText.Text = timings.Date.ToString("dddd, d MMMM yyyy");
        HijriText.Text = $"{timings.HijriDate} AH";
        _prayerItems.Clear();

        // Apply manual overrides
        var use24h = App.Settings.Use24HourFormat;
        foreach (var name in new[] { "Fajr", "Sunrise", "Dhuhr", "Asr", "Maghrib", "Isha" })
        {
            if (!timings.Timings.TryGetValue(name, out var ts)) continue;

            if (App.Settings.ManualOverrides.TryGetValue(name, out var overrideStr) && !string.IsNullOrEmpty(overrideStr)
                && TimeSpan.TryParse(overrideStr, out var overrideTs))
            {
                ts = overrideTs;
                timings.Timings[name] = ts;
            }

            var timeStr = FetchService.FormatTime(ts, use24h);
            _prayerItems.Add(new PrayerItemViewModel(name, timeStr, ts));
        }
        UpdatePrayerStatus();
    }

    private void UpdatePrayerStatus()
    {
        if (_prayerItems.Count == 0) return;
        var now = DateTime.Now.TimeOfDay;
        PrayerItemViewModel? next = null;
        foreach (var item in _prayerItems)
        {
            item.IsPast = item.TimeOfDay <= now;
            item.IsNext = false;
            if (!item.IsPast && next == null) next = item;
        }
        next ??= _prayerItems[0];
        next.IsNext = true;
        var remaining = next.TimeOfDay >= now ? next.TimeOfDay - now : next.TimeOfDay.Add(TimeSpan.FromHours(24)) - now;
        next.Countdown = $"{(int)remaining.TotalHours:D2}:{remaining.Minutes:D2}:{remaining.Seconds:D2}";
        NextPrayerBanner.Visibility = Visibility.Visible;
        NextPrayerText.Text = $"Next: {next.Name} — {remaining.Hours:D2}:{remaining.Minutes:D2}:{remaining.Seconds:D2}";
    }

    private void SchedulePreNotifications(PrayerTimings timings)
    {
        ClearPreNotifications();
        var preMins = App.Settings.PreNotificationMinutes;
        if (preMins <= 0) return;

        var now = DateTime.Now.TimeOfDay;
        var prayerNames = new[] { "Fajr", "Dhuhr", "Asr", "Maghrib", "Isha" };

        foreach (var name in prayerNames)
        {
            if (!timings.Timings.TryGetValue(name, out var prayerTime)) continue;

            var notifTime = prayerTime.Subtract(TimeSpan.FromMinutes(preMins));
            if (notifTime < TimeSpan.Zero) notifTime = notifTime.Add(TimeSpan.FromHours(24));

            var dueTime = notifTime > now ? notifTime - now : notifTime.Add(TimeSpan.FromHours(24)) - now;

            var timer = new System.Timers.Timer(dueTime.TotalMilliseconds) { AutoReset = false };
            timer.Elapsed += (_, _) =>
            {
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    _preNotifScheduled = true;
                    StatusText.Text = $"{name} in {preMins} min";
                    // Blink the status for 10 seconds
                    var clearTimer = new System.Windows.Threading.DispatcherTimer
                    {
                        Interval = TimeSpan.FromSeconds(10)
                    };
                    clearTimer.Tick += (_, _) =>
                    {
                        if (!_preNotifScheduled) return;
                        _preNotifScheduled = false;
                        StatusText.Text = "";
                        clearTimer.Stop();
                    };
                    clearTimer.Start();
                });
            };
            timer.Start();
            _preNotifTimers[name] = timer;
        }
    }

    private void ClearPreNotifications()
    {
        foreach (var timer in _preNotifTimers.Values)
        {
            timer.Stop();
            timer.Dispose();
        }
        _preNotifTimers.Clear();
    }

    private async Task DetectLocationAsync()
    {
        if (!App.Settings.AutoDetectLocation) return;
        try
        {
            var loc = await App.LocationService.DetectLocationAsync();
            if (loc != null)
            {
                await Dispatcher.InvokeAsync(() => LocationText.Text = $"{loc.City}, {loc.Country}");
                SetError(null);

                // Persist the detected coordinates and refetch so timings match the real location
                if (Math.Abs(App.Settings.Latitude - loc.Lat) > 0.001
                    || Math.Abs(App.Settings.Longitude - loc.Lon) > 0.001)
                {
                    App.Settings.Latitude = loc.Lat;
                    App.Settings.Longitude = loc.Lon;
                    App.Settings.Save();
                    await RefreshFromApiAsync(DateOnly.FromDateTime(DateTime.Today));
                }
            }
            else
            {
                SetError("Could not detect your location. Check your connection.");
            }
        }
        catch (Exception ex)
        {
            Logger.Log(ex, "Location detection failed");
            SetError("Could not detect your location. Check your connection.");
        }
    }

    private async Task RefreshFromApiAsync(DateOnly date)
    {
        try
        {
            var json = await App.FetchService.FetchRawJsonAsync(App.Settings.Latitude, App.Settings.Longitude, App.Settings.CalculationMethod);
            if (json == null)
            {
                SetError("Could not refresh prayer times from server. Check your connection.");
                return;
            }
            App.CacheService.Save(date, json);
            var timings = App.FetchService.ParseTimings(json);
            if (timings != null) await Dispatcher.InvokeAsync(() =>
            {
                if (_currentTimings?.Date == date && !TimingsEqual(_currentTimings, timings))
                { _currentTimings = timings; BindPrayerTimes(timings); }
                SetError(null);
            });
            else SetError("Server returned invalid prayer times.");
        }
        catch (Exception ex)
        {
            Logger.Log(ex, "Prayer times refresh failed");
            SetError("Could not refresh prayer times from server. Check your connection.");
        }
    }

    private static bool TimingsEqual(PrayerTimings a, PrayerTimings b)
    {
        if (a.Timings.Count != b.Timings.Count) return false;
        foreach (var kv in a.Timings)
            if (!b.Timings.TryGetValue(kv.Key, out var ts) || ts != kv.Value) return false;
        return true;
    }

    // ====================================================================
    // CALENDAR
    // ====================================================================
    private void InitCalendar()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        CalGregorianText.Text = today.ToString("dddd, d MMMM yyyy");
        var cached = App.CacheService.Load(today);
        if (cached != null)
        {
            var timings = App.FetchService.ParseTimings(cached);
            if (timings != null)
            {
                var (y, m, d) = IslamicCalendarHelper.FromApiDate(timings.HijriDate);
                _calYear = y; _calMonth = m;
                CalHijriDate.Text = $"{d} {IslamicCalendarHelper.GetMonthName(m)} {y} AH";
                CalHijriMonthYear.Text = IslamicCalendarHelper.GetMonthName(m);
                RenderCalendar();
                return;
            }
        }
        _calYear = 1446; _calMonth = 1;
        CalHijriDate.Text = "Loading...";
    }

    private int _calRenderVersion;

    private async void RenderCalendar()
    {
        _calRenderVersion++;
        var version = _calRenderVersion;

        CalMonthNav.Text = $"{IslamicCalendarHelper.GetMonthName(_calMonth)} {_calYear} AH";

        var events = IslamicCalendarHelper.GetEventsForMonth(_calMonth);
        var items = events.Select(e => new { e.Day, e.Name, DayName = $"{IslamicCalendarHelper.GetMonthName(_calMonth)} {e.Day}" }).ToList();
        if (items.Count == 0) items.Add(new { Day = 0, Name = "No events this month", DayName = "" });
        CalEventsList.ItemsSource = items;

        var days = await App.FetchService.FetchHijriMonthAsync(_calYear, _calMonth,
            App.Settings.Latitude, App.Settings.Longitude, App.Settings.CalculationMethod);
        if (version != _calRenderVersion) return;

        if (days != null && days.Count > 0)
            RenderCalendarReal(days);
        else
            RenderCalendarFallback();

        var nextEvent = IslamicCalendarHelper.Events
            .Select(e => new { e, Date = new DateOnly(_calYear, e.Month, e.Day) })
            .FirstOrDefault(e => e.Date >= DateOnly.FromDateTime(DateTime.Today));
        if (nextEvent != null)
        {
            var daysUntil = nextEvent.Date.DayNumber - DateOnly.FromDateTime(DateTime.Today).DayNumber;
            CalCountdown.Text = $"{nextEvent.e.Name} in {daysUntil} days";
        }
        else
        {
            CalCountdown.Text = "";
        }
    }

    private void SetWeekdayHeader(string[] dayNames)
    {
        CalGridHeader.Children.Clear();
        for (int i = 0; i < 7; i++)
        {
            var text = new System.Windows.Controls.TextBlock
            {
                Text = dayNames[i],
                FontSize = 10,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                Foreground = TryFindResource("TextSecondary") as System.Windows.Media.Brush ?? System.Windows.Media.Brushes.Gray
            };
            System.Windows.Controls.Grid.SetColumn(text, i);
            CalGridHeader.Children.Add(text);
        }
    }

    private void RenderCalendarReal(List<PrayerApiDateInfo> days)
    {
        var parsedDays = new List<(int HijriDay, DateOnly Gregorian, string Weekday)>();
        foreach (var info in days)
        {
            if (!int.TryParse(info.Hijri.Day, out var hijriDay)) continue;
            if (!DateOnly.TryParseExact(info.Gregorian.Date, "dd-MM-yyyy",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var gDate)) continue;
            parsedDays.Add((hijriDay, gDate, info.Gregorian.Weekday.En));
        }
        if (parsedDays.Count == 0) { RenderCalendarFallback(); return; }

        var startCol = ((int)parsedDays[0].Gregorian.DayOfWeek + 6) % 7;
        var totalRows = (int)Math.Ceiling((startCol + parsedDays.Count) / 7.0);

        var baseNames = new[] { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };
        var header = new string[7];
        for (int i = 0; i < 7; i++)
            header[i] = baseNames[(startCol + i) % 7][..3];
        SetWeekdayHeader(header);

        CalGrid.Rows = totalRows;
        CalGrid.Children.Clear();
        var today = DateOnly.FromDateTime(DateTime.Today);
        var idx = 0;

        for (int pos = 0; pos < totalRows * 7; pos++)
        {
            if (pos < startCol || idx >= parsedDays.Count)
            {
                CalGrid.Children.Add(new System.Windows.Controls.Border
                {
                    Background = System.Windows.Media.Brushes.Transparent,
                    BorderThickness = new System.Windows.Thickness(0.5),
                    Height = 32
                });
                continue;
            }

            var (hijriDay, gDate, weekday) = parsedDays[idx++];
            var cell = new System.Windows.Controls.Border
            {
                Background = System.Windows.Media.Brushes.Transparent,
                BorderThickness = new System.Windows.Thickness(0.5),
                Height = 32,
                Child = new System.Windows.Controls.TextBlock
                {
                    Text = hijriDay.ToString(),
                    FontSize = 11,
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                    VerticalAlignment = System.Windows.VerticalAlignment.Center
                }
            };

            var dayEvents = IslamicCalendarHelper.GetEventsForDay(_calMonth, hijriDay);
            if (dayEvents.Length > 0)
            {
                cell.Background = TryFindResource("Accent") as System.Windows.Media.Brush ?? System.Windows.Media.Brushes.Gold;
                ((System.Windows.Controls.TextBlock)cell.Child).Foreground = TryFindResource("TextAccent") as System.Windows.Media.Brush ?? System.Windows.Media.Brushes.White;
                ((System.Windows.Controls.TextBlock)cell.Child).FontWeight = FontWeights.Bold;
            }

            if (gDate == today)
            {
                cell.BorderBrush = TryFindResource("Accent") as System.Windows.Media.Brush ?? System.Windows.Media.Brushes.Gold;
                cell.BorderThickness = new System.Windows.Thickness(2);
            }

            cell.ToolTip = $"{gDate:dd-MM-yyyy} ({weekday})";
            CalGrid.Children.Add(cell);
        }
    }

    private void RenderCalendarFallback()
    {
        SetWeekdayHeader(new[] { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" });
        CalGrid.Rows = 5;
        CalGrid.Children.Clear();

        var knownStart = 2; // Muharram 1, 1446 corresponds to Monday (index 1)
        var monthsFromEpoch = (_calYear - 1446) * 12 + (_calMonth - 1);
        var startOffset = (knownStart + monthsFromEpoch * 30) % 7;

        var todayHijri = _currentTimings != null
            && int.TryParse(_currentTimings.HijriDate.Split(' ')[0], out var td)
            ? td : -1;

        for (int day = 1; day <= 30; day++)
        {
            var cell = new System.Windows.Controls.Border
            {
                Background = System.Windows.Media.Brushes.Transparent,
                BorderThickness = new System.Windows.Thickness(0.5),
                Height = 32,
                Child = new System.Windows.Controls.TextBlock
                {
                    Text = day.ToString(),
                    FontSize = 11,
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                    VerticalAlignment = System.Windows.VerticalAlignment.Center
                }
            };

            var dayEvents = IslamicCalendarHelper.GetEventsForDay(_calMonth, day);
            if (dayEvents.Length > 0)
            {
                cell.Background = TryFindResource("Accent") as System.Windows.Media.Brush ?? System.Windows.Media.Brushes.Gold;
                ((System.Windows.Controls.TextBlock)cell.Child).Foreground = TryFindResource("TextAccent") as System.Windows.Media.Brush ?? System.Windows.Media.Brushes.White;
                ((System.Windows.Controls.TextBlock)cell.Child).FontWeight = FontWeights.Bold;
            }

            if (day == todayHijri)
            {
                cell.BorderBrush = TryFindResource("Accent") as System.Windows.Media.Brush ?? System.Windows.Media.Brushes.Gold;
                cell.BorderThickness = new System.Windows.Thickness(2);
            }

            var row = (startOffset + day - 1) / 7;
            var col = (startOffset + day - 1) % 7;
            System.Windows.Controls.Grid.SetRow(cell, row);
            System.Windows.Controls.Grid.SetColumn(cell, col);
            CalGrid.Children.Add(cell);
        }
    }

    private void OnCalPrev(object sender, RoutedEventArgs e) { _calMonth--; if (_calMonth < 1) { _calMonth = 12; _calYear--; } RenderCalendar(); }
    private void OnCalNext(object sender, RoutedEventArgs e) { _calMonth++; if (_calMonth > 12) { _calMonth = 1; _calYear++; } RenderCalendar(); }

    private async void OnConvToHijri(object sender, RoutedEventArgs e)
    {
        try
        {
            if (DateOnly.TryParseExact(ConvGregInput.Text, "dd-MM-yyyy", out var date))
            {
                var hijri = await App.FetchService.GToHijriAsync(date);
                if (hijri != null)
                {
                    ConvResult.Text = $"{hijri.Value.Day} {hijri.Value.MonthName} {hijri.Value.Year} AH";
                }
                else
                {
                    var approxYear = (int)Math.Round((date.Year - 622) * 0.97);
                    ConvResult.Text = $"Approx: {date.Day} {IslamicCalendarHelper.GetMonthName(date.Month)} {approxYear} AH";
                }
            }
            else
            {
                ConvResult.Text = "Enter date as dd-MM-yyyy";
            }
        }
        catch
        {
            ConvResult.Text = "Conversion failed";
        }
    }

    private void OnConvToGreg(object sender, RoutedEventArgs e)
    {
        try
        {
            var input = ConvHijriInput.Text.Trim();
            // Try to parse "day month year" format
            var parts = input.Split(' ');
            if (parts.Length >= 3 && int.TryParse(parts[0], out var day)
                && IslamicCalendarHelper.TryGetMonthIndex(parts[1], out var month)
                && int.TryParse(parts[2], out var year))
            {
                var approxGregYear = (int)Math.Round(year / 0.97 + 622);
                ConvResult.Text = $"Approx: {day}/{month}/{approxGregYear} CE";
            }
            else
            {
                ConvResult.Text = "Enter as: 1 Muharram 1446";
            }
        }
        catch
        {
            ConvResult.Text = "Conversion failed";
        }
    }

    // ====================================================================
    // QURAN LOG
    // ====================================================================
    private void InitQuran()
    {
        RefreshQuran();
        foreach (var (id, name) in SurahData.Reciters)
            QReciter.Items.Add(new System.Windows.Controls.ComboBoxItem { Content = name, Tag = id });
        if (QReciter.Items.Count > 0) QReciter.SelectedIndex = 0;
        RefreshSurahList();
        RefreshQBookmarks();
        QSearchBox.TextChanged += OnQSearchChanged;
        QSurahList.SelectionChanged += OnQSurahSelected;
        QGoalInput.TextChanged += OnQGoalChanged;
    }

    private void RefreshQuran()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var now = DateTime.Now;
        QToday.Text = _qTracker.GetDaily(today).ToString();
        QWeek.Text = _qTracker.GetWeekly(today).ToString();
        QMonth.Text = _qTracker.GetMonthly(now.Year, now.Month).ToString();
        QTotal.Text = _qTracker.GetTotal().ToString();
        QKhatm.Text = _qTracker.GetKhatmCount().ToString();
        QStreak.Text = _qTracker.GetStreak().ToString();

        _qIgnoreText = true;
        QPageInput.Text = _qTracker.GetDaily(today).ToString();
        QGoalInput.Text = App.Settings.QuranDailyGoal.ToString();
        QMinInput.Text = _qTracker.GetMinutes(today).ToString();
        _qIgnoreText = false;

        // Goal progress
        var goal = App.Settings.QuranDailyGoal;
        var dailyPages = _qTracker.GetDaily(today);
        QGoalProgress.Value = goal > 0 ? Math.Min(100.0, dailyPages * 100.0 / goal) : 0;

        // Weekly chart
        var (pagesArray, _) = _qTracker.GetWeeklyArrays(4);
        var maxPages = Math.Max(pagesArray.Max(), 1);
        QWeeklyChart.ItemsSource = pagesArray.Select((p, i) => new
        {
            Label = i switch { 0 => "This week", 1 => "Last week", 2 => "2 weeks", _ => "3 weeks" },
            Pages = p,
            WidthPct = p * 200.0 / maxPages
        }).ToList();

        var entries = _qTracker.GetRecentEntries(14);
        QHistory.ItemsSource = entries.Select(e => new
        {
            DateStr = e.Date == today ? "Today" : e.Date == today.AddDays(-1) ? "Yesterday" : e.Date.ToString("ddd, d MMM"),
            e.Pages
        }).ToList();
    }

    private void RefreshSurahList()
    {
        QSurahList.Items.Clear();
        var filtered = string.IsNullOrWhiteSpace(_qSearchFilter)
            ? SurahData.AllSurahs
            : SurahData.AllSurahs.Where(s =>
                s.NameEnglish.Contains(_qSearchFilter, StringComparison.OrdinalIgnoreCase) ||
                s.NameTransliteration.Contains(_qSearchFilter, StringComparison.OrdinalIgnoreCase) ||
                s.NameArabic.Contains(_qSearchFilter)).ToArray();

        foreach (var surah in filtered)
        {
            var item = new System.Windows.Controls.ListBoxItem
            {
                Content = $"{surah.Number}. {surah.NameTransliteration} ({surah.NameEnglish}) — {surah.AyahCount} ayahs",
                Tag = surah.Number,
                FontSize = 12
            };
            QSurahList.Items.Add(item);
        }
    }

    private void OnQSearchChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        _qSearchFilter = QSearchBox.Text;
        RefreshSurahList();
    }

    private void OnQSurahSelected(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (QSurahList.SelectedItem is System.Windows.Controls.ListBoxItem item && item.Tag is int num)
        {
            _qSelectedSurah = num;
            var surah = SurahData.AllSurahs.FirstOrDefault(s => s.Number == num);
            if (surah != null)
            {
                QSurahInfo.Text = $"{surah.Number}. {surah.NameTransliteration} — {surah.NameEnglish} ({surah.AyahCount} ayahs, {surah.RevelationType})";
                QSurahArabic.Text = surah.NameArabic;
            }
        }
    }

    private void OnQBookmark(object sender, System.Windows.RoutedEventArgs e)
    {
        _qBookmarkService.SetLastRead(_qSelectedSurah, 1);
        RefreshQBookmarks();
    }

    private void OnQPlaySurah(object sender, System.Windows.RoutedEventArgs e)
    {
        if (QReciter.SelectedItem is System.Windows.Controls.ComboBoxItem recItem && recItem.Tag is string reciterId)
        {
            var url = SurahData.GetAyahUrl(_qSelectedSurah, 1, reciterId);
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                });
            }
            catch (Exception ex) { Logger.Log(ex, "Failed to open Quran audio"); }
        }
    }

    private void RefreshQBookmarks()
    {
        QBookmarksList.Items.Clear();
        var lastRead = _qBookmarkService.GetLastRead();
        if (lastRead != null)
            QLastRead.Text = $"Last: Surah {lastRead.Surah}:{lastRead.Ayah}";

        foreach (var b in _qBookmarkService.Bookmarks.Where(b => !b.IsLastRead).Take(10))
        {
            var item = new System.Windows.Controls.ListBoxItem
            {
                Content = $"{b.Label}",
                Tag = b.Id,
                FontSize = 11
            };
            QBookmarksList.Items.Add(item);
        }
    }

    private void OnQLogMinutes(object sender, RoutedEventArgs e)
    {
        if (int.TryParse(QMinInput.Text, out var mins) && mins > 0)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            _qTracker.LogMinutes(today, mins);
            RefreshQuran();
        }
    }

    private void OnQExport(object sender, RoutedEventArgs e)
    {
        try
        {
            var path = _qTracker.ExportToCsv();
            StatusText.Text = $"Exported to {path}";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Export failed: {ex.Message}";
        }
    }

    private void OnQGoalChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        if (int.TryParse(QGoalInput.Text, out var goal) && goal > 0 && goal <= 604)
        {
            App.Settings.QuranDailyGoal = goal;
            App.Settings.Save();
            RefreshQuran();
        }
    }

    private void LogQuran()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (int.TryParse(QPageInput.Text, out var p) && p >= 0) { _qTracker.LogPages(today, p); RefreshQuran(); }
    }

    private void OnQInc(object sender, RoutedEventArgs e) { var v = int.TryParse(QPageInput.Text, out var x) ? x : 0; if (v < 604) QPageInput.Text = (v + 1).ToString(); else QPageInput.Text = "604"; LogQuran(); }
    private void OnQDec(object sender, RoutedEventArgs e) { var v = int.TryParse(QPageInput.Text, out var x) ? x : 0; if (v > 0) QPageInput.Text = (v - 1).ToString(); LogQuran(); }
    private void OnQTextChanged(object sender, TextChangedEventArgs e) { if (!_qIgnoreText) LogQuran(); }

    // ====================================================================
    // TASBIH
    // ====================================================================
    private void InitTasbih()
    {
        foreach (var n in TasbihTracker.DefaultNames) TasbihCombo.Items.Add(n);
        if (TasbihCombo.Items.Count > 0) TasbihCombo.SelectedIndex = 0;
    }

    private void RefreshTasbih()
    {
        if (string.IsNullOrEmpty(_tasbihName)) return;
        var c = _tTracker.GetCount(_tasbihName);
        TasbihCount.Text = c.ToString();
        var rem = Math.Max(0, 33 - c);
        TasbihProgress.Text = $"{rem} to 33  ·  {c / 33} sets";
    }

    private void OnTasbihChanged(object sender, SelectionChangedEventArgs e) { if (TasbihCombo.SelectedItem is string s) { _tasbihName = s; RefreshTasbih(); } }
    private void OnTasbihTap(object sender, MouseButtonEventArgs e) { if (string.IsNullOrEmpty(_tasbihName)) return; _tTracker.Increment(_tasbihName); RefreshTasbih(); }
    private void OnTasbihReset(object sender, RoutedEventArgs e) { if (string.IsNullOrEmpty(_tasbihName)) return; _tTracker.Reset(_tasbihName); RefreshTasbih(); }
    private void OnTasbihSub(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(_tasbihName)) return;
        var c = _tTracker.GetCount(_tasbihName);
        if (c <= 33) { _tTracker.Reset(_tasbihName); }
        else { _tTracker.Reset(_tasbihName); for (int i = 0; i < c - 33; i++) _tTracker.Increment(_tasbihName); }
        RefreshTasbih();
    }

    // ====================================================================
    // SETTINGS
    // ====================================================================
    private void LoadSettings()
    {
        var s = App.Settings;
        STheme.SelectedIndex = s.Theme switch { "Light" => 1, "Ramadan" => 2, _ => 0 };
        SStartup.IsChecked = s.RunAtStartup;
        SMinimized.IsChecked = s.StartMinimized;
        SAutoLoc.IsChecked = s.AutoDetectLocation;
            SLat.Text = s.Latitude.ToString("F4");
            SLon.Text = s.Longitude.ToString("F4");
            SAlarmEnable.IsChecked = s.AlarmEnabled;
            SSound.SelectedIndex = s.AlarmSound == "system" ? 1 : 0;
            SAlarmVolume.Value = s.AlarmVolume;
            SAlarmVolumeLabel.Text = $"{(int)s.AlarmVolume}%";
            SFajrWakeUp.IsChecked = s.FajrWakeUpMode;
        SFajr.AlarmOn = s.FajrAlarm; SFajr.Offset = s.FajrOffset;
        SDhuhr.AlarmOn = s.DhuhrAlarm; SDhuhr.Offset = s.DhuhrOffset;
        SAsr.AlarmOn = s.AsrAlarm; SAsr.Offset = s.AsrOffset;
        SMaghrib.AlarmOn = s.MaghribAlarm; SMaghrib.Offset = s.MaghribOffset;
        SIsha.AlarmOn = s.IshaAlarm; SIsha.Offset = s.IshaOffset;

        // Widget settings
        foreach (ComboBoxItem item in SWidgetType.Items)
            if (item.Tag is string wt && wt == s.WidgetType) { SWidgetType.SelectedItem = item; break; }
        SWidget.IsChecked = s.WidgetEnabled;

        // Prayer Widget
        foreach (ComboBoxItem item in SWidgetMode.Items)
            if ((item.Content as string) == s.WidgetMode) { SWidgetMode.SelectedItem = item; break; }
        SWidgetOpacity.Value = s.WidgetOpacity * 100;
        SWidgetOpacityLabel.Text = $"{(int)(s.WidgetOpacity * 100)}%";

        // Clock Widget
        foreach (ComboBoxItem item in SClockStyle.Items)
            if ((item.Content as string) == s.ClockStyle) { SClockStyle.SelectedItem = item; break; }
        SClockOpacity.Value = s.ClockOpacity * 100;
        SClockOpacityLabel.Text = $"{(int)(s.ClockOpacity * 100)}%";
        SClockDocked.IsChecked = s.ClockDesktopDocked;
        SClockClickThrough.IsChecked = s.ClockClickThrough;
        SClockClickThrough.IsEnabled = s.ClockDesktopDocked;

        SAzkar.IsChecked = s.ShowAzkar;
            SAzkarInterval.SelectedIndex = s.AzkarInterval switch { 15 => 0, 45 => 2, 60 => 3, _ => 1 };
            SAzkarDismiss.SelectedIndex = s.AzkarDismissTimeout switch { 5 => 0, 10 => 1, 30 => 3, _ => 2 };
            SCalendar.IsChecked = s.ShowCalendar;
            SQuranLog.IsChecked = s.ShowQuranLog;
            SDailyAyah.IsChecked = s.ShowDailyAyah;

            // Language
            foreach (System.Windows.Controls.ComboBoxItem langItem in SLang.Items)
                if (langItem.Tag is string lc && lc == s.Language) { SLang.SelectedItem = langItem; break; }
            PopulateSavedLocations();

            // UI settings
            foreach (System.Windows.Controls.ComboBoxItem ci in SAccentColor.Items)
                if ((ci.Content as string) == s.AccentColor) { SAccentColor.SelectedItem = ci; break; }
            SFontScale.Value = s.FontScale * 100;
            SFontScaleLabel.Text = $"{(int)(s.FontScale * 100)}%";
            STouchMode.IsChecked = s.TouchMode;

            // M11 settings
            foreach (ComboBoxItem item in SMethod.Items)
                if (item.Tag is int id && id == s.CalculationMethod) { SMethod.SelectedItem = item; break; }
            STimeFormat.SelectedIndex = s.Use24HourFormat ? 0 : 1;
            SPreNotif.SelectedIndex = s.PreNotificationMinutes switch { 5 => 0, 10 => 1, 15 => 2, 20 => 3, _ => -1 };
            if (SPreNotif.SelectedIndex < 0) SPreNotif.SelectedIndex = 4; // Off

            // Load manual overrides
            SFajrOverride.Text = s.ManualOverrides.TryGetValue("Fajr", out var fv) ? fv ?? "" : "";
            SDhuhrOverride.Text = s.ManualOverrides.TryGetValue("Dhuhr", out var dv) ? dv ?? "" : "";
            SAsrOverride.Text = s.ManualOverrides.TryGetValue("Asr", out var av) ? av ?? "" : "";
            SMaghribOverride.Text = s.ManualOverrides.TryGetValue("Maghrib", out var mv) ? mv ?? "" : "";
            SIshaOverride.Text = s.ManualOverrides.TryGetValue("Isha", out var iv) ? iv ?? "" : "";
            SSunriseOverride.Text = s.ManualOverrides.TryGetValue("Sunrise", out var sv) ? sv ?? "" : "";
    }

    private void SaveSettings()
    {
        var s = App.Settings;
        var theme = ((ComboBoxItem)STheme.SelectedItem).Content.ToString() ?? "Dark";
        if (s.Theme != theme) { s.Theme = theme; App.ApplyTheme(theme); }
        s.RunAtStartup = SStartup.IsChecked == true;
        s.StartMinimized = SMinimized.IsChecked == true;
        s.AutoDetectLocation = SAutoLoc.IsChecked == true;
        double.TryParse(SLat.Text, out var lat); double.TryParse(SLon.Text, out var lon);
        s.Latitude = lat != 0 ? lat : 30.0444; s.Longitude = lon != 0 ? lon : 31.2357;
        s.AlarmEnabled = SAlarmEnable.IsChecked == true;
        s.AlarmSound = ((ComboBoxItem)SSound.SelectedItem).Content.ToString() ?? "built-in";
        s.AlarmVolume = SAlarmVolume.Value;
        s.FajrWakeUpMode = SFajrWakeUp.IsChecked == true;
        s.FajrAlarm = SFajr.AlarmOn; s.FajrOffset = SFajr.Offset;
        s.DhuhrAlarm = SDhuhr.AlarmOn; s.DhuhrOffset = SDhuhr.Offset;
        s.AsrAlarm = SAsr.AlarmOn; s.AsrOffset = SAsr.Offset;
        s.MaghribAlarm = SMaghrib.AlarmOn; s.MaghribOffset = SMaghrib.Offset;
        s.IshaAlarm = SIsha.AlarmOn; s.IshaOffset = SIsha.Offset;

        // Widget settings
        s.WidgetType = (SWidgetType.SelectedItem as ComboBoxItem)?.Tag as string ?? "Prayer";
        s.WidgetEnabled = SWidget.IsChecked == true;
        s.WidgetMode = (SWidgetMode.SelectedItem as ComboBoxItem)?.Content as string ?? "Compact";
        s.WidgetOpacity = SWidgetOpacity.Value / 100.0;
        s.ClockStyle = (SClockStyle.SelectedItem as ComboBoxItem)?.Content as string ?? "Digital";
        s.ClockOpacity = SClockOpacity.Value / 100.0;
        s.ClockDesktopDocked = SClockDocked.IsChecked == true;
        s.ClockClickThrough = SClockClickThrough.IsChecked == true;

        s.ShowAzkar = SAzkar.IsChecked == true;
            s.AzkarInterval = SAzkarInterval.SelectedIndex switch { 0 => 15, 2 => 45, 3 => 60, _ => 30 };
            s.AzkarDismissTimeout = SAzkarDismiss.SelectedIndex switch { 0 => 5, 1 => 10, 3 => 30, _ => 15 };
            s.ShowCalendar = SCalendar.IsChecked == true;
            s.ShowQuranLog = SQuranLog.IsChecked == true;
            s.ShowDailyAyah = SDailyAyah.IsChecked == true;
            if (SLang.SelectedItem is System.Windows.Controls.ComboBoxItem langItem && langItem.Tag is string langCode)
                s.Language = langCode;
            if (SAccentColor.SelectedItem is System.Windows.Controls.ComboBoxItem accentItem)
                s.AccentColor = accentItem.Content as string ?? "Default";
            s.FontScale = SFontScale.Value / 100.0;
            s.TouchMode = STouchMode.IsChecked == true;

            // M11 settings
            if (SMethod.SelectedItem is ComboBoxItem methodItem && methodItem.Tag is int methodId)
                s.CalculationMethod = methodId;
            s.Use24HourFormat = STimeFormat.SelectedIndex == 0;
            s.PreNotificationMinutes = SPreNotif.SelectedIndex switch { 0 => 5, 1 => 10, 2 => 15, 3 => 20, _ => 0 };

            // Save manual overrides
            s.ManualOverrides["Fajr"] = string.IsNullOrWhiteSpace(SFajrOverride.Text) ? null : SFajrOverride.Text.Trim();
            s.ManualOverrides["Sunrise"] = string.IsNullOrWhiteSpace(SSunriseOverride.Text) ? null : SSunriseOverride.Text.Trim();
            s.ManualOverrides["Dhuhr"] = string.IsNullOrWhiteSpace(SDhuhrOverride.Text) ? null : SDhuhrOverride.Text.Trim();
            s.ManualOverrides["Asr"] = string.IsNullOrWhiteSpace(SAsrOverride.Text) ? null : SAsrOverride.Text.Trim();
            s.ManualOverrides["Maghrib"] = string.IsNullOrWhiteSpace(SMaghribOverride.Text) ? null : SMaghribOverride.Text.Trim();
            s.ManualOverrides["Isha"] = string.IsNullOrWhiteSpace(SIshaOverride.Text) ? null : SIshaOverride.Text.Trim();

            s.ApplyStartupRegistry();
        s.Save();
        App.ApplyLanguage(s.Language);
        App.Instance.SetupAzkarTimer();
        App.Instance.SetupDailyAyah();

        // Widget toggle - handle both types
        if (s.WidgetEnabled)
        {
            if (s.WidgetType == "Clock")
            {
                if (App.Instance._clockWindow == null) App.Instance.ShowClockWidget();
                else App.Instance._clockWindow.Show();
                if (App.Instance._widgetWindow != null) App.Instance.HideWidget();
            }
            else
            {
                if (App.Instance._widgetWindow == null) App.Instance.ShowWidget();
                else App.Instance._widgetWindow.Show();
                if (App.Instance._clockWindow != null) App.Instance.HideClockWidget();
            }
        }
        else
        {
            if (App.Instance._widgetWindow != null) App.Instance.HideWidget();
            if (App.Instance._clockWindow != null) App.Instance.HideClockWidget();
        }

        // Reload prayer times if method or format or overrides changed
        LoadPrayerTimes();
    }

    private void OnSThemeChanged(object sender, SelectionChangedEventArgs e)
    {
        var theme = ((ComboBoxItem)STheme.SelectedItem).Content.ToString() ?? "Dark";
        App.Settings.Theme = theme; App.ApplyTheme(theme); App.Settings.Save();
    }

    private void OnSStartup(object sender, RoutedEventArgs e) { App.Settings.RunAtStartup = SStartup.IsChecked == true; App.Settings.ApplyStartupRegistry(); }

    private void OnSWidgetTypeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SWidgetType.SelectedItem is ComboBoxItem item && item.Tag is string type)
        {
            // Show/hide relevant settings panels
            var isClock = type == "Clock";
            PrayerWidgetSettings.Visibility = isClock ? Visibility.Collapsed : Visibility.Visible;
            ClockWidgetSettings.Visibility = isClock ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void OnSWidgetModeChanged(object sender, SelectionChangedEventArgs e)
    {
        // Applied on save
    }

    private void OnSWidgetOpacityChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (SWidgetOpacityLabel != null) SWidgetOpacityLabel.Text = $"{(int)e.NewValue}%";
    }

    private void OnSClockStyleChanged(object sender, SelectionChangedEventArgs e)
    {
        // Applied on save
    }

    private void OnSClockOpacityChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (SClockOpacityLabel != null) SClockOpacityLabel.Text = $"{(int)e.NewValue}%";
    }

    private void OnSClockDockedChanged(object sender, RoutedEventArgs e)
    {
        SClockClickThrough.IsEnabled = SClockDocked.IsChecked == true;
        if (SClockDocked.IsChecked != true) SClockClickThrough.IsChecked = false;
    }

    private void OnSClockClickThroughChanged(object sender, RoutedEventArgs e)
    {
        // Applied on save
    }

    private void OnSTestSound(object sender, RoutedEventArgs e) { App.Settings.AlarmSound = ((ComboBoxItem)SSound.SelectedItem).Content.ToString() ?? "built-in"; App.AlarmService.TestSound(); }
    private void OnSBrowseSound(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Sound files (*.wav;*.mp3)|*.wav;*.mp3|All files (*.*)|*.*",
            Title = "Select Alarm Sound"
        };
        if (dialog.ShowDialog() == true)
        {
            App.Settings.AlarmSound = dialog.FileName;
            SSound.Items.Add(new System.Windows.Controls.ComboBoxItem { Content = dialog.FileName });
            SSound.SelectedIndex = SSound.Items.Count - 1;
            App.Settings.Save();
        }
    }
    private void OnSAlarmVolumeChanged(object sender, RoutedPropertyChangedEventArgs<double> e) { if (SAlarmVolumeLabel != null) SAlarmVolumeLabel.Text = $"{(int)e.NewValue}%"; }
    private void OnSAccentChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (SAccentColor.SelectedItem is System.Windows.Controls.ComboBoxItem ci)
        {
            var color = ci.Content as string ?? "Default";
            App.Settings.AccentColor = color;
            App.ApplyAccentColor(color);
            App.Settings.Save();
        }
    }
    private void OnSFontScaleChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (SFontScaleLabel != null) SFontScaleLabel.Text = $"{(int)e.NewValue}%";
    }
    private void OnSSave(object sender, RoutedEventArgs e) { SaveSettings(); }

    // ====================================================================
    // QUALITY OF LIFE
    // ====================================================================
    private void PopulateSavedLocations()
    {
        SLocations.Items.Clear();
        foreach (var loc in App.Settings.SavedLocations)
            SLocations.Items.Add(new System.Windows.Controls.ComboBoxItem { Content = loc.Name, Tag = loc });
        if (SLocations.Items.Count > 0) SLocations.SelectedIndex = 0;
    }

    private void OnSaveLocation(object sender, RoutedEventArgs e)
    {
        var name = Microsoft.VisualBasic.Interaction.InputBox("Enter a name for this location:", "Save Location", App.Settings.ManualCity ?? "My Location");
        if (string.IsNullOrWhiteSpace(name)) return;
        App.Settings.SavedLocations.Add(new PrayerApp.Models.SavedLocation
        {
            Name = name,
            Latitude = App.Settings.Latitude,
            Longitude = App.Settings.Longitude
        });
        App.Settings.Save();
        PopulateSavedLocations();
        SStatusMsg.Text = $"Saved location: {name}";
    }

    private void OnLoadLocation(object sender, RoutedEventArgs e)
    {
        if (SLocations.SelectedItem is System.Windows.Controls.ComboBoxItem item && item.Tag is PrayerApp.Models.SavedLocation loc)
        {
            App.Settings.Latitude = loc.Latitude;
            App.Settings.Longitude = loc.Longitude;
            App.Settings.ManualCity = loc.Name;
            SLat.Text = loc.Latitude.ToString("F4");
            SLon.Text = loc.Longitude.ToString("F4");
            LocationText.Text = loc.Name;
            SStatusMsg.Text = $"Loaded: {loc.Name}";
            LoadPrayerTimes();
        }
    }

    private async void OnCheckUpdates(object sender, RoutedEventArgs e)
    {
        SStatusMsg.Text = "Checking for updates...";
        try
        {
            using var http = new System.Net.Http.HttpClient();
            http.DefaultRequestHeaders.UserAgent.ParseAdd("PrayerApp");
            var response = await http.GetStringAsync("https://api.github.com/repos/anomalyco/PrayerApp/releases/latest");
            var json = System.Text.Json.JsonDocument.Parse(response);
            var tag = json.RootElement.GetProperty("tag_name").GetString() ?? "unknown";
            SStatusMsg.Text = $"Latest version: {tag} (current: 1.0)";
        }
        catch
        {
            SStatusMsg.Text = "Could not check for updates.";
        }
    }

    private void OnExportPrayerTimes(object sender, RoutedEventArgs e)
    {
        if (_currentTimings == null) { SStatusMsg.Text = "No prayer times loaded."; return; }
        try
        {
            var lines = new List<string> { "Prayer,Time" };
            var use24h = App.Settings.Use24HourFormat;
            foreach (var kv in _currentTimings.Timings)
                lines.Add($"{kv.Key},{FetchService.FormatTime(kv.Value, use24h)}");
            var path = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                $"prayer_times_{DateTime.Now:yyyy-MM-dd}.csv");
            FileIO.AtomicWrite(path, string.Join(Environment.NewLine, lines));
            SStatusMsg.Text = $"Exported to {path}";
        }
        catch (Exception ex) { SStatusMsg.Text = $"Export failed: {ex.Message}"; }
    }

    private void OnBackup(object sender, RoutedEventArgs e)
    {
        SStatusMsg.Text = "Creating backup...";
        try
        {
            var src = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PrayerApp");
            var backup = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                $"PrayerApp_backup_{DateTime.Now:yyyy-MM-dd_HHmm}");
            if (System.IO.Directory.Exists(src))
            {
                System.IO.Directory.CreateDirectory(backup);
                foreach (var file in System.IO.Directory.GetFiles(src, "*.json"))
                    System.IO.File.Copy(file, System.IO.Path.Combine(backup, System.IO.Path.GetFileName(file)), true);
                SStatusMsg.Text = $"Backup saved to {backup}";
            }
            else SStatusMsg.Text = "No data to backup.";
        }
        catch (Exception ex) { SStatusMsg.Text = $"Backup failed: {ex.Message}"; }
    }

    private void OnRestore(object sender, RoutedEventArgs e)
    {
        var dialog = new System.Windows.Forms.FolderBrowserDialog();
        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            try
            {
                var src = dialog.SelectedPath;
                var dest = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PrayerApp");
                System.IO.Directory.CreateDirectory(dest);
                foreach (var file in System.IO.Directory.GetFiles(src, "*.json"))
                    System.IO.File.Copy(file, System.IO.Path.Combine(dest, System.IO.Path.GetFileName(file)), true);
                SStatusMsg.Text = "Data restored. Restart the app to apply.";
            }
            catch (Exception ex) { SStatusMsg.Text = $"Restore failed: {ex.Message}"; }
        }
    }

    // ====================================================================
    // WINDOW EVENTS
    // ====================================================================
    private void OnKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.W && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            App.Instance.ToggleWidget();
        else if (e.Key == Key.D1 && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            NavigateTo("prayer");
        else if (e.Key == Key.D2 && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            NavigateTo("calendar");
        else if (e.Key == Key.D3 && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            NavigateTo("quran");
        else if (e.Key == Key.D4 && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            NavigateTo("tasbih");
        else if (e.Key == Key.D5 && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            NavigateTo("settings");
        else if (e.Key == Key.Escape)
            WindowState = WindowState.Minimized;
    }

    private void OnStateChanged(object? sender, EventArgs e) { if (WindowState == WindowState.Minimized) { Hide(); } }
    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e) { e.Cancel = true; Hide(); WindowState = WindowState.Minimized; }

    protected override void OnClosed(EventArgs e)
    {
        _countdownTimer?.Stop();
        _qTracker.Save();
        _qBookmarkService.Save();
        _tTracker.Save();
        ClearPreNotifications();
        base.OnClosed(e);
    }
}
