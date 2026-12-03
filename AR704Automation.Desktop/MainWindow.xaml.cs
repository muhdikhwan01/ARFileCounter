using System.Windows;

namespace AR704Automation.Desktop;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        StartDatePicker.SelectedDate = DateTime.Today;
        EndDatePicker.SelectedDate = DateTime.Today;
        AddLog("Application initialized.");
        AddLog("Configuration: Process AR704 | Agency 900015 | Browser Microsoft Edge.");
        AddLog("Login mode: manual.");
    }

    private async void StartButton_Click(object sender, RoutedEventArgs e)
    {
        if (StartDatePicker.SelectedDate is null || EndDatePicker.SelectedDate is null)
        {
            MessageBox.Show("Please select both start and end dates.",
                "Missing date", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var start = StartDatePicker.SelectedDate.Value.Date;
        var end = EndDatePicker.SelectedDate.Value.Date;

        if (end < start)
        {
            MessageBox.Show("End date cannot be earlier than start date.",
                "Invalid date range", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        StartButton.IsEnabled = false;
        ProgressBar.Value = 0;
        ProgressText.Text = "0%";
        StatusText.Text = "Date range validated. Browser automation will be added in the next phase.";
        AddLog($"Selected period: {start:dd/MM/yyyy} to {end:dd/MM/yyyy}.");
        AddLog($"Total dates to process: {(end - start).Days + 1}.");
        await Task.Delay(250);
        StartButton.IsEnabled = true;
    }

    private void ExitButton_Click(object sender, RoutedEventArgs e) => Close();

    private void AddLog(string message)
    {
        LogList.Items.Add($"[{DateTime.Now:HH:mm:ss}] {message}");
        LogList.ScrollIntoView(LogList.Items[^1]);
    }
}
