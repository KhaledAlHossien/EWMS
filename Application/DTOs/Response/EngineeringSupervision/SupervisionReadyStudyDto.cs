namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>دراسة مسلَّمة لم يُفتح لها مشروع إشراف: ما يكفي لفتحه، بلا كلف ولا مراسلات</summary>
    public class SupervisionReadyStudyDto
    {
        public int StudyProjectId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        /// <summary>1 = V1…</summary>
        public int Version { get; set; }
        public string StudyBranchName { get; set; } = string.Empty;
        public int? OwnerBeneficiaryId { get; set; }
        public string OwnerName { get; set; } = string.Empty;
        public int? SubBeneficiaryId { get; set; }
        public string? SubOwnerName { get; set; }
        public string GovernorateCode { get; set; } = string.Empty;
        public string GovernorateName { get; set; } = string.Empty;
        public string? Area { get; set; }
        public string? CityOrVillage { get; set; }
        /// <summary>فارغ = دراسة بلا موقع: يُختار موقعها عند فتح مشروع الإشراف</summary>
        public int? SiteId { get; set; }
        public string? SiteName { get; set; }
        public int WorkType { get; set; }
        public string WorkTypeName { get; set; } = string.Empty;
        /// <summary>منسق الدراسة (للاستفسار)</summary>
        public string? CoordinatorName { get; set; }
        public DateTime? DeliveredAt { get; set; }
    }
}
