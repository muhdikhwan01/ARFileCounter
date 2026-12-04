
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace AR704Automation.Desktop.Services;

public sealed class IPaymentTransactionService
{
    private const string IntegrationUrl =
        "https://internal-ipayment.anm.gov.my/app/integration-execution";

    public async Task<IReadOnlyList<(DateTime Date, int Count)>>
        SearchDateRangeAsync(
            IPage page,
            string processId,
            DateTime startDate,
            DateTime endDate)
    {
        if (page.IsClosed)
            throw new InvalidOperationException(
                "iPayment browser page is closed.");

        if (string.IsNullOrWhiteSpace(processId))
            throw new ArgumentException(
                "Process ID is required.", nameof(processId));

        if (startDate.Date > endDate.Date)
            throw new ArgumentException(
                "Start date cannot be later than end date.");

        // Navigate to Integration page using the selected Process ID.
        var integrationUrl =
            $"{IntegrationUrl}?process-code={Uri.EscapeDataString(processId)}";

        await page.GotoAsync(integrationUrl);

        var dateInput = page.Locator(
            "input[name='searches[]']").First;

        await dateInput.WaitForAsync(
            new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Visible,
                Timeout = 15000
            });

        var results = new List<(DateTime Date, int Count)>();

        // Search one day at a time, including both dates.
        for (var date = startDate.Date;
             date <= endDate.Date;
             date = date.AddDays(1))
        {
            var dateValue = date.ToString(
                "dd/MM/yyyy",
                CultureInfo.InvariantCulture);

            await dateInput.FillAsync(dateValue);
            await dateInput.PressAsync("Enter");

            // Allow the DataTable search result to update.
            await page.WaitForTimeoutAsync(2000);

            var bodyText = await page.Locator("body")
                .InnerTextAsync();

            var match = Regex.Match(
                bodyText,
                @"Memaparkan\s+[\d,]+\s+hingga\s+[\d,]+\s+daripada\s+([\d,]+)\s+rekod",
                RegexOptions.IgnoreCase);

            if (!match.Success)
            {
                var noRecordsFound =
                    bodyText.Contains(
                        "Tiada rekod dijumpai",
                        StringComparison.OrdinalIgnoreCase) ||
                    bodyText.Contains(
                        "Tiada data tersedia dalam jadual",
                        StringComparison.OrdinalIgnoreCase) ||
                    bodyText.Contains(
                        "No matching records found",
                        StringComparison.OrdinalIgnoreCase) ||
                    bodyText.Contains(
                        "No data available in table",
                        StringComparison.OrdinalIgnoreCase);

                if (noRecordsFound)
                {
                    results.Add((date, 0));
                    continue;
                }

                throw new InvalidOperationException(
                    $"Could not extract iPayment record count " +
                    $"for {dateValue}. " +
                    "Expected DataTable summary or empty-result message was not found.");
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
                    $"Invalid iPayment record count: {countText}");
            }

            results.Add((date, count));
        }

        return results;
    }
}
