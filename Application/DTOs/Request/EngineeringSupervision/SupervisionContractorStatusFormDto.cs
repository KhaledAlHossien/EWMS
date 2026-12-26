namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionContractorStatusFormDto
    {
        /// <summary>1 نشط (إعادة تفعيل)، 2 موقوف، 3 محروم من التعاقد</summary>
        public int Status { get; set; }
        /// <summary>إلزامي للإيقاف والحرمان</summary>
        public string? Reason { get; set; }
        public string? DecisionNumber { get; set; }
        public DateTime? DecisionDate { get; set; }
        /// <summary>آخر يوم في الإيقاف أو الحرمان؛ فارغ = حتى إشعار آخر</summary>
        public DateTime? Until { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
