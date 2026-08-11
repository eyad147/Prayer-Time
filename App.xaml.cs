using System.Globalization;
using System.Net.Http;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using PrayerApp.Services;
using PrayerApp.Views;

namespace PrayerApp;

public partial class App : System.Windows.Application
{
    public static SettingsService Settings { get; } = new();
    public static HttpClient HttpClient { get; } = new() { Timeout = TimeSpan.FromSeconds(15) };
    public static FetchService FetchService { get; private set; } = null!;
    public static LocationService LocationService { get; private set; } = null!;
    public static CacheService CacheService { get; } = new();
    public static AlarmService AlarmService { get; private set; } = null!;
    public static App Instance { get; private set; } = null!;

    private System.Windows.Forms.NotifyIcon? _trayIcon;
    private System.Timers.Timer? _dailyPrefetchTimer;
    private MainWindow? _mainWindow;
    internal WidgetWindow? _widgetWindow;
    internal ClockWindow? _clockWindow;

    // Single-instance guard: a second launch exits immediately.
    private static readonly Mutex _instanceMutex = new(initiallyOwned: true, "Local\\PrayerApp_SingleInstance");
    private bool _ownsMutex;

    private System.Windows.Forms.ToolStripMenuItem? _showWindowItem;
    private System.Windows.Forms.ToolStripMenuItem? _showWidgetItem;
    private System.Windows.Forms.ToolStripMenuItem? _widgetTypeItem;
    private System.Windows.Forms.ToolStripMenuItem? _widgetModeItem;
    private System.Windows.Forms.ToolStripMenuItem? _clockStyleItem;
    private System.Windows.Forms.ToolStripMenuItem? _calendarItem;
    private System.Windows.Forms.ToolStripMenuItem? _quranLogItem;
    private System.Windows.Forms.ToolStripMenuItem? _azkarItem;
    private System.Timers.Timer? _azkarTimer;
    private System.Timers.Timer? _dailyAyahTimer;
    private string _lastAyahDate = "";

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Instance = this;

        // Second instance: signal the user and exit immediately.
        if (!_instanceMutex.WaitOne(TimeSpan.Zero, true))
        {
            Logger.Log("Second instance detected — exiting.");
            Shutdown();
            return;
        }
        _ownsMutex = true;

        Settings.Load();
        FetchService = new FetchService(HttpClient);
        LocationService = new LocationService(HttpClient);
        AlarmService = new AlarmService();

        ApplyLanguage(Settings.Language);
        ApplyTheme(Settings.Theme);
        CreateTrayIcon();

        // Schedule alarms from cached timings if available (fast, local)
        AlarmService.TryScheduleFromCache();

        if (!Settings.StartMinimized)
            ShowMainWindow();

        // Show the configured widget type
        if (Settings.WidgetEnabled)
        {
            if (Settings.WidgetType == "Clock")
                ShowClockWidget();
            else
                ShowWidget();
        }

