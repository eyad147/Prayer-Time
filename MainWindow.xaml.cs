using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Threading;
using PrayerApp.Models;

namespace PrayerApp;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<PrayerItemViewModel> _prayerItems = [];
    private PrayerTimings? _currentTimings;
    private DispatcherTimer? _countdownTimer;

    public MainWindow()
    {
        InitializeComponent();
        PrayerList.ItemsSource = _prayerItems;
        LoadPrayerTimes();
    }

    private void StartCountdownTimer()
    {
        _countdownTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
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

            if (cached != null)
                timings = App.FetchService.ParseTimings(cached);

            if (timings == null)
            {
                var json = await App.FetchService.FetchRawJsonAsync(
                    App.Settings.Latitude, App.Settings.Longitude);
                if (json != null)
                {
                    App.CacheService.Save(today, json);
                    timings = App.FetchService.ParseTimings(json);
                }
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
            else
            {
                StatusText.Text = "Could not load prayer times. Check your connection.";
            }
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Error: {ex.Message}";
        }
    }

    private void BindPrayerTimes(PrayerTimings timings)
    {
        LocationText.Text = App.Settings.ManualCity ?? "Prayer Times";
        DateText.Text = timings.Date.ToString("dddd, d MMMM yyyy");
        HijriText.Text = $"{timings.HijriDate} AH";

        _prayerItems.Clear();
        var prayerNames = new[] { "Fajr", "Sunrise", "Dhuhr", "Asr", "Maghrib", "Isha" };

        foreach (var name in prayerNames)
        {
            if (timings.Timings.TryGetValue(name, out var ts))
            {
                var timeStr = ts.ToString(@"hh\:mm");
                _prayerItems.Add(new PrayerItemViewModel(name, timeStr, ts));
            }
        }

        UpdatePrayerStatus();
    }

    private void UpdatePrayerStatus()
    {
        if (_prayerItems.Count == 0) return;

        var now = DateTime.Now.TimeOfDay;
        PrayerItemViewModel? nextPrayer = null;

        foreach (var item in _prayerItems)
        {
            item.IsPast = item.TimeOfDay <= now;
            item.IsNext = false;

            if (!item.IsPast && nextPrayer == null)
                nextPrayer = item;
        }

        nextPrayer ??= _prayerItems[0];
        nextPrayer.IsNext = true;

        TimeSpan remaining;
        if (nextPrayer.TimeOfDay >= now)
            remaining = nextPrayer.TimeOfDay - now;
        else
            remaining = nextPrayer.TimeOfDay.Add(TimeSpan.FromHours(24)) - now;

        if (remaining.TotalHours >= 1)
            nextPrayer.Countdown = $"{remaining.Hours:D2}:{remaining.Minutes:D2}:{remaining.Seconds:D2}";
        else if (remaining.TotalMinutes >= 1)
            nextPrayer.Countdown = $"{remaining.Minutes:D2}:{remaining.Seconds:D2}";
        else
            nextPrayer.Countdown = $"0:{remaining.Seconds:D2}";

        NextPrayerBanner.Visibility = Visibility.Visible;
        NextPrayerText.Text = $"Next: {nextPrayer.Name} — {remaining.Hours:D2}:{remaining.Minutes:D2}:{remaining.Seconds:D2}";
    }

    private async Task DetectLocationAsync()
    {
        if (!App.Settings.AutoDetectLocation) return;

        try
        {
            var loc = await App.LocationService.DetectLocationAsync();
            if (loc != null)
            {
                await Dispatcher.InvokeAsync(() =>
                {
                    LocationText.Text = $"{loc.City}, {loc.Country}";
                });
            }
        }
        catch
        {
            // Ignore location errors
        }
    }

    private async Task RefreshFromApiAsync(DateOnly date)
    {
        try
        {
            var json = await App.FetchService.FetchRawJsonAsync(
                App.Settings.Latitude, App.Settings.Longitude);
            if (json == null) return;

            App.CacheService.Save(date, json);
            var timings = App.FetchService.ParseTimings(json);
            if (timings != null)
            {
                await Dispatcher.InvokeAsync(() =>
                {
                    if (_currentTimings?.Date == date && !TimingsEqual(_currentTimings, timings))
                    {
                        _currentTimings = timings;
                        BindPrayerTimes(timings);
                    }
                });
            }
        }
        catch
        {
            // Background refresh failure is non-critical
        }
    }

    private static bool TimingsEqual(PrayerTimings a, PrayerTimings b)
    {
        if (a.Timings.Count != b.Timings.Count) return false;
        foreach (var kv in a.Timings)
        {
            if (!b.Timings.TryGetValue(kv.Key, out var ts) || ts != kv.Value)
                return false;
        }
        return true;
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized)
        {
            Hide();
        }
    }

    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        e.Cancel = true;
        Hide();
        WindowState = WindowState.Minimized;
    }
}
