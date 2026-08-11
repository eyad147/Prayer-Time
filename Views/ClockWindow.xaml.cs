using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using PrayerApp.Models;
using PrayerApp.Services;

namespace PrayerApp.Views;

public enum ClockStyle { Digital, Analog, Minimal }

public partial class ClockWindow : Window
{
    private readonly DispatcherTimer _timer = new();
    private ClockStyle _clockStyle = ClockStyle.Digital;
    private bool _locked;
    private bool _alwaysOnTop = true;
    private bool _dockedToDesktop;
    private bool _clickThrough;

    public ClockStyle ClockStyle
    {
        get => _clockStyle;
        set
        {
            _clockStyle = value;
            ApplyStyle();
            App.Settings.ClockStyle = value.ToString();
            App.Settings.Save();
        }
    }

    public bool DockedToDesktop
    {
        get => _dockedToDesktop;
        set
        {
            _dockedToDesktop = value;
            ApplyDockState();
            App.Settings.ClockDesktopDocked = value;
            App.Settings.Save();
        }
    }

    public bool ClickThrough
    {
        get => _clickThrough;
        set
        {
            _clickThrough = value;
            DesktopLayerService.SetClickThrough(this, value);
            App.Settings.ClockClickThrough = value;
            App.Settings.Save();
        }
    }

    public ClockWindow()
    {
        InitializeComponent();

        // Load settings
        _clockStyle = Enum.TryParse<ClockStyle>(App.Settings.ClockStyle, out var s) ? s : ClockStyle.Digital;
        _locked = App.Settings.ClockLocked;
        _alwaysOnTop = App.Settings.ClockAlwaysOnTop;
        _dockedToDesktop = App.Settings.ClockDesktopDocked;
        _clickThrough = App.Settings.ClockClickThrough;
        Opacity = App.Settings.ClockOpacity;

        Topmost = _alwaysOnTop;
        LoadPosition();

        ApplyStyle();
        ApplyDockState();
        DesktopLayerService.SetClickThrough(this, _clickThrough);

        // Start timer
        _timer.Interval = TimeSpan.FromSeconds(1);
        _timer.Tick += (_, _) => UpdateClock();
        _timer.Start();

        UpdateClock();
    }

    private void LoadPosition()
    {
        var wa = SystemParameters.WorkArea;
        if (App.Settings.ClockX >= 0 && App.Settings.ClockY >= 0)
        {
            Left = App.Settings.ClockX;
            Top = App.Settings.ClockY;
        }
        else
        {
            // Default: top-center of screen
            Left = wa.Left + (wa.Width - Width) / 2;
            Top = wa.Top + 40;
        }

        Left = Math.Clamp(Left, wa.Left, Math.Max(wa.Left, wa.Right - Width));
        Top = Math.Clamp(Top, wa.Top, Math.Max(wa.Top, wa.Bottom - Height));
    }

    private void SavePosition()
    {
        App.Settings.ClockX = Left;
        App.Settings.ClockY = Top;
        App.Settings.Save();
    }

    private void ApplyStyle()
    {
        DigitalClock.Visibility = Visibility.Collapsed;
        AnalogClock.Visibility = Visibility.Collapsed;
        MinimalClock.Visibility = Visibility.Collapsed;

        switch (_clockStyle)
        {
            case ClockStyle.Digital:
                DigitalClock.Visibility = Visibility.Visible;
                Width = 340;
                break;
            case ClockStyle.Analog:
                AnalogClock.Visibility = Visibility.Visible;
                BuildAnalogFace();
                Width = 300;
                break;
            case ClockStyle.Minimal:
                MinimalClock.Visibility = Visibility.Visible;
                Width = 220;
                break;
        }
    }

