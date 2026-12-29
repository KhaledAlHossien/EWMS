namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>سطر في سجل استلام الأوراق</summary>
    public class SupervisionBidFormDto
    {
        /// <summary>عند الإضافة فقط</summary>
        public int TenderId { get; set; }
        public int ContractorId { get; set; }
        /// <summary>وقت الاستلام بالساعة، ضمن مدة التقديم؛ فارغ عند الإضافة = الآن</summary>
        public DateTime? ReceivedAt { get; set; }
        /// <summary>من سلّمه باليد</summary>
        public string? DeliveredBy { get; set; }
        public string? Notes { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
