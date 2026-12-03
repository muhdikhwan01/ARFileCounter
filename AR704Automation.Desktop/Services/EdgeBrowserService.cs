
using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Playwright;

namespace AR704Automation.Desktop.Services;

/// <summary>
/// Manages one persistent Microsoft Edge context
/// with independent tabs for iPayment and iConnect.
/// </summary>
public sealed class EdgeBrowserService : IAsyncDisposable
{
    public const string IPaymentUrl =
        "https://internal-ipayment.anm.gov.my/app/login";

    public const string IConnectUrl =
        "https://iconnect.anm.gov.my:7030/AG_EAI_Common_UI_01/main/index.dsp";

    private IPlaywright? _playwright;
    private IBrowserContext? _context;

    public IPage? IPaymentPage { get; private set; }

    public IPage? IConnectPage { get; private set; }

    public bool IsRunning => _context is not null;

    // ==========================================
    // OPEN IPAYMENT
    // ==========================================

    public async Task OpenIPaymentAsync()
    {
        await EnsureBrowserAsync();

        if (IPaymentPage is null || IPaymentPage.IsClosed)
        {
            IPaymentPage = await _context!.NewPageAsync();
        }

        await IPaymentPage.GotoAsync(
            IPaymentUrl,
            new PageGotoOptions
            {
                WaitUntil = WaitUntilState.DOMContentLoaded,
                Timeout = 60000
            });

        await IPaymentPage.Locator("body").WaitForAsync(
            new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Visible,
                Timeout = 30000
            });
    }

    // ==========================================
    // OPEN ICONNECT
    // ==========================================

    public async Task OpenIConnectAsync()
    {
        await EnsureBrowserAsync();

        if (IConnectPage is null || IConnectPage.IsClosed)
        {
            IConnectPage = await _context!.NewPageAsync();
        }

        try
        {
            await IConnectPage.GotoAsync(
                IConnectUrl,
                new PageGotoOptions
                {
                    WaitUntil = WaitUntilState.Commit,
                    Timeout = 60000
                });

            // Verify destination without waiting for body visibility
            var currentUrl = IConnectPage.Url;

            if (!Uri.TryCreate(currentUrl, UriKind.Absolute, out var uri) ||
                !uri.Host.Equals("iconnect.anm.gov.my",
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Unexpected iConnect destination: {currentUrl}");
            }
        }
        catch (PlaywrightException ex)
        {
            // Navigation may have committed before a subsequent browser error.
            var currentUrl = IConnectPage.Url;

            if (!Uri.TryCreate(currentUrl, UriKind.Absolute, out var uri) ||
                !uri.Host.Equals("iconnect.anm.gov.my",
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Unable to navigate to iConnect. Check the browser and network connection.",
                    ex);
            }
        }
    }

    // ==========================================
    // BROWSER INITIALIZATION
    // ==========================================

    private async Task EnsureBrowserAsync()
    {
        if (_context is not null)
            return;

        _playwright = await Playwright.CreateAsync();

        var profilePath = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "AR704Automation",
            "EdgeProfile");

        Directory.CreateDirectory(profilePath);

        _context = await _playwright.Chromium
            .LaunchPersistentContextAsync(
                profilePath,
                new BrowserTypeLaunchPersistentContextOptions
                {
                    Channel = "msedge",
                    Headless = false,
                    Args = new[]
                    {
                        "--start-maximized"
                    }
                });
    }

    // ==========================================
    // DISPOSE
    // ==========================================

    public async ValueTask DisposeAsync()
    {
        if (_context is not null)
        {
            await _context.CloseAsync();
            _context = null;
        }

        _playwright?.Dispose();
        _playwright = null;

        IPaymentPage = null;
        IConnectPage = null;
    }
}
