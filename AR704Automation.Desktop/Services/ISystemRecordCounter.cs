using Microsoft.Playwright;

namespace AR704Automation.Desktop.Services;

/// <summary>Counts records for one business date. Implementations must not submit updates.</summary>
public interface ISystemRecordCounter
{
    Task<int> GetRecordCountAsync(IPage page, DateTime date, string processId, string agencyId,
        CancellationToken cancellationToken);
}
