namespace Application.DTOs.Response.Reports
{
    public class ReportDefinitionDto : ReportInfoDto
    {
        public List<ReportFilterDto> Filters { get; set; } = [];
        public int PreviewRows { get; set; }
        public int MaxExcelRows { get; set; }
        public int MaxPrintRows { get; set; }
    }
}
