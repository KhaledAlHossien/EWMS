namespace Application.DTOs.Response.EngineeringSupervision
{
    public class SupervisionFindingFollowUpDto
    {
        public int Id { get; set; }
        public int FindingId { get; set; }
        /// <summary>مرجع الملاحظة ونصها (في تفاصيل الزيارة)</summary>
        public int RefNumber { get; set; }
        public string Description { get; set; } = string.Empty;

        public int DocumentId { get; set; }
        public string DocumentNumber { get; set; } = string.Empty;
        public DateTime VisitedAt { get; set; }

        public string? Treatment { get; set; }
        public string? Evidence { get; set; }
        public int Result { get; set; }
        public string ResultName { get; set; } = string.Empty;
        public DateTime? DueDate { get; set; }
    }
}
