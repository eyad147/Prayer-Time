using System.Media;
using System.Windows;
using PrayerApp.Models;
using PrayerApp.Views;

namespace PrayerApp.Services;

public class AlarmService
{
    private readonly object _lock = new();
    private readonly System.Timers.Timer _ticker;
    private readonly List<PendingAlarm> _pending = [];
    private readonly HashSet<string> _firedToday = [];
    private PrayerTimings? _currentTimings;

    private static readonly string[] PrayerNames = ["Fajr", "Dhuhr", "Asr", "Maghrib", "Isha"];
    private static readonly int[] FajrWakeIntervals = [15, 10, 5];

    // How recently an alarm may have been missed and still fire (sleep/resume catch-up).
    private static readonly TimeSpan CatchUpWindow = TimeSpan.FromMinutes(30);

    // Sound overlap guards
    private readonly object _soundGate = new();
    private bool _soundActive;
    private bool _soundQueued;

    private System.Windows.Media.MediaPlayer? _adhanPlayer;
    private System.Windows.Threading.DispatcherTimer? _fadeTimer;
    private double _fadeTarget;
    private static readonly TimeSpan FadeDuration = TimeSpan.FromSeconds(3);

    private sealed class PendingAlarm
    {
        public required string Key { get; init; }
        public required string DisplayName { get; init; }
        public required DateTime Due { get; init; }
        public bool Handled;
    }

