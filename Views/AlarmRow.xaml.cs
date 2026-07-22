using System.Windows.Controls;

namespace PrayerApp.Views;

public partial class AlarmRow : System.Windows.Controls.UserControl
{
    public string Prayer { get => NameText.Text; set => NameText.Text = value; }
    public bool AlarmOn { get => EnabledCheck.IsChecked == true; set => EnabledCheck.IsChecked = value; }
    public int Offset
    {
        get => OffsetCombo.SelectedIndex switch { 1 => 5, 2 => 10, 3 => 15, 4 => 20, 5 => 30, _ => 0 };
        set => OffsetCombo.SelectedIndex = value switch { 5 => 1, 10 => 2, 15 => 3, 20 => 4, 30 => 5, _ => 0 };
    }

    public AlarmRow() => InitializeComponent();
}
