namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>تظلم عارض في عملية تعاقد</summary>
    public class SupervisionComplaintFormDto
    {
        /// <summary>عند الإضافة فقط: العملية، ومقاول قدّم فيها عرضاً</summary>
        public int TenderId { get; set; }
        public int ContractorId { get; set; }
        public DateTime FiledAt { get; set; }
        public string Text { get; set; } = string.Empty;
        public byte[]? RowVersion { get; set; }
    }
}
