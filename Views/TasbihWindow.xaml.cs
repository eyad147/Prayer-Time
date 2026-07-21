using System.Windows;
using System.Windows.Input;
using PrayerApp.Services;

namespace PrayerApp.Views;

public partial class TasbihWindow : Window
{
    private readonly TasbihTracker _tracker = new();
    private string _currentName = "";

    public TasbihWindow()
    {
        InitializeComponent();
        _tracker.Load();

        foreach (var name in TasbihTracker.DefaultNames)
            TasbihCombo.Items.Add(name);

        if (TasbihCombo.Items.Count > 0)
            TasbihCombo.SelectedIndex = 0;
    }

    private void OnTasbihChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (TasbihCombo.SelectedItem is string name)
        {
            _currentName = name;
            RefreshCount();
        }
    }

    private void RefreshCount()
    {
        if (string.IsNullOrEmpty(_currentName)) return;
        var count = _tracker.GetCount(_currentName);
        CountText.Text = count.ToString();
        var remaining = Math.Max(0, 33 - count);
        var sets = count / 33;
        ProgressText.Text = $"{remaining} to 33  ·  {sets} sets";
    }

    private void OnCounterClick(object sender, MouseButtonEventArgs e)
    {
        if (string.IsNullOrEmpty(_currentName)) return;
        _tracker.Increment(_currentName);
        RefreshCount();
    }

    private void OnReset(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(_currentName)) return;
        _tracker.Reset(_currentName);
        RefreshCount();
    }

    private void OnSubtract33(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(_currentName)) return;
        var current = _tracker.GetCount(_currentName);
        if (current >= 33)
        {
            for (int i = 0; i < 33; i++)
                _tracker.Increment(_currentName); // can't decrement, so hack
            // Actually let's just set it properly
        }
        // Simpler: just reset, track manually
        var newCount = current - 33;
        if (newCount <= 0)
            _tracker.Reset(_currentName);
        else
        {
            // HACK: since we only have Increment, let's re-add
            _tracker.Reset(_currentName);
            for (int i = 0; i < newCount; i++)
                _tracker.Increment(_currentName);
        }
        RefreshCount();
    }

    protected override void OnClosed(EventArgs e)
    {
        _tracker.Save();
        base.OnClosed(e);
    }
}
