namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>نموذج الزيارة P_03 يُطبع قبل الخروج: بيانات المشروع والعقد معبّأة، والملاحظات المفتوحة بمراجعها ليتابعها من يخرج</summary>
    public class SupervisionVisitSheetDto
    {
        public SupervisionDocumentDto Document { get; set; } = new();
        public string VisitTypeName { get; set; } = string.Empty;
        public DateTime PlannedAt { get; set; }
        /// <summary>التاريخ الهجري ليوم الموعد (yyyy/MM/dd)</summary>
        public string PlannedAtHijri { get; set; } = string.Empty;
        public DateTime? PreviousVisitAt { get; set; }

        public string OwnerName { get; set; } = string.Empty;
        public string? SubOwnerName { get; set; }
        public string ExecutingBranchName { get; set; } = string.Empty;
        public string? SiteName { get; set; }
        public string GovernorateName { get; set; } = string.Empty;
        public string? Area { get; set; }
        /// <summary>طبيعة المشروع</summary>
        public string WorkTypeName { get; set; } = string.Empty;

        /// <summary>المنقضي من مدة العقد (قد يتجاوز 100)؛ null قبل المباشرة</summary>
        public int? ElapsedPercent { get; set; }
        /// <summary>ملاحظات العقد المفتوحة بترتيب مراجعها</summary>
        public List<SupervisionFindingDto> OpenFindings { get; set; } = [];
    }
}
