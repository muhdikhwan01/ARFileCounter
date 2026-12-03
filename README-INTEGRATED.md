# AR704Automation — integrated development baseline

Target: .NET 10 WPF, Microsoft Edge, Playwright, manual login.

## Included in this update

- Keeps the existing WPF desktop project and package references.
- Fixes browser page ownership: `IPaymentPage` and `IConnectPage` are retained separately in one persistent Edge context.
- Adds live-page inspection to map actual selectors safely.
- Adds the inclusive daily-run orchestration contract: From date through To date, one separate run per calendar date.
- Adds comparison logic and ClosedXML report export (daily detail + summary worksheets).

## Important implementation boundary

The supplied task PDF specifies these workflows:

**iPayment:** login -> hamburger -> Integrasi -> Carian Integrasi -> Kod Proses AR704 -> Tarikh Masa (dd/MM/yyyy) -> capture the displayed `N rekod` count.

**iGFMAS:** sign in -> Transaction Listing -> Agency ID 900015 -> Process ID AR704 -> Start Date Time `yyyy-MM-dd 00:00:00` -> End Date Time `yyyy-MM-dd 23:59:59` -> capture displayed record count.

The source ZIP and screenshots do not contain the live HTML selectors for the search forms/results. Therefore the iPayment and iGFMAS counter adapters are deliberately not guessed or wired to fake selectors. `ISystemRecordCounter` is the contract to implement after running the included inspector on each authenticated page. The orchestrator, comparison engine and Excel exporter are ready to consume those adapters.

Manual login remains the operating mode. No username or password is stored in source code. Do not hardcode credentials from the task sheet.

## Source structure

All additions remain inside `AR704Automation.Desktop` to avoid breaking the existing solution/project references:

- `Services/EdgeBrowserService.cs` — persistent Edge and separate page references.
- `Services/BrowserPageInspector.cs` — visible control/label inspection.
- `Services/ISystemRecordCounter.cs` — system-specific count adapter contract.
- `Services/DailyAutomationOrchestrator.cs` — inclusive date loop, one daily query at a time.
- `Services/ComparisonService.cs` — match/mismatch evaluation.
- `Services/ExcelReportService.cs` — ClosedXML workbook generation.
- `Models/DailyComparisonResult.cs` — daily result model.

## Next required validation

1. Build and run in Visual Studio on the user's Windows machine (.NET 10 SDK required).
2. Open both systems and complete manual login.
3. Run `BrowserPageInspector` against each page, first on the iPayment Carian Integrasi form and then on iGFMAS Transaction Listing.
4. Capture selectors and result count text from the live pages.
5. Implement the two `ISystemRecordCounter` adapters and test one date before enabling multi-date execution.

The development container used to prepare this source does not have the .NET SDK installed, so a Visual Studio build has not been claimed or verified here.
