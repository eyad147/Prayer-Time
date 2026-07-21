using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using PrayerApp.Models;

namespace PrayerApp.Views;

public enum WidgetMode { Minimal, Compact, Full }

public partial class WidgetWindow : Window
{
    private readonly ObservableCollection<PrayerItemViewModel> _prayerItems = [];
    private PrayerTimings? _currentTimings;
    private DispatcherTimer? _countdownTimer;
    private WidgetMode _mode = WidgetMode.Compact;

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
        LoadPrayerTimes();
    }

    private void LoadPosition()
    {
        if (App.Settings.WidgetX >= 0 && App.Settings.WidgetY >= 0)
        {
            Left = App.Settings.WidgetX;
            Top = App.Settings.WidgetY;
        }
        else
        {
            Left = SystemParameters.WorkArea.Right - Width - 20;
            Top = SystemParameters.WorkArea.Bottom - Height - 60;
        }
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

            if (timings != null)
            {
                _currentTimings = timings;
                BindPrayerTimes(timings);
                StartCountdownTimer();
            }
        }
        catch
        {
            // Widget silently fails
        }
    }

    private void BindPrayerTimes(PrayerTimings timings)
    {
        DateText.Text = timings.Date.ToString("ddd, d MMM yyyy");
        HijriText.Text = timings.HijriDate;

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
            nextPrayer.Countdown = $"{remaining.Minutes:D2}:{remaining.Seconds:D2}";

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
        DragMove();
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
