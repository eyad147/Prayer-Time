using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using PrayerApp.Models;

namespace PrayerApp.Views;

public partial class DailyAyahPopup : Window
{
    private readonly DispatcherTimer _dismissTimer;

    public DailyAyahPopup()
    {
        InitializeComponent();

        var ayah = DailyAyahData.GetDailyAyah();
        AyahArabicText.Text = ayah.Text;
        AyahMeaningText.Text = ayah.Meaning;
        AyahRefText.Text = $"Surah {ayah.Surah}:{ayah.Ayah} — {ayah.SurahName}";

        const int dismissSeconds = 30;
        TimerText.Text = $"Auto-dismiss in {dismissSeconds}s";

        _dismissTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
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
        var wa = SystemParameters.WorkArea;
        Left = wa.Right - Width - 20;
        Top = wa.Top + 20;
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
