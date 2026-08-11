using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using PrayerApp.Models;

namespace PrayerApp.Views;

public partial class AzkarPopup : Window
{
    private readonly DispatcherTimer _dismissTimer;
    private readonly AzkarItem _azkar;
    private int _count;

    public AzkarPopup()
    {
        InitializeComponent();

        _azkar = AzkarData.GetRandomFromAnyCategory();
        ArabicText.Text = _azkar.Arabic;
        TransliterationText.Text = _azkar.Transliteration;
        CategoryText.Text = $"✦ {_azkar.Category} ✦";
        _count = 0;
        UpdateCounter();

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

    private void UpdateCounter()
    {
        var target = _azkar.RecommendedCount;
        CounterText.Text = $"{_count} / {target}";
        RecommendedText.Text = _count >= target ? "✓ Completed" : "Tap to count";
    }

    private void OnCounterTap(object sender, MouseButtonEventArgs e)
    {
        _count++;
        if (_count > _azkar.RecommendedCount)
            _count = 0;
        UpdateCounter();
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
