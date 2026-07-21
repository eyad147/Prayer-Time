using System.Media;
using System.Windows;
using PrayerApp.Models;
using PrayerApp.Views;

namespace PrayerApp.Services;

public class AlarmService
{
    private readonly Dictionary<string, System.Timers.Timer> _alarmTimers = [];
    private PrayerTimings? _currentTimings;

    private static readonly string[] PrayerNames = ["Fajr", "Dhuhr", "Asr", "Maghrib", "Isha"];

    public bool TryScheduleFromCache()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var cached = App.CacheService.Load(today);
        if (cached == null) return false;

        var timings = App.FetchService.ParseTimings(cached);
        if (timings == null) return false;

        ScheduleAlarms(timings);
        return true;
    }

    public void ScheduleAlarms(PrayerTimings timings)
    {
        ClearAlarms();
        _currentTimings = timings;

        if (!App.Settings.AlarmEnabled) return;

        var now = DateTime.Now.TimeOfDay;

        foreach (var name in PrayerNames)
        {
            if (!IsPrayerAlarmEnabled(name)) continue;
            if (!timings.Timings.TryGetValue(name, out var prayerTime)) continue;

            var offset = GetPrayerOffset(name);
            var alarmTime = prayerTime.Add(TimeSpan.FromMinutes(offset));
            var dueTime = alarmTime > now ? alarmTime - now : alarmTime.Add(TimeSpan.FromHours(24)) - now;

            var timer = new System.Timers.Timer(dueTime.TotalMilliseconds)
            {
                AutoReset = false
            };
            timer.Elapsed += (_, _) => FireAlarm(name);
            timer.Start();
            _alarmTimers[name] = timer;
        }
    }

    public void Snooze(string prayerName, int minutes)
    {
        var timer = new System.Timers.Timer(TimeSpan.FromMinutes(minutes).TotalMilliseconds)
        {
            AutoReset = false
        };
        timer.Elapsed += (_, _) => FireAlarm(prayerName);
        timer.Start();
        _alarmTimers[$"{prayerName}_snooze"] = timer;
    }

    public void ClearAlarms()
    {
        foreach (var timer in _alarmTimers.Values)
        {
            timer.Stop();
            timer.Dispose();
        }
        _alarmTimers.Clear();
    }

    public void Reschedule()
    {
        if (_currentTimings != null)
            ScheduleAlarms(_currentTimings);
    }

    public void TestSound()
    {
        PlayAdhan();
    }

    private void FireAlarm(string prayerName)
    {
        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            var popup = new AlarmPopup(prayerName);
            popup.Show();
            PlayAdhan();
        });
    }

    private void PlayAdhan()
    {
        try
        {
            var soundSetting = App.Settings.AlarmSound;

            if (soundSetting == "system")
            {
                SystemSounds.Asterisk.Play();
                return;
            }

            string? wavPath = null;

            if (soundSetting == "built-in")
            {
                var builtIn = System.IO.Path.Combine(
                    System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location)
                    ?? ".", "Sounds", "adhan_default.wav");
                if (System.IO.File.Exists(builtIn))
                    wavPath = builtIn;
            }
            else if (System.IO.File.Exists(soundSetting))
            {
                wavPath = soundSetting;
            }

            if (wavPath != null)
            {
                using var player = new SoundPlayer(wavPath);
                player.Play();
            }
            else
            {
                SystemSounds.Asterisk.Play();
            }
        }
        catch
        {
            SystemSounds.Asterisk.Play();
        }
    }

    private static bool IsPrayerAlarmEnabled(string name)
    {
        return name switch
        {
            "Fajr" => App.Settings.FajrAlarm,
            "Dhuhr" => App.Settings.DhuhrAlarm,
            "Asr" => App.Settings.AsrAlarm,
            "Maghrib" => App.Settings.MaghribAlarm,
            "Isha" => App.Settings.IshaAlarm,
            _ => false
        };
    }

    private static int GetPrayerOffset(string name)
    {
        return name switch
        {
            "Fajr" => App.Settings.FajrOffset,
            "Dhuhr" => App.Settings.DhuhrOffset,
            "Asr" => App.Settings.AsrOffset,
            "Maghrib" => App.Settings.MaghribOffset,
            "Isha" => App.Settings.IshaOffset,
            _ => 0
        };
    }
}
