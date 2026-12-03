using System.Text.RegularExpressions;
using System.Globalization;
using Microsoft.Playwright;

namespace AR704Automation.Desktop.Services;

public sealed class IConnectTransactionService
{
    public async Task<string> SearchTransactionsAsync(
        IPage page,
        DateTime startDate,
        DateTime endDate)
    {
        if (page.IsClosed)
            throw new InvalidOperationException(
                "iConnect browser page is closed.");

        var mainFrame = page.Frame("main");

        if (mainFrame == null)
            throw new InvalidOperationException(
                "iConnect main frame was not found.");

        // Wait until Transaction Listing is ready.
        await mainFrame.Locator(
            "input[name='iAgencyID']").WaitForAsync();

        // Agency ID.
        await mainFrame.Locator(
            "input[name='iAgencyID']").FillAsync("900015");

        // Process ID.
        await mainFrame.Locator(
            "input[name='iProcessID']").FillAsync("AR704");

        // Set all filters to ALL.
        await mainFrame.Locator(
            "select[name='iType']").SelectOptionAsync("");

        await mainFrame.Locator(
            "select[name='iDirection']").SelectOptionAsync("");

        await mainFrame.Locator(
            "select[name='status']").SelectOptionAsync("");

        // Prepare date values.
        var fromDate = startDate.ToString(
            "yyyy-MM-dd 00:00:00",
            CultureInfo.InvariantCulture);

        var toDate = endDate.ToString(
            "yyyy-MM-dd 23:59:59",
            CultureInfo.InvariantCulture);

        // Set readonly date fields using JavaScript.
        await mainFrame.Locator(
            "input[name='fromDate']").EvaluateAsync(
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

        await mainFrame.Locator(
            "input[name='toDate']").EvaluateAsync(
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
        var actualFromDate = await mainFrame.Locator(
            "input[name='fromDate']").InputValueAsync();

        var actualToDate = await mainFrame.Locator(
            "input[name='toDate']").InputValueAsync();

        if (actualFromDate != fromDate ||
            actualToDate != toDate)
        {
            throw new InvalidOperationException(
                $"Date verification failed. " +
                $"From: {actualFromDate}, To: {actualToDate}");
        }

        // Execute search.
        await mainFrame.Locator("input[name='search']").ClickAsync();

        // Wait for iConnect to finish processing the search.
        await page.WaitForTimeoutAsync(10000);

        // Read the result summary.
        var resultSummary = mainFrame.Locator(
            "text=/Total:\\s*[0-9,]+\\s*record\\(s\\)/");

        await resultSummary.WaitForAsync(
            new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Visible,
                Timeout = 30000
            });

        return await resultSummary.InnerTextAsync();
    }

    public int ExtractRecordCount(string resultText)
    {
        var match = Regex.Match(
            resultText,
            @"Total:\s*([\d,]+)\s*record\(s\)");

        if (!match.Success)
            throw new InvalidOperationException(
                $"Unable to read iConnect record count: {resultText}");

        return int.Parse(
            match.Groups[1].Value.Replace(",", ""),
            CultureInfo.InvariantCulture);
    }
}
