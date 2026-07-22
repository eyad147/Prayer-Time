using System.Net.Http;
using System.Windows;
using PrayerApp.Services;
using PrayerApp.Views;

namespace PrayerApp;

public partial class App : System.Windows.Application
{
    public static SettingsService Settings { get; } = new();
    public static HttpClient HttpClient { get; } = new();
    public static FetchService FetchService { get; private set; } = null!;
    public static LocationService LocationService { get; private set; } = null!;
    public static CacheService CacheService { get; } = new();
    public static AlarmService AlarmService { get; private set; } = null!;
    public static App Instance { get; private set; } = null!;

    private System.Windows.Forms.NotifyIcon? _trayIcon;
    private System.Timers.Timer? _dailyPrefetchTimer;
    private MainWindow? _mainWindow;
    internal WidgetWindow? _widgetWindow;

    private System.Windows.Forms.ToolStripMenuItem? _showWindowItem;
    private System.Windows.Forms.ToolStripMenuItem? _showWidgetItem;
    private System.Windows.Forms.ToolStripMenuItem? _widgetModeItem;
    private System.Windows.Forms.ToolStripMenuItem? _calendarItem;
    private System.Windows.Forms.ToolStripMenuItem? _quranLogItem;
    private System.Windows.Forms.ToolStripMenuItem? _azkarItem;
    private System.Timers.Timer? _azkarTimer;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Instance = this;

        Settings.Load();
        FetchService = new FetchService(HttpClient);
        LocationService = new LocationService(HttpClient);
        AlarmService = new AlarmService();

        ApplyTheme(Settings.Theme);
        CreateTrayIcon();
        SetupDailyPrefetch();

        // Apply startup registry setting
        Settings.ApplyStartupRegistry();

        // Schedule alarms from cached timings if available
        AlarmService.TryScheduleFromCache();

        if (!Settings.StartMinimized)
            ShowMainWindow();

        if (Settings.WidgetEnabled)
            ShowWidget();

        SetupAzkarTimer();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _dailyPrefetchTimer?.Stop();
        _dailyPrefetchTimer?.Dispose();
        _azkarTimer?.Stop();
        _azkarTimer?.Dispose();
        _trayIcon?.Dispose();
        _widgetWindow?.Close();
        AlarmService.ClearAlarms();
        Settings.Save();
        base.OnExit(e);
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

        app.Resources.MergedDictionaries.Clear();
        app.Resources.MergedDictionaries.Add(dict);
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

    public void ShowSettings()
    {
        var win = new SettingsWindow();
        win.ShowDialog();
        UpdateFeatureMenuItems();
        if (Settings.WidgetEnabled && _widgetWindow == null)
            ShowWidget();
        else if (!Settings.WidgetEnabled && _widgetWindow != null)
            HideWidget();
        SetupAzkarTimer();
    }

    public void ShowCalendar()
    {
        var win = new CalendarWindow();
        win.Show();
    }

    public void ShowQuranLog()
    {
        var win = new QuranLogWindow();
        win.Show();
    }

    public void ShowTasbih()
    {
        var win = new TasbihWindow();
        win.Show();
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
        _showWidgetItem.Click += (_, _) => ToggleWidget();
        menu.Items.Add(_showWidgetItem);

        _widgetModeItem = new System.Windows.Forms.ToolStripMenuItem("Widget Mode");
        var minItem = new System.Windows.Forms.ToolStripMenuItem("Minimal");
        var compItem = new System.Windows.Forms.ToolStripMenuItem("Compact");
        var fullItem = new System.Windows.Forms.ToolStripMenuItem("Full");
        minItem.Click += (_, _) => SetWidgetMode("Minimal");
        compItem.Click += (_, _) => SetWidgetMode("Compact");
        fullItem.Click += (_, _) => SetWidgetMode("Full");
        _widgetModeItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { minItem, compItem, fullItem });
        menu.Items.Add(_widgetModeItem);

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
        _trayIcon.DoubleClick += (_, _) => ShowMainWindow();

        UpdateWidgetMenuItems();
        UpdateFeatureMenuItems();
    }

    private void UpdateWidgetMenuItems()
    {
        if (_showWidgetItem == null) return;
        var visible = _widgetWindow != null && _widgetWindow.IsVisible;
        _showWidgetItem.Text = visible ? "Hide Widget" : "Show Widget";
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
