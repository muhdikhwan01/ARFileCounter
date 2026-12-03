using System.IO;
using AR704Automation.Desktop.Models;
using ClosedXML.Excel;

namespace AR704Automation.Desktop.Services;

public sealed class ExcelReportService
{
    public string Export(IEnumerable<DailyComparisonResult> source, string outputPath)
    {
        var rows = source.OrderBy(x => x.Date).ToList();
        var directory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("AR704 Comparison");
        ws.Cell(1, 1).Value = "AR704 DAILY FILE COUNT COMPARISON";
        ws.Range(1, 1, 1, 10).Merge().Style.Font.Bold = true;
        ws.Range(1, 1, 1, 10).Style.Font.FontSize = 15;
        string[] headers = ["Date", "Process ID", "Agency ID", "iPayment Records", "iGFMAS Records", "Difference", "Status", "Started At", "Completed At", "Error Message"];
        for (var c = 0; c < headers.Length; c++) ws.Cell(3, c + 1).Value = headers[c];
        var header = ws.Range(3, 1, 3, headers.Length);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.LightBlue;
        for (var i = 0; i < rows.Count; i++)
        {
            var r = i + 4; var item = rows[i];
            ws.Cell(r, 1).Value = item.Date; ws.Cell(r, 1).Style.DateFormat.Format = "dd/mm/yyyy";
            ws.Cell(r, 2).Value = item.ProcessId; ws.Cell(r, 3).Value = item.AgencyId;
            if (item.IPaymentCount.HasValue) ws.Cell(r, 4).Value = item.IPaymentCount.Value;
            if (item.IGFMASCount.HasValue) ws.Cell(r, 5).Value = item.IGFMASCount.Value;
            if (item.Difference.HasValue) ws.Cell(r, 6).Value = item.Difference.Value;
            ws.Cell(r, 7).Value = item.Status.ToString();
            if (item.StartedAt != default) ws.Cell(r, 8).Value = item.StartedAt;
            if (item.CompletedAt.HasValue) ws.Cell(r, 9).Value = item.CompletedAt.Value;
            if (!string.IsNullOrWhiteSpace(item.ErrorMessage)) ws.Cell(r, 10).Value = item.ErrorMessage;
        }
        ws.Columns().AdjustToContents();
        ws.SheetView.FreezeRows(3);
        var summary = workbook.Worksheets.Add("Summary");
        summary.Cell("A1").Value = "Metric"; summary.Cell("B1").Value = "Value";
        summary.Cell("A2").Value = "Total dates"; summary.Cell("B2").Value = rows.Count;
        summary.Cell("A3").Value = "Matched"; summary.Cell("B3").Value = rows.Count(x => x.Status == DailyRunStatus.Success);
        summary.Cell("A4").Value = "Mismatch"; summary.Cell("B4").Value = rows.Count(x => x.Status == DailyRunStatus.Mismatch);
        summary.Cell("A5").Value = "Failed"; summary.Cell("B5").Value = rows.Count(x => x.Status == DailyRunStatus.Failed);
        summary.Range("A1:B1").Style.Font.Bold = true;
        summary.Columns().AdjustToContents();
        workbook.SaveAs(outputPath);
        return outputPath;
    }
}
