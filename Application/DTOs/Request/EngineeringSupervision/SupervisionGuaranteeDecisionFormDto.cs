namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionGuaranteeDecisionFormDto
    {
        /// <summary>2 إفراج، 3 مصادرة، 1 تراجع عن القرار (تعود محجوزة)</summary>
        public int Status { get; set; }
        /// <summary>تاريخ القرار — للإفراج والمصادرة</summary>
        public DateTime? Date { get; set; }
        /// <summary>إلزامي للمصادرة والتراجع</summary>
        public string? Reason { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
