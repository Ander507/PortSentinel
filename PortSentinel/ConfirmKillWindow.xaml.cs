using System.Windows;

namespace PortSentinel;

public partial class ConfirmKillWindow : Window
{
    public ConfirmKillWindow(string processName, int pid, int port)
    {
        InitializeComponent();
        MessageText.Text = $"Stop `{processName}` (PID {pid}) listening on port {port}?";
    }

    public bool Confirmed { get; private set; }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        Confirmed = false;
        DialogResult = false;
        Close();
    }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        Confirmed = true;
        DialogResult = true;
        Close();
    }
}
