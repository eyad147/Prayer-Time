using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using PrayerApp.Models;
using PrayerApp.Services;

namespace PrayerApp.Views;

public enum WidgetMode { Minimal, Compact, Full }

public partial class WidgetWindow : Window
{
    private readonly ObservableCollection<PrayerItemViewModel> _prayerItems = [];
    private PrayerTimings? _currentTimings;
    private DispatcherTimer? _countdownTimer;
    private WidgetMode _mode = WidgetMode.Compact;
    private bool _locked;
    private bool _alwaysOnTop = true;

    public WidgetMode Mode
    {
        get => _mode;
        set
        {
            _mode = value;
            ApplyMode();
            App.Settings.WidgetMode = value.ToString();
            App.Settings.Save();
        }
    }

    public WidgetWindow()
    {
        InitializeComponent();
        PrayerList.ItemsSource = _prayerItems;
        LoadPosition();
        Mode = Enum.TryParse<WidgetMode>(App.Settings.WidgetMode, out var m) ? m : WidgetMode.Compact;
        Opacity = App.Settings.WidgetOpacity;
        _locked = App.Settings.WidgetLocked;
        _alwaysOnTop = App.Settings.WidgetAlwaysOnTop;
        Topmost = _alwaysOnTop;
        LoadPrayerTimes();
    }

    private void LoadPosition()
    {
        var wa = SystemParameters.WorkArea;
        if (App.Settings.WidgetX >= 0 && App.Settings.WidgetY >= 0)
        {
            Left = App.Settings.WidgetX;
            Top = App.Settings.WidgetY;
        }
        else
        {
            Left = wa.Right - Width - 20;
            Top = wa.Bottom - Height - 60;
        }

        // Clamp so the widget can never be lost off-screen after monitor changes
        Left = Math.Clamp(Left, wa.Left, Math.Max(wa.Left, wa.Right - Width));
        Top = Math.Clamp(Top, wa.Top, Math.Max(wa.Top, wa.Bottom - Height));
    }

