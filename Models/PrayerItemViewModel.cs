using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PrayerApp.Models;

public class PrayerItemViewModel : INotifyPropertyChanged
{
    private bool _isNext;
    private string _countdown = "";
    private bool _isPast;

    public string Name { get; }
    public string Time { get; }
    public TimeSpan TimeOfDay { get; }

    public bool IsNext
    {
        get => _isNext;
        set { _isNext = value; OnPropertyChanged(); }
    }

    public string Countdown
    {
        get => _countdown;
        set { _countdown = value; OnPropertyChanged(); }
    }

    public bool IsPast
    {
        get => _isPast;
        set { _isPast = value; OnPropertyChanged(); OnPropertyChanged(nameof(Opacity)); }
    }

    public double Opacity => _isPast ? 0.5 : 1.0;

    public PrayerItemViewModel(string name, string time, TimeSpan timeOfDay)
    {
        Name = name;
        Time = time;
        TimeOfDay = timeOfDay;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
