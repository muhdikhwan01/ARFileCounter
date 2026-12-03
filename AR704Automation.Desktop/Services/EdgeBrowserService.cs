using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Playwright;

namespace AR704Automation.Desktop.Services;

public sealed class EdgeBrowserService : IAsyncDisposable
{
    public const string IPaymentUrl = "https://internal-ipayment.anm.gov.my/app/login";
    public const string IConnectUrl = "https://iconnect.anm.gov.my:7030/AG_EAI_Common_UI_01/main/index.dsp";

    private IPlaywright? _playwright;
    private IBrowserContext? _context;
    private IPage? _page;

    public bool IsRunning => _context is not null;

    public async Task OpenIPaymentAsync()
    {
        await EnsureBrowserAsync();
        _page = _context!.Pages.FirstOrDefault() ?? await _context.NewPageAsync();
        await _page.GotoAsync(IPaymentUrl, new PageGotoOptions
        {
            WaitUntil = WaitUntilState.DOMContentLoaded,
            Timeout = 60000
        });
    }

    public async Task OpenIConnectAsync()
    {
        await EnsureBrowserAsync();
        _page = await _context!.NewPageAsync();
        await _page.GotoAsync(IConnectUrl, new PageGotoOptions
        {
            WaitUntil = WaitUntilState.DOMContentLoaded,
            Timeout = 60000
        });
    }

    private async Task EnsureBrowserAsync()
    {
        if (_context is not null) return;

        _playwright = await Playwright.CreateAsync();
        var profilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AR704Automation", "EdgeProfile");
        Directory.CreateDirectory(profilePath);

        _context = await _playwright.Chromium.LaunchPersistentContextAsync(
            profilePath,
            new BrowserTypeLaunchPersistentContextOptions
            {
                Channel = "msedge",
                Headless = false,
                Args = new[] { "--start-maximized" }
            });
    }

    public async ValueTask DisposeAsync()
    {
        if (_context is not null)
        {
            await _context.CloseAsync();
            _context = null;
        }
        _playwright?.Dispose();
        _playwright = null;
        _page = null;
    }
}
