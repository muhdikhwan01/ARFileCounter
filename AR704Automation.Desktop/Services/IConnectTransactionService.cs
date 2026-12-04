using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace AR704Automation.Desktop.Services;

public sealed class IConnectTransactionService
{
    private const string AgencyId = "900015";

    public async Task<string> SearchTransactionsAsync(
        IPage page,
        string processId,
        DateTime startDate,
        DateTime endDate)
    {
        if (page.IsClosed)
        {
            throw new InvalidOperationException(
                "iConnect browser page is closed.");
        }

        if (string.IsNullOrWhiteSpace(processId))
        {
            throw new ArgumentException(
                "Process ID is required.", nameof(processId));
        }

        if (startDate.Date > endDate.Date)
        {
            throw new ArgumentException(
                "Start date cannot be later than end date.");
        }

        var mainFrame = page.Frame("main");

        if (mainFrame == null)
        {
            throw new InvalidOperationException(
                "iConnect main frame was not found.");
        }

        await mainFrame.Locator(
            "input[name='iAgencyID']").WaitForAsync(
            new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Visible,
                Timeout = 15000
            });

        var agencyInput = mainFrame.Locator(
            "input[name='iAgencyID']");

        var processInput = mainFrame.Locator(
            "input[name='iProcessID']");

        var typeSelect = mainFrame.Locator(
            "select[name='iType']");

        var directionSelect = mainFrame.Locator(
            "select[name='iDirection']");

        var statusSelect = mainFrame.Locator(
            "select[name='status']");

        var fromDateInput = mainFrame.Locator(
            "input[name='fromDate']");

        var toDateInput = mainFrame.Locator(
            "input[name='toDate']");

        var searchButton = mainFrame.Locator(
            "input[name='search']");

        // Apply the selected search criteria.
        await agencyInput.FillAsync(AgencyId);
        await processInput.FillAsync(processId);

        // Set all filters to ALL.
        await typeSelect.SelectOptionAsync("");
        await directionSelect.SelectOptionAsync("");
        await statusSelect.SelectOptionAsync("");

        var results = new StringBuilder();

        results.AppendLine("iConnect Transaction Search Results");
        results.AppendLine();
        results.AppendLine($"Process ID: {processId}");
        results.AppendLine($"Agency ID: {AgencyId}");
        results.AppendLine(
            $"Date range: {startDate:dd-MM-yyyy} - {endDate:dd-MM-yyyy}");
        results.AppendLine();

        // Search each calendar date separately, inclusively.
        for (var date = startDate.Date;
             date <= endDate.Date;
             date = date.AddDays(1))
        {
            var fromDate = date.ToString(
                "yyyy-MM-dd 00:00:00",
                CultureInfo.InvariantCulture);

            var toDate = date.ToString(
                "yyyy-MM-dd 23:59:59",
                CultureInfo.InvariantCulture);

            // Set readonly date fields.
            await fromDateInput.EvaluateAsync(
                @"(element, value) => {
                    element.value = value;
                    element.dispatchEvent(
                        new Event('input', { bubbles: true })
                    );
                    element.dispatchEvent(
                        new Event('change', { bubbles: true })
                    );
                }",
                fromDate);

            await toDateInput.EvaluateAsync(
                @"(element, value) => {
                    element.value = value;
                    element.dispatchEvent(
                        new Event('input', { bubbles: true })
                    );
                    element.dispatchEvent(
                        new Event('change', { bubbles: true })
                    );
                }",
                toDate);

            // Verify date values before searching.
            var actualFromDate =
                await fromDateInput.InputValueAsync();

            var actualToDate =
                await toDateInput.InputValueAsync();

            if (actualFromDate != fromDate ||
                actualToDate != toDate)
            {
                throw new InvalidOperationException(
                    $"Date verification failed for {date:dd-MM-yyyy}. " +
                    $"From: {actualFromDate}, To: {actualToDate}");
            }

            await searchButton.ClickAsync();

            // Allow iConnect to finish processing.
            await page.WaitForTimeoutAsync(20000);

            var bodyText = await mainFrame.Locator("body")
                .InnerTextAsync();

            var match = Regex.Match(
                bodyText,
                @"Total:\s*([\d,]+)\s*record\(s\)",
                RegexOptions.IgnoreCase);

            if (!match.Success)
            {
                throw new InvalidOperationException(
                    $"Could not extract iConnect record count " +
                    $"for {date:dd-MM-yyyy}. " +
                    "Expected 'Total: X record(s)' summary was not found.");
            }

            var countText = match.Groups[1].Value
                .Replace(",", "");

            if (!int.TryParse(
                countText,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var count))
            {
                throw new InvalidOperationException(
                    $"Invalid iConnect record count: {countText}");
            }

            results.AppendLine(
                $"iConnect | {date:dd-MM-yyyy} | {count} record(s)");
        }

        return results.ToString();
    }
}