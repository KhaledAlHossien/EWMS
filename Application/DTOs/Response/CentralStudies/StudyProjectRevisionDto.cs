namespace Application.DTOs.Response.CentralStudies
{
    /// <summary>إصدار من إصدارات المشروع المسلَّم (V2، V3…): من أعاد فتحه ولماذا، وتاريخا الإصدار السابق، ومتى اكتمل</summary>
    public class StudyProjectRevisionDto
    {
        public int Version { get; set; }
        public string VersionLabel { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public string ReopenedByName { get; set; } = string.Empty;
        public DateTime ReopenedAt { get; set; }
        public DateTime PreviousPlannedEndDate { get; set; }
        public DateTime? PreviousActualEndDate { get; set; }
        public DateTime? CompletedAt { get; set; }
    }
}
