namespace Application.DTOs.Response.Reports
{
    public class ReportFilterDto
    {
        public string Key { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string Type { get; set; } = ReportFilterType.Select;
        public bool Required { get; set; }
        /// <summary>فلتر أب: تظهر من الخيارات ما يطابق Parent قيمته المختارة (القسم حسب الفرع مثلاً)</summary>
        public string? DependsOn { get; set; }
        public string? Default { get; set; }
        public string? Hint { get; set; }
        public List<ReportOptionDto> Options { get; set; } = [];
    }
}
