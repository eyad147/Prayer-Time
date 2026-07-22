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
    private bool _qIgnoreText;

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

    public MainWindow()
    {
        InitializeComponent();
        PrayerList.ItemsSource = _prayerItems;
        _qTracker.Load();
        _tTracker.Load();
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
        PrayerSection.Visibility = tag == "prayer" ? Visibility.Visible : Visibility.Collapsed;
        CalendarSection.Visibility = tag == "calendar" ? Visibility.Visible : Visibility.Collapsed;
        QuranSection.Visibility = tag == "quran" ? Visibility.Visible : Visibility.Collapsed;
        TasbihSection.Visibility = tag == "tasbih" ? Visibility.Visible : Visibility.Collapsed;
        SettingsSection.Visibility = tag == "settings" ? Visibility.Visible : Visibility.Collapsed;
    }

    // ====================================================================
    // PRAYER TIMES
    // ====================================================================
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
                var json = await App.FetchService.FetchRawJsonAsync(App.Settings.Latitude, App.Settings.Longitude);
                if (json != null) { App.CacheService.Save(today, json); timings = App.FetchService.ParseTimings(json); }
            }
            if (timings != null)
            {
                _currentTimings = timings;
                BindPrayerTimes(timings);
                App.AlarmService.ScheduleAlarms(timings);
                StartCountdownTimer();
                StatusText.Text = "";
                _ = DetectLocationAsync();
                _ = RefreshFromApiAsync(today);
            }
            else StatusText.Text = "Could not load prayer times. Check your connection.";
        }
        catch (Exception ex) { StatusText.Text = $"Error: {ex.Message}"; }
    }

    private void BindPrayerTimes(PrayerTimings timings)
    {
        LocationText.Text = App.Settings.ManualCity ?? "Prayer Times";
        DateText.Text = timings.Date.ToString("dddd, d MMMM yyyy");
        HijriText.Text = $"{timings.HijriDate} AH";
        _prayerItems.Clear();
        foreach (var name in new[] { "Fajr", "Sunrise", "Dhuhr", "Asr", "Maghrib", "Isha" })
            if (timings.Timings.TryGetValue(name, out var ts))
                _prayerItems.Add(new PrayerItemViewModel(name, ts.ToString(@"hh\:mm"), ts));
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

    private async Task DetectLocationAsync()
    {
        if (!App.Settings.AutoDetectLocation) return;
        try
        {
            var loc = await App.LocationService.DetectLocationAsync();
            if (loc != null) await Dispatcher.InvokeAsync(() => LocationText.Text = $"{loc.City}, {loc.Country}");
        }
        catch { }
    }

    private async Task RefreshFromApiAsync(DateOnly date)
    {
        try
        {
            var json = await App.FetchService.FetchRawJsonAsync(App.Settings.Latitude, App.Settings.Longitude);
            if (json == null) return;
            App.CacheService.Save(date, json);
            var timings = App.FetchService.ParseTimings(json);
            if (timings != null) await Dispatcher.InvokeAsync(() =>
            {
                if (_currentTimings?.Date == date && !TimingsEqual(_currentTimings, timings))
                { _currentTimings = timings; BindPrayerTimes(timings); }
            });
        }
        catch { }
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

    private void RenderCalendar()
    {
        CalMonthNav.Text = $"{IslamicCalendarHelper.GetMonthName(_calMonth)} {_calYear} AH";
        var events = IslamicCalendarHelper.GetEventsForMonth(_calMonth);
        var items = events.Select(e => new { e.Day, e.Name, DayName = $"{IslamicCalendarHelper.GetMonthName(_calMonth)} {e.Day}" }).ToList();
        if (items.Count == 0) items.Add(new { Day = 0, Name = "No events this month", DayName = "" });
        CalEventsList.ItemsSource = items;
    }

    private void OnCalPrev(object sender, RoutedEventArgs e) { _calMonth--; if (_calMonth < 1) { _calMonth = 12; _calYear--; } RenderCalendar(); }
    private void OnCalNext(object sender, RoutedEventArgs e) { _calMonth++; if (_calMonth > 12) { _calMonth = 1; _calYear++; } RenderCalendar(); }

    // ====================================================================
    // QURAN LOG
    // ====================================================================
    private void InitQuran() => RefreshQuran();

    private void RefreshQuran()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var now = DateTime.Now;
        QToday.Text = _qTracker.GetDaily(today).ToString();
        QWeek.Text = _qTracker.GetWeekly(today).ToString();
        QMonth.Text = _qTracker.GetMonthly(now.Year, now.Month).ToString();
        QTotal.Text = _qTracker.GetTotal().ToString();
        QJuz.Text = _qTracker.GetJuz().ToString();
        QStreak.Text = _qTracker.GetStreak().ToString();

        _qIgnoreText = true;
        QPageInput.Text = _qTracker.GetDaily(today).ToString();
        _qIgnoreText = false;

        var entries = _qTracker.GetRecentEntries(14);
        QHistory.ItemsSource = entries.Select(e => new
        {
            DateStr = e.Date == today ? "Today" : e.Date == today.AddDays(-1) ? "Yesterday" : e.Date.ToString("ddd, d MMM"),
            e.Pages
        }).ToList();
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
        SFajr.AlarmOn = s.FajrAlarm; SFajr.Offset = s.FajrOffset;
        SDhuhr.AlarmOn = s.DhuhrAlarm; SDhuhr.Offset = s.DhuhrOffset;
        SAsr.AlarmOn = s.AsrAlarm; SAsr.Offset = s.AsrOffset;
        SMaghrib.AlarmOn = s.MaghribAlarm; SMaghrib.Offset = s.MaghribOffset;
        SIsha.AlarmOn = s.IshaAlarm; SIsha.Offset = s.IshaOffset;
        SWidget.IsChecked = s.WidgetEnabled;
        SOpacity.Value = s.WidgetOpacity * 100;
        SOpacityLabel.Text = $"{(int)(s.WidgetOpacity * 100)}%";
        SAzkar.IsChecked = s.ShowAzkar;
        SAzkarInterval.SelectedIndex = s.AzkarInterval switch { 15 => 0, 45 => 2, 60 => 3, _ => 1 };
        SAzkarDismiss.SelectedIndex = s.AzkarDismissTimeout switch { 5 => 0, 10 => 1, 30 => 3, _ => 2 };
        SCalendar.IsChecked = s.ShowCalendar;
        SQuranLog.IsChecked = s.ShowQuranLog;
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
        s.FajrAlarm = SFajr.AlarmOn; s.FajrOffset = SFajr.Offset;
        s.DhuhrAlarm = SDhuhr.AlarmOn; s.DhuhrOffset = SDhuhr.Offset;
        s.AsrAlarm = SAsr.AlarmOn; s.AsrOffset = SAsr.Offset;
        s.MaghribAlarm = SMaghrib.AlarmOn; s.MaghribOffset = SMaghrib.Offset;
        s.IshaAlarm = SIsha.AlarmOn; s.IshaOffset = SIsha.Offset;
        s.WidgetEnabled = SWidget.IsChecked == true;
        s.WidgetOpacity = SOpacity.Value / 100.0;
        s.ShowAzkar = SAzkar.IsChecked == true;
        s.AzkarInterval = SAzkarInterval.SelectedIndex switch { 0 => 15, 2 => 45, 3 => 60, _ => 30 };
        s.AzkarDismissTimeout = SAzkarDismiss.SelectedIndex switch { 0 => 5, 1 => 10, 3 => 30, _ => 15 };
        s.ShowCalendar = SCalendar.IsChecked == true;
        s.ShowQuranLog = SQuranLog.IsChecked == true;
        s.ApplyStartupRegistry();
        s.Save();
        App.Instance.SetupAzkarTimer();

        // Widget toggle
        if (s.WidgetEnabled && App.Instance._widgetWindow == null) App.Instance.ShowWidget();
        else if (!s.WidgetEnabled && App.Instance._widgetWindow != null) App.Instance.HideWidget();
    }

    private void OnSThemeChanged(object sender, SelectionChangedEventArgs e)
    {
        var theme = ((ComboBoxItem)STheme.SelectedItem).Content.ToString() ?? "Dark";
        App.Settings.Theme = theme; App.ApplyTheme(theme); App.Settings.Save();
    }

    private void OnSStartup(object sender, RoutedEventArgs e) { App.Settings.RunAtStartup = SStartup.IsChecked == true; App.Settings.ApplyStartupRegistry(); }
    private void OnSOpacityChanged(object sender, RoutedPropertyChangedEventArgs<double> e) { if (SOpacityLabel != null) SOpacityLabel.Text = $"{(int)e.NewValue}%"; }
    private void OnSTestSound(object sender, RoutedEventArgs e) { App.Settings.AlarmSound = ((ComboBoxItem)SSound.SelectedItem).Content.ToString() ?? "built-in"; App.AlarmService.TestSound(); }
    private void OnSSave(object sender, RoutedEventArgs e) { SaveSettings(); }

    // ====================================================================
    // WINDOW EVENTS
    // ====================================================================
    private void OnStateChanged(object? sender, EventArgs e) { if (WindowState == WindowState.Minimized) { Hide(); } }
    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e) { e.Cancel = true; Hide(); WindowState = WindowState.Minimized; }

    protected override void OnClosed(EventArgs e)
    {
        _countdownTimer?.Stop();
        _qTracker.Save();
        _tTracker.Save();
        base.OnClosed(e);
    }
}
