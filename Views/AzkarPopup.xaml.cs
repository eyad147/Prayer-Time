using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using PrayerApp.Models;

namespace PrayerApp.Views;

public partial class AzkarPopup : Window
{
    private readonly DispatcherTimer _dismissTimer;

    public AzkarPopup()
    {
        InitializeComponent();

        var azkar = AzkarData.GetRandom();
        ArabicText.Text = azkar.Arabic;
        TransliterationText.Text = azkar.Transliteration;

        var dismissSeconds = App.Settings.AzkarDismissTimeout;
        TimerText.Text = $"Auto-dismiss in {dismissSeconds}s";

        _dismissTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        var remaining = dismissSeconds;
        _dismissTimer.Tick += (_, _) =>
        {
            remaining--;
            TimerText.Text = $"Auto-dismiss in {remaining}s";
            if (remaining <= 0)
            {
                _dismissTimer.Stop();
                Close();
            }
        };
        _dismissTimer.Start();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var workingArea = SystemParameters.WorkArea;
        Left = workingArea.Right - Width - 20;
        Top = workingArea.Bottom - Height - 20;
    }

    private void OnDragMove(object sender, MouseButtonEventArgs e)
    {
        DragMove();
    }

    private void OnDeactivated(object? sender, EventArgs e)
    {
        _dismissTimer.Stop();
        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        _dismissTimer.Stop();
        base.OnClosed(e);
    }
}