    private void SavePosition()
    {
        App.Settings.WidgetX = Left;
        App.Settings.WidgetY = Top;
        App.Settings.Save();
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

            if (timings == null)
            {
                // Offline fallback: reuse the newest cached day
                var fallback = App.CacheService.LoadLatestAvailable(today);
                if (fallback != null)
                    timings = App.FetchService.ParseTimings(fallback);
            }

            if (timings != null)
            {
                _currentTimings = timings;
                BindPrayerTimes(timings);
                StartCountdownTimer();
            }
        }
        catch (Exception ex)
        {
            Logger.Log(ex, "Widget failed to load prayer times");
        }
    }

    private void BindPrayerTimes(PrayerTimings timings)
    {
        DateText.Text = timings.Date.ToString("ddd, d MMM yyyy");
        HijriText.Text = timings.HijriDate;

        // Show next event
        var today = DateOnly.FromDateTime(DateTime.Today);
        var nextEvent = IslamicCalendarHelper.Events
            .Select(e => new { e, Date = new DateOnly(
                int.TryParse(timings.HijriYear, out var hy) ? hy : 1446,
                e.Month, e.Day) })
            .FirstOrDefault(e => e.Date >= today);
        WidgetEventText.Text = nextEvent != null
            ? $"{nextEvent.e.Name}: {nextEvent.Date.Day} {IslamicCalendarHelper.GetMonthName(nextEvent.e.Month)}"
            : "";

        _prayerItems.Clear();
        var use24h = App.Settings.Use24HourFormat;
        var prayerNames = new[] { "Fajr", "Sunrise", "Dhuhr", "Asr", "Maghrib", "Isha" };

        foreach (var name in prayerNames)
        {
            if (timings.Timings.TryGetValue(name, out var ts))
            {
                var timeStr = FetchService.FormatTime(ts, use24h);
                _prayerItems.Add(new PrayerItemViewModel(name, timeStr, ts));
            }
        }

        UpdatePrayerStatus();
        ApplyMode();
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
        else
            nextPrayer.Countdown = $"00:{remaining.Minutes:D2}:{remaining.Seconds:D2}";

        // Check for Ramadan mode (Suhoor/Iftar)
        if (_currentTimings != null && App.Settings.Theme == "Ramadan")
        {
            var nowTime = DateTime.Now.TimeOfDay;
            if (_currentTimings.Timings.TryGetValue("Fajr", out var fajr) && nowTime < fajr)
            {
                var suhoorRemaining = fajr - nowTime;
                NextPrayerText.Text = $"Suhoor ends in {suhoorRemaining.Hours:D2}:{suhoorRemaining.Minutes:D2}:{suhoorRemaining.Seconds:D2}";
            }
            else if (_currentTimings.Timings.TryGetValue("Maghrib", out var maghrib) && nowTime < maghrib)
            {
                var iftarRemaining = maghrib - nowTime;
                NextPrayerText.Text = $"Iftar in {iftarRemaining.Hours:D2}:{iftarRemaining.Minutes:D2}:{iftarRemaining.Seconds:D2}";
            }
            else
            {
                NextPrayerText.Text = $"Next: {nextPrayer.Name} — {nextPrayer.Countdown}";
            }
        }
        else
        {
            NextPrayerText.Text = $"Next: {nextPrayer.Name} — {nextPrayer.Countdown}";
        }
    }

    private void ApplyMode()
    {
        switch (_mode)
        {
            case WidgetMode.Minimal:
                DatePanel.Visibility = Visibility.Collapsed;
                PrayerList.Visibility = Visibility.Collapsed;
                RootBorder.CornerRadius = new CornerRadius(8);
                Width = 220;
                break;

            case WidgetMode.Compact:
                DatePanel.Visibility = Visibility.Collapsed;
                PrayerList.Visibility = Visibility.Visible;
                RootBorder.CornerRadius = new CornerRadius(10);
                Width = 280;
                break;

            case WidgetMode.Full:
                DatePanel.Visibility = Visibility.Visible;
                PrayerList.Visibility = Visibility.Visible;
                RootBorder.CornerRadius = new CornerRadius(10);
                Width = 300;
                break;
        }
    }

    public void SetOpacity(double opacity)
    {
        Opacity = opacity;
        App.Settings.WidgetOpacity = opacity;
        App.Settings.Save();
    }

    private void OnDragMove(object sender, MouseButtonEventArgs e)
    {
        if (_locked) return;
        DragMove();
    }

    // Save once per drag (release) instead of ~60 writes/sec during DragMove
    private void OnDragRelease(object sender, MouseButtonEventArgs e)
    {
        SavePosition();
    }

    private void OnRightClick(object sender, MouseButtonEventArgs e)
    {
        var menu = new System.Windows.Controls.ContextMenu();
        menu.PlacementTarget = RootBorder;

        AddMenuItem(menu, "Minimal", WidgetMode.Minimal);
        AddMenuItem(menu, "Compact", WidgetMode.Compact);
        AddMenuItem(menu, "Full", WidgetMode.Full);

        menu.Items.Add(new System.Windows.Controls.Separator());

        var opacityItem = new System.Windows.Controls.MenuItem { Header = "Opacity" };
        AddOpacityItem(opacityItem, "50%", 0.5);
        AddOpacityItem(opacityItem, "60%", 0.6);
        AddOpacityItem(opacityItem, "70%", 0.7);
        AddOpacityItem(opacityItem, "80%", 0.8);
        AddOpacityItem(opacityItem, "90%", 0.9);
        AddOpacityItem(opacityItem, "100%", 1.0);
        menu.Items.Add(opacityItem);

        menu.Items.Add(new System.Windows.Controls.Separator());

        var lockItem = new System.Windows.Controls.MenuItem
        {
            Header = "Lock Position",
            IsCheckable = true,
            IsChecked = _locked
        };
        lockItem.Click += (_, _) =>
        {
            _locked = !_locked;
            App.Settings.WidgetLocked = _locked;
            App.Settings.Save();
        };
        menu.Items.Add(lockItem);

        var topItem = new System.Windows.Controls.MenuItem
        {
            Header = "Always on Top",
            IsCheckable = true,
            IsChecked = _alwaysOnTop
        };
        topItem.Click += (_, _) =>
        {
            _alwaysOnTop = !_alwaysOnTop;
            Topmost = _alwaysOnTop;
            App.Settings.WidgetAlwaysOnTop = _alwaysOnTop;
            App.Settings.Save();
        };
        menu.Items.Add(topItem);

        menu.Items.Add(new System.Windows.Controls.Separator());
        var closeItem = new System.Windows.Controls.MenuItem { Header = "Close" };
        closeItem.Click += (_, _) => Hide();
        menu.Items.Add(closeItem);

        menu.IsOpen = true;
    }

    private void AddMenuItem(System.Windows.Controls.ContextMenu menu, string header, WidgetMode mode)
    {
        var item = new System.Windows.Controls.MenuItem { Header = header };
        item.IsCheckable = true;
        item.IsChecked = _mode == mode;
        item.Click += (_, _) => Mode = mode;
        menu.Items.Add(item);
    }

    private static void AddOpacityItem(System.Windows.Controls.MenuItem parent, string header, double opacity)
    {
        var item = new System.Windows.Controls.MenuItem { Header = header };
        item.Click += (_, e) =>
        {
            if (e.Source is System.Windows.Controls.MenuItem mi)
            {
                var window = Window.GetWindow(mi) as WidgetWindow;
                window?.SetOpacity(opacity);
            }
        };
        parent.Items.Add(item);
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        Hide();
        App.Settings.WidgetEnabled = false;
        App.Settings.Save();
    }

    private void OnDeactivated(object? sender, EventArgs e)
    {
        SavePosition();
    }

    protected override void OnClosed(EventArgs e)
    {
        _countdownTimer?.Stop();
        SavePosition();
        base.OnClosed(e);
    }
}
