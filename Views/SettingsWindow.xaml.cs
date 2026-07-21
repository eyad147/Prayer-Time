using System.Windows;
using System.Windows.Controls;

namespace PrayerApp.Views;

public partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        InitializeComponent();
        LoadSettings();
    }

    private void LoadSettings()
    {
        var s = App.Settings;

        // General
        ThemeCombo.SelectedIndex = s.Theme switch { "Light" => 1, "Ramadan" => 2, _ => 0 };
        StartupCheck.IsChecked = s.RunAtStartup;
        MinimizedCheck.IsChecked = s.StartMinimized;

        // Location
        AutoDetectCheck.IsChecked = s.AutoDetectLocation;
        LatBox.Text = s.Latitude.ToString("F4");
        LonBox.Text = s.Longitude.ToString("F4");
        CityBox.Text = s.ManualCity ?? "";

        // Alarms
        AlarmEnableCheck.IsChecked = s.AlarmEnabled;
        SoundCombo.SelectedIndex = s.AlarmSound switch { "system" => 1, "custom" => 2, _ => 0 };

        FajrRow.AlarmEnabled = s.FajrAlarm;
        FajrRow.OffsetMinutes = s.FajrOffset;
        DhuhrRow.AlarmEnabled = s.DhuhrAlarm;
        DhuhrRow.OffsetMinutes = s.DhuhrOffset;
        AsrRow.AlarmEnabled = s.AsrAlarm;
        AsrRow.OffsetMinutes = s.AsrOffset;
        MaghribRow.AlarmEnabled = s.MaghribAlarm;
        MaghribRow.OffsetMinutes = s.MaghribOffset;
        IshaRow.AlarmEnabled = s.IshaAlarm;
        IshaRow.OffsetMinutes = s.IshaOffset;

        // Widget
        WidgetEnableCheck.IsChecked = s.WidgetEnabled;
        WidgetModeCombo.SelectedIndex = s.WidgetMode switch { "Minimal" => 0, "Full" => 2, _ => 1 };
        OpacitySlider.Value = s.WidgetOpacity * 100;
        OpacityLabel.Text = $"{(int)(s.WidgetOpacity * 100)}%";

        // Azkar
        AzkarEnableCheck.IsChecked = s.ShowAzkar;
        AzkarIntervalCombo.SelectedIndex = s.AzkarInterval switch { 15 => 0, 45 => 2, 60 => 3, _ => 1 };
        AzkarDismissCombo.SelectedIndex = s.AzkarDismissTimeout switch { 5 => 0, 10 => 1, 30 => 3, 60 => 4, _ => 2 };

        // Other
        CalendarCheck.IsChecked = s.ShowCalendar;
        QuranLogCheck.IsChecked = s.ShowQuranLog;
    }

    private void SaveSettings()
    {
        var s = App.Settings;

        // General
        var newTheme = ((ComboBoxItem)ThemeCombo.SelectedItem).Content.ToString() ?? "Dark";
        s.Theme = newTheme;
        s.RunAtStartup = StartupCheck.IsChecked == true;
        s.StartMinimized = MinimizedCheck.IsChecked == true;

        // Location
        s.AutoDetectLocation = AutoDetectCheck.IsChecked == true;
        double.TryParse(LatBox.Text, out var lat);
        double.TryParse(LonBox.Text, out var lon);
        s.Latitude = lat != 0 ? lat : 30.0444;
        s.Longitude = lon != 0 ? lon : 31.2357;
        s.ManualCity = string.IsNullOrWhiteSpace(CityBox.Text) ? null : CityBox.Text.Trim();

        // Alarms
        s.AlarmEnabled = AlarmEnableCheck.IsChecked == true;
        s.AlarmSound = ((ComboBoxItem)SoundCombo.SelectedItem).Content.ToString() ?? "built-in";

        s.FajrAlarm = FajrRow.AlarmEnabled;
        s.FajrOffset = FajrRow.OffsetMinutes;
        s.DhuhrAlarm = DhuhrRow.AlarmEnabled;
        s.DhuhrOffset = DhuhrRow.OffsetMinutes;
        s.AsrAlarm = AsrRow.AlarmEnabled;
        s.AsrOffset = AsrRow.OffsetMinutes;
        s.MaghribAlarm = MaghribRow.AlarmEnabled;
        s.MaghribOffset = MaghribRow.OffsetMinutes;
        s.IshaAlarm = IshaRow.AlarmEnabled;
        s.IshaOffset = IshaRow.OffsetMinutes;

        // Widget
        s.WidgetEnabled = WidgetEnableCheck.IsChecked == true;
        s.WidgetMode = ((ComboBoxItem)WidgetModeCombo.SelectedItem).Content.ToString() ?? "Compact";
        s.WidgetOpacity = OpacitySlider.Value / 100.0;

        // Azkar
        s.ShowAzkar = AzkarEnableCheck.IsChecked == true;
        s.AzkarInterval = AzkarIntervalCombo.SelectedIndex switch { 0 => 15, 2 => 45, 3 => 60, _ => 30 };
        s.AzkarDismissTimeout = AzkarDismissCombo.SelectedIndex switch { 0 => 5, 1 => 10, 3 => 30, 4 => 60, _ => 15 };

        // Other
        s.ShowCalendar = CalendarCheck.IsChecked == true;
        s.ShowQuranLog = QuranLogCheck.IsChecked == true;
    }

    private void OnThemeChanged(object sender, SelectionChangedEventArgs e)
    {
        var theme = ((ComboBoxItem)ThemeCombo.SelectedItem).Content.ToString() ?? "Dark";
        App.Settings.Theme = theme;
        App.ApplyTheme(theme);
        App.Settings.Save();
    }

    private void OnStartupChanged(object sender, RoutedEventArgs e)
    {
        App.Settings.RunAtStartup = StartupCheck.IsChecked == true;
        App.Settings.ApplyStartupRegistry();
    }

    private void OnOpacityChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        OpacityLabel.Text = $"{(int)e.NewValue}%";
    }

    private void OnTestSound(object sender, RoutedEventArgs e)
    {
        var sound = ((ComboBoxItem)SoundCombo.SelectedItem).Content.ToString() ?? "built-in";
        App.Settings.AlarmSound = sound;
        App.AlarmService.TestSound();
    }

    private void OnResetDefaults(object sender, RoutedEventArgs e)
    {
        var result = System.Windows.MessageBox.Show(this, "Reset all settings to defaults?", "Reset",
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes) return;

        App.Settings.Theme = "Dark";
        App.Settings.AlarmEnabled = true;
        App.Settings.AlarmSound = "built-in";
        App.Settings.AutoDetectLocation = true;
        App.Settings.Latitude = 30.0444;
        App.Settings.Longitude = 31.2357;
        App.Settings.WidgetEnabled = false;
        App.Settings.WidgetMode = "Compact";
        App.Settings.WidgetOpacity = 0.9;
        App.Settings.ShowAzkar = false;
        App.Settings.AzkarInterval = 30;
        App.Settings.AzkarDismissTimeout = 15;
        App.Settings.ShowCalendar = false;
        App.Settings.ShowQuranLog = false;
        App.Settings.RunAtStartup = false;
        App.Settings.ManualCity = null;
        App.Settings.StartMinimized = false;
        App.Settings.FajrAlarm = true;
        App.Settings.DhuhrAlarm = true;
        App.Settings.AsrAlarm = true;
        App.Settings.MaghribAlarm = true;
        App.Settings.IshaAlarm = true;
        App.Settings.FajrOffset = 0;
        App.Settings.DhuhrOffset = 0;
        App.Settings.AsrOffset = 0;
        App.Settings.MaghribOffset = 0;
        App.Settings.IshaOffset = 0;

        App.ApplyTheme("Dark");
        App.Settings.ApplyStartupRegistry();
        App.Settings.Save();
        LoadSettings();
    }

    private void OnSaveClose(object sender, RoutedEventArgs e)
    {
        SaveSettings();
        App.Settings.ApplyStartupRegistry();
        App.Settings.Save();
        Close();
    }
}
