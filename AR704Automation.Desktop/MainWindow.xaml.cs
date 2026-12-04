
using System.Windows;
using AR704Automation.Desktop.Services;

namespace AR704Automation.Desktop;

public partial class MainWindow : Window
{
    private readonly EdgeBrowserService _edgeBrowser = new();
    private readonly BrowserPageInspector _pageInspector = new();
    private readonly IConnectTransactionService _transactionService = new();
    private readonly IPaymentTransactionService _ipaymentTransactionService = new();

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

    private async void OpenIPaymentButton_Click(
        object sender, RoutedEventArgs e)
    {
        try
        {
            OpenIPaymentButton.IsEnabled = false;
            StatusText.Text = "Opening Microsoft Edge and iPayment...";

            AddLog("Launching Edge and navigating to iPayment.");

            await _edgeBrowser.OpenIPaymentAsync();

            StatusText.Text =
                "iPayment opened. Complete login manually in Edge.";

            AddLog("iPayment page opened. Please sign in manually.");

            OpenIPaymentButton.IsEnabled = true;
            OpenIConnectButton.IsEnabled = true;
            CloseBrowserButton.IsEnabled = true;
            InspectPagesButton.IsEnabled = true;
            TestIPaymentButton.IsEnabled = true;
        }
        catch (Exception ex)
        {
            StatusText.Text = "Could not open iPayment. Check the log.";
            AddLog($"ERROR opening iPayment: {ex.Message}");

            OpenIPaymentButton.IsEnabled = true;
        }
    }

    private async void OpenIConnectButton_Click(
        object sender, RoutedEventArgs e)
    {
        try
        {
            OpenIConnectButton.IsEnabled = false;
            StatusText.Text = "Opening iConnect in the same Edge session...";

            AddLog("Navigating to configured iConnect URL.");

            await _edgeBrowser.OpenIConnectAsync();

            StatusText.Text =
                "iConnect opened. Complete sign-in manually if prompted.";

            AddLog("iConnect page opened.");

            OpenIPaymentButton.IsEnabled = true;
            OpenIConnectButton.IsEnabled = true;
            CloseBrowserButton.IsEnabled = true;
            SearchTransactionsButton.IsEnabled = true;
        }
        catch (Exception ex)
        {
            StatusText.Text = "Could not open iConnect. Check the log.";
            AddLog($"ERROR opening iConnect: {ex.Message}");

            OpenIConnectButton.IsEnabled = true;
        }
    }

    private async void InspectPagesButton_Click(
        object sender, RoutedEventArgs e)
    {
        try
        {
            var reports = new List<string>();

            if (_edgeBrowser.IPaymentPage is { IsClosed: false } ipayment)
            {
                reports.Add(
                    await _pageInspector.InspectAsync(
                        ipayment, "iPayment"));
            }

            if (_edgeBrowser.IConnectPage is { IsClosed: false } iconnect)
            {
                reports.Add(
                    await _pageInspector.InspectAsync(
                        iconnect, "iConnect / iGFMAS"));
            }

            if (reports.Count == 0)
            {
                AddLog(
                    "No open system pages to inspect. Open both systems first.");
                return;
            }

            Clipboard.SetText(
                string.Join(
                    "\n\n==============================\n\n",
                    reports));

            AddLog(
                "Visible form controls inspected. Diagnostic copied to clipboard.");

            StatusText.Text =
                "Page inspection complete. Diagnostic copied to clipboard.";
        }
        catch (Exception ex)
        {
            AddLog($"ERROR inspecting pages: {ex.Message}");
            StatusText.Text = "Could not inspect system pages.";
        }
    }

