# AR704 Automation (.NET 10 WPF)

## Phase 1: solution and desktop UI

Requirements:
- Windows 10/11
- .NET 10 SDK
- Visual Studio 2022 with .NET desktop development workload (or a compatible newer Visual Studio)

## Open and run
1. Extract this folder.
2. Open `AR704Automation.sln` in Visual Studio.
3. Restore NuGet packages.
4. Set `AR704Automation.Desktop` as the startup project.
5. Build and run.

Or from a Developer PowerShell / terminal:

```powershell
dotnet restore
dotnet build
dotnet run --project .\AR704Automation.Desktop\AR704Automation.Desktop.csproj
```

## Current scope
- WPF desktop shell
- Date range selection and validation
- AR704 / Agency ID 900015 configuration display
- Execution log and progress display
- Playwright and ClosedXML package references

## Next phases
1. Manual login through Microsoft Edge using Playwright persistent browser context.
2. iPayment AR704 search and record-count extraction.
3. iConnect Transaction Listing filter and record-count extraction.
4. Comparison, exception handling, and Excel export.

No credentials are stored in this starter project. The browser automation selectors must be validated against the live internal applications before production use.
