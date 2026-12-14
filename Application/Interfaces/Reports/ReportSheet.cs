using Application.DTOs.Response.Reports;

namespace Application.Interfaces.Reports
{
    public sealed record ReportSheet(string Title, string FiltersText, string ExportedBy, DateTime ExportedAt, ReportTableDto Table);
}
