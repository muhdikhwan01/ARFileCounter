using AR704Automation.Desktop.Models;
using Microsoft.Playwright;

namespace AR704Automation.Desktop.Services;

/// <summary>Runs inclusive From-To dates as independent daily queries, never as one aggregate range.</summary>
public sealed class DailyAutomationOrchestrator
{
    private readonly ISystemRecordCounter _iPaymentCounter;
    private readonly ISystemRecordCounter _iGfmasCounter;
    private readonly ComparisonService _comparison;

    public DailyAutomationOrchestrator(ISystemRecordCounter iPaymentCounter,
        ISystemRecordCounter iGfmasCounter, ComparisonService comparison)
    { _iPaymentCounter = iPaymentCounter; _iGfmasCounter = iGfmasCounter; _comparison = comparison; }

    public async Task<IReadOnlyList<DailyComparisonResult>> RunAsync(DateTime fromDate, DateTime toDate,
        IPage iPaymentPage, IPage iGfmasPage, IProgress<DailyComparisonResult>? progress = null,
        CancellationToken cancellationToken = default)
    {
        fromDate = fromDate.Date; toDate = toDate.Date;
        if (toDate < fromDate) throw new ArgumentException("To date cannot be earlier than From date.");
        var results = new List<DailyComparisonResult>();
        for (var date = fromDate; date <= toDate; date = date.AddDays(1))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = new DailyComparisonResult { Date = date, StartedAt = DateTime.Now };
            try
            {
                result.IPaymentCount = await _iPaymentCounter.GetRecordCountAsync(
                    iPaymentPage, date, result.ProcessId, result.AgencyId, cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                result.IGFMASCount = await _iGfmasCounter.GetRecordCountAsync(
                    iGfmasPage, date, result.ProcessId, result.AgencyId, cancellationToken);
                _comparison.Evaluate(result);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex) { result.Status = DailyRunStatus.Failed; result.ErrorMessage = ex.Message; }
            finally { result.CompletedAt = DateTime.Now; }
            results.Add(result); progress?.Report(result);
        }
        return results;
    }
}
