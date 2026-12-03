using System.Windows;
using AR704Automation.Desktop.Services;

namespace AR704Automation.Desktop;

public partial class MainWindow : Window
{
    private readonly EdgeBrowserService _edgeBrowser = new();

    public MainWindow()
    {
        InitializeComponent();
        StartDatePicker.SelectedDate = DateTime.Today;
        EndDatePicker.SelectedDate = DateTime.Today;
        AddLog("Application initialized.");
        AddLog("Process AR704 | Agency ID 900015.");
        AddLog("Browser: Microsoft Edge | Login: manual.");
        AddLog($"iConnect URL: {EdgeBrowserService.IConnectUrl}");
    }

    private async void OpenIPaymentButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            OpenIPaymentButton.IsEnabled = false;
            StatusText.Text = "Opening Microsoft Edge and iPayment...";
            AddLog("Launching Edge and navigating to iPayment.");
            await _edgeBrowser.OpenIPaymentAsync();
            StatusText.Text = "iPayment opened. Complete login manually in Edge.";
            AddLog("iPayment page opened. Please sign in manually.");
            OpenIConnectButton.IsEnabled = true;
            CloseBrowserButton.IsEnabled = true;
        }
        catch (Exception ex)
        {
            StatusText.Text = "Could not open iPayment. Check the log.";
            AddLog($"ERROR opening iPayment: {ex.Message}");
            OpenIPaymentButton.IsEnabled = true;
        }
    }

    private async void OpenIConnectButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            OpenIConnectButton.IsEnabled = false;
            StatusText.Text = "Opening iConnect in the same Edge session...";
            AddLog("Navigating to configured iConnect URL.");
            await _edgeBrowser.OpenIConnectAsync();
            StatusText.Text = "iConnect opened. Complete sign-in manually if prompted.";
            AddLog("iConnect page opened.");
            OpenIConnectButton.IsEnabled = true;
            CloseBrowserButton.IsEnabled = true;
        }
        catch (Exception ex)
        {
            StatusText.Text = "Could not open iConnect. Check the log.";
            AddLog($"ERROR opening iConnect: {ex.Message}");
            OpenIConnectButton.IsEnabled = true;
        }
    }

    private async void CloseBrowserButton_Click(object sender, RoutedEventArgs e)
    {
        await _edgeBrowser.DisposeAsync();
        StatusText.Text = "Browser session closed.";
        AddLog("Edge automation session closed.");
        OpenIConnectButton.IsEnabled = false;
        CloseBrowserButton.IsEnabled = false;
        OpenIPaymentButton.IsEnabled = true;
    }

    private void AddLog(string message)
    {
        LogList.Items.Add($"[{DateTime.Now:HH:mm:ss}] {message}");
        if (LogList.Items.Count > 0) LogList.ScrollIntoView(LogList.Items[^1]);
    }

    protected override async void OnClosed(EventArgs e)
    {
        await _edgeBrowser.DisposeAsync();
        base.OnClosed(e);
    }
}