        // Defer non-critical background work to keep startup snappy
        Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () =>
        {
            Settings.ApplyStartupRegistry(); // Registry I/O
            SetupDailyPrefetch();
            SetupAzkarTimer();
            SetupDailyAyah();
        });
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _dailyPrefetchTimer?.Stop();
        _dailyPrefetchTimer?.Dispose();
        _azkarTimer?.Stop();
        _azkarTimer?.Dispose();
        _dailyAyahTimer?.Stop();
        _dailyAyahTimer?.Dispose();
        _trayIcon?.Dispose();
        _widgetWindow?.Close();
        _clockWindow?.Close();
        AlarmService.Shutdown();
        Settings.Save();
        if (_ownsMutex)
        {
            _instanceMutex.ReleaseMutex();
            _ownsMutex = false;
        }
        base.OnExit(e);
    }

    /// <summary>Applies the app-language culture to all new threads. Unknown
    /// codes fall back to the invariant culture (no culture-specific output).</summary>
    public static void ApplyLanguage(string code)
    {
        CultureInfo culture = code switch
        {
            "en" => new CultureInfo("en"),
            "ar" => new CultureInfo("ar"),
            "tr" => new CultureInfo("tr"),
            "fr" => new CultureInfo("fr"),
            "ur" => new CultureInfo("ur"),
            _ => CultureInfo.InvariantCulture
        };
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
    }

    public static void ApplyTheme(string themeName)
    {
        if (Current is not App app) return;

        var uri = themeName switch
        {
            "Light" => "Themes/Light.xaml",
            "Ramadan" => "Themes/Ramadan.xaml",
            _ => "Themes/Dark.xaml"
        };

        var dict = new ResourceDictionary
        {
            Source = new Uri(uri, UriKind.Relative)
        };

        // Replace theme dictionary (index 0) but preserve Styles.xaml (index 1)
        if (app.Resources.MergedDictionaries.Count > 0)
            app.Resources.MergedDictionaries[0] = dict;
        else
        {
            app.Resources.MergedDictionaries.Add(dict);
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("Themes/Styles.xaml", UriKind.Relative) });
        }

        ApplyAccentColor(Settings.AccentColor);
    }

    public static void ApplyAccentColor(string colorName)
    {
        if (Current is not App app) return;

        var accentBrush = colorName switch
        {
            "Green" => new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(76, 175, 80)),
            "Blue" => new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(33, 150, 243)),
            "Purple" => new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(156, 39, 176)),
            "Orange" => new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 152, 0)),
            "Teal" => new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0, 150, 136)),
            _ => null // use theme default
        };

        if (accentBrush != null)
        {
            app.Resources["Accent"] = accentBrush;
            app.Resources["TextAccent"] = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Colors.White);
        }
        else if (app.Resources.Contains("Accent"))
        {
            app.Resources.Remove("Accent");
            app.Resources.Remove("TextAccent");
        }
    }

    public void ShowMainWindow()
    {
        if (_mainWindow == null || !_mainWindow.IsVisible)
        {
            _mainWindow = new MainWindow();
            _mainWindow.Show();
        }
        else
        {
            _mainWindow.WindowState = WindowState.Normal;
            _mainWindow.Activate();
        }
    }

    public void ShowWidget()
    {
        if (_widgetWindow == null || !_widgetWindow.IsVisible)
        {
            _widgetWindow = new WidgetWindow();
            _widgetWindow.Show();
            _widgetWindow.Closed += (_, _) =>
            {
                _widgetWindow = null;
                UpdateWidgetMenuItems();
            };
        }
        else
        {
            _widgetWindow.Show();
            _widgetWindow.Activate();
        }

        Settings.WidgetEnabled = true;
        Settings.Save();
        UpdateWidgetMenuItems();
    }

    public void HideWidget()
    {
        if (_widgetWindow != null)
        {
            _widgetWindow.Hide();
            Settings.WidgetEnabled = false;
            Settings.Save();
            UpdateWidgetMenuItems();
        }
    }

    public void ToggleWidget()
    {
        if (_widgetWindow != null && _widgetWindow.IsVisible)
            HideWidget();
        else
            ShowWidget();
    }

    public void ShowClockWidget()
    {
        if (_clockWindow == null || !_clockWindow.IsVisible)
        {
            _clockWindow = new ClockWindow();
            _clockWindow.Show();
            _clockWindow.Closed += (_, _) =>
            {
                _clockWindow = null;
                UpdateWidgetMenuItems();
            };
        }
        else
        {
            _clockWindow.Show();
            _clockWindow.Activate();
        }

        Settings.WidgetEnabled = true;
        Settings.WidgetType = "Clock";
        Settings.Save();
        UpdateWidgetMenuItems();
    }

    public void HideClockWidget()
    {
        if (_clockWindow != null)
        {
            _clockWindow.Hide();
            Settings.WidgetEnabled = false;
            Settings.Save();
            UpdateWidgetMenuItems();
        }
    }

    public void ToggleClockWidget()
    {
        if (_clockWindow != null && _clockWindow.IsVisible)
            HideClockWidget();
        else
            ShowClockWidget();
    }

    public void ShowSettings()
    {
        ShowMainWindow();
        _mainWindow?.NavigateTo("settings");
        UpdateFeatureMenuItems();
        SetupAzkarTimer();
    }

    public void ShowCalendar()
    {
        ShowMainWindow();
        _mainWindow?.NavigateTo("calendar");
    }

    public void ShowQuranLog()
    {
        ShowMainWindow();
        _mainWindow?.NavigateTo("quran");
    }

    public void ShowTasbih()
    {
        ShowMainWindow();
        _mainWindow?.NavigateTo("tasbih");
    }

    public void ExitApp()
    {
        _trayIcon?.Dispose();
        Shutdown();
    }

    private void CreateTrayIcon()
    {
        _trayIcon = new System.Windows.Forms.NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Application,
            Text = "Prayer Times",
            Visible = true
        };

        var menu = new System.Windows.Forms.ContextMenuStrip();

        _showWidgetItem = new System.Windows.Forms.ToolStripMenuItem("Show Widget");
        _showWidgetItem.Click += (_, _) =>
        {
            if (Settings.WidgetType == "Clock")
                ToggleClockWidget();
            else
                ToggleWidget();
        };
        menu.Items.Add(_showWidgetItem);

        // Widget Type selector
        _widgetTypeItem = new System.Windows.Forms.ToolStripMenuItem("Widget Type");
        var prayerWidgetItem = new System.Windows.Forms.ToolStripMenuItem("Prayer Times")
        {
            CheckOnClick = true,
            Checked = Settings.WidgetType == "Prayer"
        };
        var clockWidgetItem = new System.Windows.Forms.ToolStripMenuItem("Desktop Clock")
        {
            CheckOnClick = true,
            Checked = Settings.WidgetType == "Clock"
        };
        prayerWidgetItem.Click += (_, _) =>
        {
            Settings.WidgetType = "Prayer";
            Settings.Save();
            if (_clockWindow != null && _clockWindow.IsVisible) HideClockWidget();
            if (Settings.WidgetEnabled && _widgetWindow == null) ShowWidget();
            UpdateWidgetMenuItems();
        };
        clockWidgetItem.Click += (_, _) =>
        {
            Settings.WidgetType = "Clock";
            Settings.Save();
            if (_widgetWindow != null && _widgetWindow.IsVisible) HideWidget();
            if (Settings.WidgetEnabled && _clockWindow == null) ShowClockWidget();
            UpdateWidgetMenuItems();
        };
        _widgetTypeItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { prayerWidgetItem, clockWidgetItem });
        menu.Items.Add(_widgetTypeItem);

        // Prayer Widget Mode (only relevant for Prayer widget)
        _widgetModeItem = new System.Windows.Forms.ToolStripMenuItem("Prayer Widget Mode");
        var minItem = new System.Windows.Forms.ToolStripMenuItem("Minimal");
        var compItem = new System.Windows.Forms.ToolStripMenuItem("Compact");
        var fullItem = new System.Windows.Forms.ToolStripMenuItem("Full");
        minItem.Click += (_, _) => SetWidgetMode("Minimal");
        compItem.Click += (_, _) => SetWidgetMode("Compact");
        fullItem.Click += (_, _) => SetWidgetMode("Full");
        _widgetModeItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { minItem, compItem, fullItem });
        menu.Items.Add(_widgetModeItem);

        // Clock Widget Style
        _clockStyleItem = new System.Windows.Forms.ToolStripMenuItem("Clock Style");
        var digitalItem = new System.Windows.Forms.ToolStripMenuItem("Digital");
        var analogItem = new System.Windows.Forms.ToolStripMenuItem("Analog");
        var minimalItem = new System.Windows.Forms.ToolStripMenuItem("Minimal");
        digitalItem.Click += (_, _) => SetClockStyle("Digital");
        analogItem.Click += (_, _) => SetClockStyle("Analog");
        minimalItem.Click += (_, _) => SetClockStyle("Minimal");
        _clockStyleItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { digitalItem, analogItem, minimalItem });
        menu.Items.Add(_clockStyleItem);

        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());

        _showWindowItem = new System.Windows.Forms.ToolStripMenuItem("Show Window");
        _showWindowItem.Click += (_, _) => ShowMainWindow();
        menu.Items.Add(_showWindowItem);

        var rescheduleItem = new System.Windows.Forms.ToolStripMenuItem("Reschedule Alarms");
        rescheduleItem.Click += (_, _) => AlarmService.Reschedule();
        menu.Items.Add(rescheduleItem);

        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());

        _calendarItem = new System.Windows.Forms.ToolStripMenuItem("Calendar");
        _calendarItem.Click += (_, _) => ShowCalendar();
        menu.Items.Add(_calendarItem);

        _quranLogItem = new System.Windows.Forms.ToolStripMenuItem("Quran Log");
        _quranLogItem.Click += (_, _) => ShowQuranLog();
        menu.Items.Add(_quranLogItem);

        _azkarItem = new System.Windows.Forms.ToolStripMenuItem("Azkar");
        _azkarItem.Click += (_, _) => ToggleAzkar();
        menu.Items.Add(_azkarItem);

        var tasbihItem = new System.Windows.Forms.ToolStripMenuItem("Tasbih Counter");
        tasbihItem.Click += (_, _) => ShowTasbih();
        menu.Items.Add(tasbihItem);

        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());

        var settingsItem = new System.Windows.Forms.ToolStripMenuItem("Settings");
        settingsItem.Click += (_, _) => ShowSettings();
        menu.Items.Add(settingsItem);

        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitApp());

        _trayIcon.ContextMenuStrip = menu;
        _trayIcon.MouseClick += (_, e) => { if (e.Button == System.Windows.Forms.MouseButtons.Left) ShowMainWindow(); };

        UpdateWidgetMenuItems();
        UpdateFeatureMenuItems();
    }

    private void UpdateWidgetMenuItems()
    {
        if (_showWidgetItem == null) return;

        if (Settings.WidgetType == "Clock")
        {
            var visible = _clockWindow != null && _clockWindow.IsVisible;
            _showWidgetItem.Text = visible ? "Hide Clock" : "Show Clock";
        }
        else
        {
            var visible = _widgetWindow != null && _widgetWindow.IsVisible;
            _showWidgetItem.Text = visible ? "Hide Widget" : "Show Widget";
        }

        // Update checkmarks on widget type submenu
        if (_widgetTypeItem != null)
        {
            foreach (System.Windows.Forms.ToolStripItem item in _widgetTypeItem.DropDownItems)
            {
                if (item is System.Windows.Forms.ToolStripMenuItem mi)
                {
                    mi.Checked = (mi.Text == "Prayer Times" && Settings.WidgetType == "Prayer") ||
                                 (mi.Text == "Desktop Clock" && Settings.WidgetType == "Clock");
                }
            }
        }

        // Update checkmarks on clock style submenu
        if (_clockStyleItem != null)
        {
            foreach (System.Windows.Forms.ToolStripItem item in _clockStyleItem.DropDownItems)
            {
                if (item is System.Windows.Forms.ToolStripMenuItem mi)
                {
                    mi.Checked = mi.Text == Settings.ClockStyle;
                }
            }
        }
    }

    private void UpdateFeatureMenuItems()
    {
        if (_calendarItem != null)
            _calendarItem.Visible = Settings.ShowCalendar;
        if (_quranLogItem != null)
            _quranLogItem.Visible = Settings.ShowQuranLog;
        if (_azkarItem != null)
        {
            _azkarItem.Visible = Settings.ShowAzkar;
            _azkarItem.Text = _azkarTimer?.Enabled == true ? "Disable Azkar" : "Enable Azkar";
        }
    }

    public void SetupAzkarTimer()
    {
        _azkarTimer?.Stop();
        _azkarTimer?.Dispose();
        _azkarTimer = null;

        if (!Settings.ShowAzkar) return;

        var intervalMs = Settings.AzkarInterval * 60 * 1000;
        _azkarTimer = new System.Timers.Timer(intervalMs)
        {
            AutoReset = true
        };
        _azkarTimer.Elapsed += (_, _) =>
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                var popup = new AzkarPopup();
                popup.Show();
            });
        };
        _azkarTimer.Start();
    }

    public void ToggleAzkar()
    {
        if (_azkarTimer?.Enabled == true)
        {
            _azkarTimer.Stop();
            Settings.ShowAzkar = false;
        }
        else
        {
            Settings.ShowAzkar = true;
            SetupAzkarTimer();
        }
        Settings.Save();
        UpdateFeatureMenuItems();
    }

    private void SetWidgetMode(string mode)
    {
        if (_widgetWindow != null)
        {
            if (Enum.TryParse<WidgetMode>(mode, out var wm))
                _widgetWindow.Mode = wm;
        }
        else
        {
            Settings.WidgetMode = mode;
            Settings.Save();
        }
    }

    private void SetClockStyle(string style)
    {
        if (_clockWindow != null)
        {
            if (Enum.TryParse<ClockStyle>(style, out var cs))
                _clockWindow.ClockStyle = cs;
        }
        else
        {
            Settings.ClockStyle = style;
            Settings.Save();
        }
    }

    public void SetupDailyAyah()
    {
        _dailyAyahTimer?.Stop();
        _dailyAyahTimer?.Dispose();
        _dailyAyahTimer = null;

        if (!Settings.ShowDailyAyah) return;

        // Check if we already showed today
        var today = DateTime.Now.ToString("yyyy-MM-dd");
        if (_lastAyahDate == today) return;

        // Show after a short delay on startup
        _dailyAyahTimer = new System.Timers.Timer(10_000) { AutoReset = false };
        _dailyAyahTimer.Elapsed += (_, _) =>
        {
            _lastAyahDate = today;
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                var popup = new Views.DailyAyahPopup();
                popup.Show();
            });
        };
        _dailyAyahTimer.Start();
    }

    private void SetupDailyPrefetch()
    {
        var lastPrefetch = DateOnly.MinValue;

        _dailyPrefetchTimer = new System.Timers.Timer(60_000);
        _dailyPrefetchTimer.Elapsed += async (_, _) =>
        {
            var now = DateTime.Now;
            if (now.Hour == 1 && now.Minute < 2)
            {
                var today = DateOnly.FromDateTime(now);
                if (lastPrefetch != today)
                {
                    lastPrefetch = today;
                    var tomorrow = today.AddDays(1);
                    if (CacheService.Load(tomorrow) == null)
                    {
                        var json = await FetchService.FetchRawJsonAsync(Settings.Latitude, Settings.Longitude);
                        if (json != null)
                            CacheService.Save(tomorrow, json);
                    }
                }
            }
        };
        _dailyPrefetchTimer.Start();
    }
}
