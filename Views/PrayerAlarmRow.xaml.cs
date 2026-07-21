using System.Windows.Controls;

namespace PrayerApp.Views;

public partial class PrayerAlarmRow : System.Windows.Controls.UserControl
{
    public string PrayerName
    {
        get => NameText.Text;
        set => NameText.Text = value;
    }

    public bool AlarmEnabled
    {
        get => EnabledCheck.IsChecked == true;
        set => EnabledCheck.IsChecked = value;
    }

    public int OffsetMinutes
    {
        get => OffsetCombo.SelectedIndex switch
        {
            0 => 0, 1 => 5, 2 => 10, 3 => 15, 4 => 20, 5 => 30, _ => 0
        };
        set => OffsetCombo.SelectedIndex = value switch
        {
            0 => 0, 5 => 1, 10 => 2, 15 => 3, 20 => 4, 30 => 5, _ => 0
        };
    }

    public PrayerAlarmRow()
    {
        InitializeComponent();
    }
}