    private void BuildAnalogFace()
    {
        HourMarkersCanvas.Children.Clear();
        var center = new System.Windows.Point(120, 120);
        var radius = 110;

        for (int i = 0; i < 60; i++)
        {
            var angle = i * 6 * Math.PI / 180 - Math.PI / 2;
            var isHour = i % 5 == 0;
            var inner = isHour ? radius - 20 : radius - 10;
            var outer = radius - 2;

            var x1 = center.X + inner * Math.Cos(angle);
            var y1 = center.Y + inner * Math.Sin(angle);
            var x2 = center.X + outer * Math.Cos(angle);
            var y2 = center.Y + outer * Math.Sin(angle);

            var line = new Line
            {
                X1 = x1, Y1 = y1,
                X2 = x2, Y2 = y2,
                Stroke = isHour ? (System.Windows.Media.Brush)FindResource("TextPrimary") : (System.Windows.Media.Brush)FindResource("TextMuted"),
                StrokeThickness = isHour ? 3 : 1.5,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            HourMarkersCanvas.Children.Add(line);

            // Hour numbers
            if (isHour)
            {
                var hour = i == 0 ? 12 : i / 5;
                var numAngle = (i - 15) * 6 * Math.PI / 180; // offset for 12 at top
                var numRadius = radius - 38;
                var nx = center.X + numRadius * Math.Cos(numAngle) - 8;
                var ny = center.Y + numRadius * Math.Sin(numAngle) - 8;

                var text = new TextBlock
                {
                    Text = hour.ToString(),
                    FontSize = 14,
                    FontWeight = FontWeights.Medium,
                    Foreground = (System.Windows.Media.Brush)FindResource("TextPrimary"),
                    Width = 30,
                    TextAlignment = TextAlignment.Center
                };
                Canvas.SetLeft(text, nx);
                Canvas.SetTop(text, ny);
                HourMarkersCanvas.Children.Add(text);
            }
        }
    }

    private void ApplyDockState()
    {
        try
        {
            if (_dockedToDesktop)
            {
                DesktopLayerService.DockToDesktop(this);
                Topmost = false; // Not needed when docked
            }
            else
            {
                DesktopLayerService.UndockFromDesktop(this);
                Topmost = _alwaysOnTop;
            }
        }
        catch { }
    }

    private void UpdateClock()
    {
        var now = DateTime.Now;
        var use24h = App.Settings.Use24HourFormat;

        // Digital style
        if (_clockStyle == ClockStyle.Digital)
        {
            TimeHours.Text = now.ToString(use24h ? "HH" : "hh");
            TimeMinutes.Text = now.ToString("mm");
            TimeSeconds.Text = now.ToString("ss");
            TimeAmPm.Text = use24h ? "" : now.ToString("tt");
            TimeColon.Opacity = now.Second % 2 == 0 ? 1 : 0.3; // Blinking colon
        }

        // Minimal style
        if (_clockStyle == ClockStyle.Minimal)
        {
            MinimalTime.Text = now.ToString(use24h ? "HH:mm" : "hh:mm");
            MinimalSeconds.Text = now.ToString(":ss");
            MinimalAmPm.Text = use24h ? "" : now.ToString("tt");
        }

        // Analog style - rotate hands
        if (_clockStyle == ClockStyle.Analog)
        {
            var hourAngle = (now.Hour % 12 + now.Minute / 60.0) * 30; // 30 deg per hour
            var minuteAngle = now.Minute * 6; // 6 deg per minute
            var secondAngle = now.Second * 6;

            HourHandTransform.Angle = hourAngle;
            MinuteHandTransform.Angle = minuteAngle;
            SecondHandTransform.Angle = secondAngle;

            AnalogTimeText.Text = now.ToString(use24h ? "HH:mm:ss" : "hh:mm:ss tt");
        }

        // Date (all styles)
        var dateStr = now.ToString("dddd, d MMMM yyyy");
        DateText.Text = dateStr;
        AnalogDateText.Text = dateStr;

        // Hijri date - will be updated in UpdateNextPrayer with timings
        HijriText.Text = "Loading...";
        AnalogHijriText.Text = "Loading...";

        // Next prayer
        UpdateNextPrayer();
    }

    private void UpdateNextPrayer()
    {
        try
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var cached = App.CacheService.Load(today);
            if (cached == null) return;

            var timings = App.FetchService.ParseTimings(cached);
            if (timings == null) return;

            var now = DateTime.Now.TimeOfDay;
            var prayerNames = new[] { "Fajr", "Sunrise", "Dhuhr", "Asr", "Maghrib", "Isha" };
            var nextPrayer = prayerNames
                .Where(n => timings.Timings.TryGetValue(n, out var ts) && ts > now)
                .Select(n => new { Name = n, Time = timings.Timings[n] })
                .FirstOrDefault();

            if (nextPrayer == null)
            {
                // Next day Fajr
                if (timings.Timings.TryGetValue("Fajr", out var fajr))
                    nextPrayer = new { Name = "Fajr", Time = fajr };
            }

            if (nextPrayer != null)
            {
                var remaining = nextPrayer.Time >= now
                    ? nextPrayer.Time - now
                    : nextPrayer.Time.Add(TimeSpan.FromHours(24)) - now;

                var text = $"{nextPrayer.Name} in {remaining.Hours:D2}:{remaining.Minutes:D2}:{remaining.Seconds:D2}";

                if (_clockStyle == ClockStyle.Digital)
                {
                    NextPrayerText.Text = text;
                    NextPrayerPanel.Visibility = Visibility.Visible;
                }
                else if (_clockStyle == ClockStyle.Analog)
                {
                    AnalogNextPrayerText.Text = text;
                    AnalogNextPrayerPanel.Visibility = Visibility.Visible;
                }

                // Islamic event
                var todayDate = DateOnly.FromDateTime(DateTime.Today);
                var nextEvent = IslamicCalendarHelper.Events
                    .Select(e => new { e, Date = new DateOnly(
                        int.TryParse(timings.HijriYear, out var hy) ? hy : 1446,
                        e.Month, e.Day) })
                    .FirstOrDefault(e => e.Date >= todayDate);

                if (nextEvent != null)
                {
                    var eventText = $"📅 {nextEvent.e.Name}: {nextEvent.Date.Day} {IslamicCalendarHelper.GetMonthName(nextEvent.e.Month)}";
                    if (_clockStyle == ClockStyle.Digital)
                    {
                        EventText.Text = eventText;
                        EventText.Visibility = Visibility.Visible;
                    }

                    // Update Hijri date with timings info
                    var hijri = IslamicCalendarHelper.GetHijriDate(DateTime.Now, timings.HijriYear);
                    HijriText.Text = hijri;
                    AnalogHijriText.Text = hijri;
                }
            }
        }
        catch { }
    }

