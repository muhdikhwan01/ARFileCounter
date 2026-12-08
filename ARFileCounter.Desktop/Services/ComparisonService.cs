using ARFileCounter.Desktop.Models;

namespace ARFileCounter.Desktop.Services;

public sealed class ComparisonService
{
    public void Evaluate(DailyComparisonResult result)
    {
        if (result.IPaymentCount is null || result.IGFMASCount is null)
            throw new InvalidOperationException("Both system counts are required before comparison.");
        result.Status = result.IPaymentCount == result.IGFMASCount
            ? DailyRunStatus.Success : DailyRunStatus.Mismatch;
    }
}
