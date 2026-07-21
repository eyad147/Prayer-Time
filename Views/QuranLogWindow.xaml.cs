using System.Windows;
using System.Windows.Controls;
using PrayerApp.Services;

namespace PrayerApp.Views;

public partial class QuranLogWindow : Window
{
    private readonly QuranReadingTracker _tracker = new();
    private bool _ignoreTextChange;

    public QuranLogWindow()
    {
        InitializeComponent();
        _tracker.Load();
        RefreshAll();
    }

    private void RefreshAll()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var now = DateTime.Now;

        TodayPages.Text = _tracker.GetDaily(today).ToString();
        WeekPages.Text = _tracker.GetWeekly(today).ToString();
        MonthPages.Text = _tracker.GetMonthly(now.Year, now.Month).ToString();
        TotalPages.Text = _tracker.GetTotal().ToString();
        JuzCount.Text = _tracker.GetJuz().ToString();
        StreakCount.Text = _tracker.GetStreak().ToString();

        _ignoreTextChange = true;
        PageInput.Text = _tracker.GetDaily(today).ToString();
        _ignoreTextChange = false;

        RefreshHistory();
    }

    private void RefreshHistory()
    {
        var entries = _tracker.GetRecentEntries(14);
        var items = entries.Select(e => new
        {
            DateStr = e.Date == DateOnly.FromDateTime(DateTime.Today)
                ? "Today"
                : e.Date == DateOnly.FromDateTime(DateTime.Today.AddDays(-1))
                    ? "Yesterday"
                    : e.Date.ToString("ddd, d MMM"),
            e.Pages
        }).ToList();

        HistoryList.ItemsSource = items;
    }

    private void LogCurrent()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (int.TryParse(PageInput.Text, out var pages) && pages >= 0)
        {
            _tracker.LogPages(today, pages);
            RefreshAll();
        }
    }

    private void OnIncrease(object sender, RoutedEventArgs e)
    {
        if (int.TryParse(PageInput.Text, out var val))
        {
            if (val < 604)
                PageInput.Text = (val + 1).ToString();
        }
        else
        {
            PageInput.Text = "1";
        }
        LogCurrent();
    }

    private void OnDecrease(object sender, RoutedEventArgs e)
    {
        if (int.TryParse(PageInput.Text, out var val) && val > 0)
        {
            PageInput.Text = (val - 1).ToString();
            LogCurrent();
        }
    }

    private void OnPageTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_ignoreTextChange) return;
        LogCurrent();
    }

    protected override void OnClosed(EventArgs e)
    {
        _tracker.Save();
        base.OnClosed(e);
    }
}
