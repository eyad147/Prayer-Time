using System.Windows;
using PrayerApp.Models;

namespace PrayerApp.Views;

public partial class CalendarWindow : Window
{
    private int _currentYear;
    private int _currentMonth;

    public CalendarWindow()
    {
        InitializeComponent();
        LoadCurrentDate();
    }

    private void LoadCurrentDate()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        GregorianText.Text = today.ToString("dddd, d MMMM yyyy");

        // Try to get Hijri date from cache
        var cached = App.CacheService.Load(today);
        if (cached != null)
        {
            var timings = App.FetchService.ParseTimings(cached);
            if (timings != null)
            {
                var (y, m, d) = IslamicCalendarHelper.FromApiDate(timings.HijriDate);
                _currentYear = y;
                _currentMonth = m;
                HijriDateText.Text = $"{d} {IslamicCalendarHelper.GetMonthName(m)} {y} AH";
                HijriMonthYearText.Text = IslamicCalendarHelper.GetMonthName(m);
                RenderMonth();
                return;
            }
        }

        // Fallback
        _currentYear = 1446;
        _currentMonth = 1;
        HijriDateText.Text = "Loading...";
        HijriMonthYearText.Text = "";
    }

    private void RenderMonth()
    {
        MonthNavText.Text = $"{IslamicCalendarHelper.GetMonthName(_currentMonth)} {_currentYear} AH";

        var events = IslamicCalendarHelper.GetEventsForMonth(_currentMonth);
        var items = events.Select(e => new
        {
            e.Day,
            e.Name,
            DayName = $"Day {e.Day} of {IslamicCalendarHelper.GetMonthName(_currentMonth)}"
        }).ToList();

        if (items.Count == 0)
        {
            items.Add(new { Day = 0, Name = "No events this month", DayName = "" });
        }

        EventsList.ItemsSource = items;
    }

    private void OnPrevious(object sender, RoutedEventArgs e)
    {
        _currentMonth--;
        if (_currentMonth < 1)
        {
            _currentMonth = 12;
            _currentYear--;
        }
        RenderMonth();
    }

    private void OnNext(object sender, RoutedEventArgs e)
    {
        _currentMonth++;
        if (_currentMonth > 12)
        {
            _currentMonth = 1;
            _currentYear++;
        }
        RenderMonth();
    }
}