    private async void SearchTransactionsButton_Click(
        object sender, RoutedEventArgs e)
    {
        try
        {
            if (StartDatePicker.SelectedDate == null ||
                EndDatePicker.SelectedDate == null)
            {
                MessageBox.Show(
                    "Please select both From Date and To Date.",
                    "Missing Date",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            var startDate = StartDatePicker.SelectedDate.Value.Date;
            var endDate = EndDatePicker.SelectedDate.Value.Date;

            if (startDate > endDate)
            {
                MessageBox.Show(
                    "From Date cannot be later than To Date.",
                    "Invalid Date Range",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            var processId = ProcessIdComboBox.SelectedValue?.ToString();

            if (string.IsNullOrWhiteSpace(processId))
            {
                MessageBox.Show(
                    "Please select a Process ID.",
                    "Missing Process ID",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            var iconnect = _edgeBrowser.IConnectPage;

            if (iconnect == null || iconnect.IsClosed)
            {
                MessageBox.Show(
                    "Please open iConnect before searching.",
                    "iConnect Not Available",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            SearchTransactionsButton.IsEnabled = false;

            StatusText.Text = "Preparing iConnect Transaction Listing...";

            AddLog("----------------------------------------");
            AddLog("Starting iConnect transaction search.");
            AddLog($"Process ID: {processId} | Agency ID: 900015");
            AddLog($"Date range: {startDate:dd/MM/yyyy} - {endDate:dd/MM/yyyy}");
            AddLog("Type: ALL | Direction: ALL | Status: ALL");

            await NavigateToTransactionListingAsync();

            StatusText.Text = $"Searching {processId} transactions in iConnect...";

            AddLog("Entering search criteria.");

            var result = await _transactionService.SearchTransactionsAsync(
                iconnect,
                processId,
                startDate,
                endDate);

            var totalLine = result
                .Split('\n')
                .FirstOrDefault(line =>
                    line.Contains("Total:", StringComparison.OrdinalIgnoreCase));

            AddLog("iConnect search completed.");

            if (!string.IsNullOrWhiteSpace(totalLine))
            {
                AddLog(totalLine.Trim());
            }
            else
            {
                AddLog("Could not identify the total record count.");
            }

            Clipboard.SetText(result);

            AddLog("Search result copied to clipboard.");

            StatusText.Text =
                "Search completed. Result copied to clipboard.";
        }
        catch (Exception ex)
        {
            AddLog($"ERROR searching iConnect: {ex.Message}");
            StatusText.Text = "Transaction search failed. Check the log.";

            MessageBox.Show(
                ex.Message,
                "Transaction Search Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            SearchTransactionsButton.IsEnabled =
                _edgeBrowser.IConnectPage is { IsClosed: false };
        }
    }

    private async void TestIPaymentButton_Click(
        object sender, RoutedEventArgs e)
    {
        try
        {
            if (StartDatePicker.SelectedDate == null ||
                EndDatePicker.SelectedDate == null)
            {
                MessageBox.Show(
                    "Please select both From Date and To Date.",
                    "Missing Date",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            var startDate = StartDatePicker.SelectedDate.Value.Date;
            var endDate = EndDatePicker.SelectedDate.Value.Date;

            if (startDate > endDate)
            {
                MessageBox.Show(
                    "From Date cannot be later than To Date.",
                    "Invalid Date Range",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            var processId = ProcessIdComboBox.SelectedValue?.ToString();

            if (string.IsNullOrWhiteSpace(processId))
            {
                MessageBox.Show(
                    "Please select a Process ID.",
                    "Missing Process ID",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            var ipayment = _edgeBrowser.IPaymentPage;

            if (ipayment == null || ipayment.IsClosed)
            {
                MessageBox.Show(
                    "Please open iPayment before searching.",
                    "iPayment Not Available",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            TestIPaymentButton.IsEnabled = false;

            StatusText.Text = "Searching iPayment transactions...";

            AddLog("----------------------------------------");
            AddLog("Starting iPayment transaction search.");
            AddLog($"Process ID: {processId} | Agency ID: 900015");
            AddLog(
                $"Date range: {startDate:dd/MM/yyyy} - " +
                $"{endDate:dd/MM/yyyy}");

            var results =
                await _ipaymentTransactionService.SearchDateRangeAsync(
                    ipayment,
                    processId,
                    startDate,
                    endDate);

            var outputLines = new List<string>
        {
            "iPayment Transaction Search Results",
            $"Process ID: {processId}",
            "Agency ID: 900015",
            $"Date range: {startDate:dd/MM/yyyy} - {endDate:dd/MM/yyyy}",
            ""
        };

            foreach (var result in results)
            {
                var resultLine =
                    $"iPayment | {result.Date:dd/MM/yyyy} | " +
                    $"{result.Count:N0} record(s)";

                AddLog(resultLine);
                outputLines.Add(resultLine);
            }

            AddLog("iPayment search completed.");

            Clipboard.SetText(string.Join(Environment.NewLine, outputLines));

            AddLog("iPayment results copied to clipboard.");

            StatusText.Text =
                "iPayment search completed successfully.";
        }
        catch (Exception ex)
        {
            AddLog($"ERROR searching iPayment: {ex.Message}");

            StatusText.Text =
                "iPayment search failed. Check the execution log.";

            MessageBox.Show(
                ex.Message,
                "iPayment Search Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            TestIPaymentButton.IsEnabled =
                _edgeBrowser.IPaymentPage is { IsClosed: false };
        }
    }

    private async void CloseBrowserButton_Click(
        object sender, RoutedEventArgs e)
    {
        await _edgeBrowser.DisposeAsync();

        StatusText.Text = "Browser session closed.";

        AddLog("Edge automation session closed.");

        OpenIConnectButton.IsEnabled = true;
        CloseBrowserButton.IsEnabled = false;
        InspectPagesButton.IsEnabled = false;
        SearchTransactionsButton.IsEnabled = false;
        OpenIPaymentButton.IsEnabled = true;
        TestIPaymentButton.IsEnabled = false;
    }

    private async Task NavigateToTransactionListingAsync()
    {
        var iconnect = _edgeBrowser.IConnectPage;

        if (iconnect == null || iconnect.IsClosed)
        {
            throw new InvalidOperationException(
                "iConnect page is not available.");
        }

        var menuFrame = iconnect.Frame("menu");

        if (menuFrame == null)
        {
            throw new InvalidOperationException(
                "iConnect menu frame not found.");
        }

        var transactionListingLink =
            menuFrame.GetByText(
                "Transaction Listing",
                new Microsoft.Playwright.FrameGetByTextOptions
                {
                    Exact = true
                });

        if (await transactionListingLink.CountAsync() == 0)
        {
            throw new InvalidOperationException(
                "Transaction Listing menu was not found.");
        }

        await transactionListingLink.ClickAsync();

        var mainFrame = iconnect.Frame("main");

        if (mainFrame == null)
        {
            throw new InvalidOperationException(
                "iConnect main content frame not found.");
        }

        await mainFrame.Locator(
            "input[name='iAgencyID']").WaitForAsync(
                new Microsoft.Playwright.LocatorWaitForOptions
                {
                    Timeout = 15000
                });

        AddLog("Transaction Listing page is ready.");
    }

    private void AddLog(string message)
    {
        LogList.Items.Add(
            $"[{DateTime.Now:HH:mm:ss}] {message}");

        if (LogList.Items.Count > 0)
        {
            LogList.ScrollIntoView(LogList.Items[^1]);
        }
    }

    protected override async void OnClosed(EventArgs e)
    {
        await _edgeBrowser.DisposeAsync();
        base.OnClosed(e);
    }
}