    public AlarmService()
    {
        _ticker = new System.Timers.Timer(1000) { AutoReset = true };
        _ticker.Elapsed += (_, _) => OnTick();
        _ticker.Start();
    }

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
        lock (_lock)
        {
            _currentTimings = timings;
            _pending.Clear();
            if (App.Settings.AlarmEnabled)
                EnsureUpcomingLocked();
        }
    }

    public void Snooze(string prayerName, int minutes)
    {
        lock (_lock)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            _pending.Add(new PendingAlarm
            {
                Key = $"snooze:{prayerName}:{Guid.NewGuid():N}:{today.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)}",
                DisplayName = prayerName,
                Due = DateTime.Now.AddMinutes(minutes)
            });
        }
    }

    public void ClearAlarms()
    {
        lock (_lock)
        {
            _pending.Clear();
        }
    }

    public void Shutdown()
    {
        _ticker.Stop();
        _ticker.Dispose();
        lock (_lock)
        {
            _pending.Clear();
            _firedToday.Clear();
        }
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

    // ====================================================================
    // MASTER TICKER — evaluates the wall clock every second, so alarms
    // survive sleep/wake, DST, and manual clock changes.
    // ====================================================================
    private void OnTick()
    {
        if (!System.Threading.Monitor.TryEnter(_lock)) return;

        List<PendingAlarm> toFire;
        try
        {
            EnsureUpcomingLocked();

            var now = DateTime.Now;
            toFire = [];
            foreach (var p in _pending)
            {
                if (p.Handled || p.Due > now) continue;
                p.Handled = true;
                if (_firedToday.Contains(p.Key)) continue;
                _firedToday.Add(p.Key);
                // Catch-up: fire alarms missed only recently (e.g. machine woke from
                // sleep). Far-past alarms (late app start, clock change) are skipped.
                if (now - p.Due <= CatchUpWindow)
                    toFire.Add(p);
            }
        }
        finally
        {
            System.Threading.Monitor.Exit(_lock);
        }

        foreach (var p in toFire)
            FireAlarm(p.DisplayName);
    }

    /// Keeps today's and tomorrow's prayer alarms scheduled. Runs on every
    /// tick, so due times are always derived from the current wall clock.
    private void EnsureUpcomingLocked()
    {
        if (_currentTimings == null) return;

        var today = DateOnly.FromDateTime(DateTime.Today);

        // Forget handled entries from earlier days
        _pending.RemoveAll(p => p.Handled && (GetKeyDate(p.Key) ?? today) < today);
        foreach (var key in _firedToday.Where(k => (GetKeyDate(k) ?? today) < today).ToList())
            _firedToday.Remove(key);

        for (var offset = 0; offset <= 1; offset++)
        {
            var day = today.AddDays(offset);

            foreach (var name in PrayerNames)
            {
                if (!IsPrayerAlarmEnabled(name)) continue;
                if (!_currentTimings.Timings.TryGetValue(name, out var prayerTime)) continue;
                if (prayerTime >= System.TimeSpan.FromHours(24)) continue;

                // baseTime.AddMinutes() rolls over midnight automatically, so
                // late prayers with offsets that cross midnight stay correct.
                var baseTime = day.ToDateTime(System.TimeOnly.FromTimeSpan(prayerTime));
                AddPendingIfAbsent($"{name}:{day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)}", name, baseTime.AddMinutes(GetPrayerOffset(name)));

                // Fajr wake-up sequence: extra alarms shortly before Fajr
                if (name == "Fajr" && App.Settings.FajrWakeUpMode && GetPrayerOffset(name) == 0)
                {
                    foreach (var mins in FajrWakeIntervals)
                    {
                        AddPendingIfAbsent(
                            $"Fajr_wake_{mins}:{day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)}",
                            $"Fajr ({mins}min early)",
                            baseTime.AddMinutes(-mins));
                    }
                }
            }
        }
    }

    private void AddPendingIfAbsent(string key, string displayName, DateTime due)
    {
        foreach (var p in _pending)
            if (p.Key == key) return;
        _pending.Add(new PendingAlarm { Key = key, DisplayName = displayName, Due = due });
    }

    private static DateOnly? GetKeyDate(string key)
    {
        if (key.Length < 10) return null;
        var last10 = key.Substring(key.Length - 10);
        return DateOnly.TryParseExact(last10, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var d) ? d : null;
    }

    private void FireAlarm(string displayName)
    {
        try
        {
            var app = System.Windows.Application.Current;
            app?.Dispatcher.Invoke(() =>
            {
                var popup = new AlarmPopup(displayName);
                popup.Show();
                popup.Activate();
                PlayAdhan();
            });
        }
        catch (Exception ex)
        {
            Logger.Log(ex, "Failed to show alarm popup");
        }
    }

    // ====================================================================
    // ADHAN PLAYBACK — MediaPlayer (volume + mp3), only one sound plays at
    // a time; concurrent alarms queue instead of overlapping.
    // ====================================================================
    private void PlayAdhan()
    {
        lock (_soundGate)
        {
            if (_soundActive)
            {
                _soundQueued = true;
                return;
            }
            _soundActive = true;
        }
        StartPlayback();
    }

    private void StartPlayback()
    {
        var soundSetting = App.Settings.AlarmSound;
        string? path = null;

        if (soundSetting == "built-in")
        {
            var builtIn = System.IO.Path.Combine(
                System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location)
                ?? ".", "Sounds", "adhan_default.wav");
            if (System.IO.File.Exists(builtIn))
                path = builtIn;
        }
        else if (soundSetting != "system" && System.IO.File.Exists(soundSetting))
        {
            path = soundSetting;
        }

        if (soundSetting == "system" || path == null)
        {
            SystemSounds.Asterisk.Play();
            FinishPlayback();
            return;
        }

        StopPlayback();
        _adhanPlayer = new System.Windows.Media.MediaPlayer();
        _adhanPlayer.MediaEnded += (_, _) => FinishPlayback();
        _adhanPlayer.MediaFailed += (_, _) =>
        {
            SystemSounds.Asterisk.Play();
            FinishPlayback();
        };
        _adhanPlayer.Open(new Uri(path));
        _adhanPlayer.Volume = 0;
        _adhanPlayer.Play();

        var volume = Math.Clamp(App.Settings.AlarmVolume / 100.0, 0.0, 1.0);
        if (App.Settings.AlarmFadeIn && volume > 0)
        {
            // Fade from silence up to the target volume over ~3 seconds
            _fadeTarget = volume;
            _fadeTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
            _fadeTimer.Tick += (_, _) =>
            {
                var player = _adhanPlayer;
                if (player == null) return;
                player.Volume = Math.Min(_fadeTarget, player.Volume + _fadeTarget / 30.0);
                if (player.Volume >= _fadeTarget - 0.001)
                    StopFade();
            };
            _fadeTimer.Start();
        }
        else
        {
            _adhanPlayer.Volume = volume;
        }
    }

    private void StopFade()
    {
        _fadeTimer?.Stop();
        _fadeTimer = null;
    }

    private void StopPlayback()
    {
        StopFade();
        _adhanPlayer?.Close();
        _adhanPlayer = null;
    }

    private void FinishPlayback()
    {
        StopPlayback();
        lock (_soundGate)
        {
            if (_soundQueued)
            {
                _soundQueued = false;
                StartPlayback();
            }
            else
            {
                _soundActive = false;
            }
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