    private void OnDragMove(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        try
        {
            if (_locked) return;
            if (_dockedToDesktop && _clickThrough) return; // Can't drag in click-through mode
            DragMove();
        }
        catch { }
    }

    private void OnDragRelease(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        try { SavePosition(); } catch { }
    }

    private void OnRightClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        try
        {
            var menu = new System.Windows.Controls.ContextMenu();
            menu.PlacementTarget = RootBorder;

            // Style selector
            var styleItem = new System.Windows.Controls.MenuItem { Header = "Clock Style" };
            AddStyleItem(styleItem, "Digital", ClockStyle.Digital);
            AddStyleItem(styleItem, "Analog", ClockStyle.Analog);
            AddStyleItem(styleItem, "Minimal", ClockStyle.Minimal);
            menu.Items.Add(styleItem);

            menu.Items.Add(new System.Windows.Controls.Separator());

            // Opacity
            var opacityItem = new System.Windows.Controls.MenuItem { Header = "Opacity" };
            AddOpacityItem(opacityItem, "50%", 0.5);
            AddOpacityItem(opacityItem, "60%", 0.6);
            AddOpacityItem(opacityItem, "70%", 0.7);
            AddOpacityItem(opacityItem, "80%", 0.8);
            AddOpacityItem(opacityItem, "90%", 0.9);
            AddOpacityItem(opacityItem, "100%", 1.0);
            menu.Items.Add(opacityItem);

            menu.Items.Add(new System.Windows.Controls.Separator());

            // Dock to desktop (Rainmeter mode)
            var dockItem = new System.Windows.Controls.MenuItem
            {
                Header = "Dock to Desktop (Rainmeter mode)",
                IsCheckable = true,
                IsChecked = _dockedToDesktop,
                ToolTip = "Places clock on desktop layer — behind all windows, above wallpaper"
            };
            dockItem.Click += (_, _) => DockedToDesktop = !_dockedToDesktop;
            menu.Items.Add(dockItem);

            // Click-through
            var clickItem = new System.Windows.Controls.MenuItem
            {
                Header = "Click-through (mouse passes through)",
                IsCheckable = true,
                IsChecked = _clickThrough,
                IsEnabled = _dockedToDesktop,
                ToolTip = "Only works when docked to desktop"
            };
            clickItem.Click += (_, _) => ClickThrough = !_clickThrough;
            menu.Items.Add(clickItem);

            menu.Items.Add(new System.Windows.Controls.Separator());

            // Lock position
            var lockItem = new System.Windows.Controls.MenuItem
            {
                Header = "Lock Position",
                IsCheckable = true,
                IsChecked = _locked
            };
            lockItem.Click += (_, _) =>
            {
                _locked = !_locked;
                App.Settings.ClockLocked = _locked;
                App.Settings.Save();
            };
            menu.Items.Add(lockItem);

            // Always on top
            var topItem = new System.Windows.Controls.MenuItem
            {
                Header = "Always on Top",
                IsCheckable = true,
                IsChecked = _alwaysOnTop,
                IsEnabled = !_dockedToDesktop
            };
            topItem.Click += (_, _) =>
            {
                _alwaysOnTop = !_alwaysOnTop;
                Topmost = _alwaysOnTop;
                App.Settings.ClockAlwaysOnTop = _alwaysOnTop;
                App.Settings.Save();
            };
            menu.Items.Add(topItem);

            menu.Items.Add(new System.Windows.Controls.Separator());

            // Switch to Prayer Widget
            var switchItem = new System.Windows.Controls.MenuItem { Header = "Switch to Prayer Times Widget" };
            switchItem.Click += (_, _) => SwitchToPrayerWidget();
            menu.Items.Add(switchItem);

            menu.Items.Add(new System.Windows.Controls.Separator());

            var closeItem = new System.Windows.Controls.MenuItem { Header = "Close Clock" };
            closeItem.Click += (_, _) => Hide();
            menu.Items.Add(closeItem);

            menu.IsOpen = true;
        }
        catch { }
    }

    private void AddStyleItem(System.Windows.Controls.MenuItem parent, string header, ClockStyle style)
    {
        var item = new System.Windows.Controls.MenuItem { Header = header };
        item.IsCheckable = true;
        item.IsChecked = _clockStyle == style;
        item.Click += (_, _) => ClockStyle = style;
        parent.Items.Add(item);
    }

    private static void AddOpacityItem(System.Windows.Controls.MenuItem parent, string header, double opacity)
    {
        var item = new System.Windows.Controls.MenuItem { Header = header };
        item.Click += (_, e) =>
        {
            if (e.Source is System.Windows.Controls.MenuItem mi)
            {
                var window = Window.GetWindow(mi) as ClockWindow;
                window?.SetOpacity(opacity);
            }
        };
        parent.Items.Add(item);
    }

    public void SetOpacity(double opacity)
    {
        Opacity = opacity;
        App.Settings.ClockOpacity = opacity;
        App.Settings.Save();
    }

    private void SwitchToPrayerWidget()
    {
        Hide();
        App.Settings.WidgetType = "Prayer";
        App.Settings.Save();
        App.Instance?.ShowWidget();
    }

    private void OnDeactivated(object? sender, EventArgs e)
    {
        SavePosition();
    }

    protected override void OnClosed(EventArgs e)
    {
        _timer.Stop();
        if (_dockedToDesktop)
            DesktopLayerService.UndockFromDesktop(this);
        SavePosition();
        base.OnClosed(e);
    }
}