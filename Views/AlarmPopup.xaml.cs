using System.Windows;
using System.Windows.Input;

namespace PrayerApp.Views;

public partial class AlarmPopup : Window
{
    private readonly string _prayerName;

    public AlarmPopup(string prayerName)
    {
        InitializeComponent();
        _prayerName = prayerName;
        PrayerNameText.Text = prayerName;
        TimeText.Text = DateTime.Now.ToString("hh:mm tt", System.Globalization.CultureInfo.InvariantCulture);
        DateText.Text = DateTime.Now.ToString("dddd, d MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
    }

    private void OnDragMove(object sender, MouseButtonEventArgs e)
    {
        DragMove();
    }

    private void OnDismiss(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void Snooze(int minutes)
    {
        App.AlarmService.Snooze(_prayerName, minutes);
        Close();
    }

    private void OnSnooze(object sender, RoutedEventArgs e) => Snooze(5);

    private void OnSnooze1(object sender, RoutedEventArgs e) => Snooze(1);
    private void OnSnooze5(object sender, RoutedEventArgs e) => Snooze(5);
    private void OnSnooze10(object sender, RoutedEventArgs e) => Snooze(10);
    private void OnSnooze15(object sender, RoutedEventArgs e) => Snooze(15);
    private void OnSnooze30(object sender, RoutedEventArgs e) => Snooze(30);
}
