namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionGuaranteeFormDto
    {
        /// <summary>عند الإضافة فقط، أحدهما: عقد، أو عرض في عملية تعاقد (تأمينه أولي)</summary>
        public int? ContractId { get; set; }
        public int? BidId { get; set; }
        /// <summary>1 أولي، 2 نهائي</summary>
        public int Kind { get; set; }
        /// <summary>1 كفالة مصرفية، 2 شيك مصدق، 3 نقدي، 4 إعفاء</summary>
        public int Form { get; set; }
        public string? Number { get; set; }
        /// <summary>إلزامي للكفالة المصرفية والشيك</summary>
        public string? BankName { get; set; }
        public decimal Amount { get; set; }
        public int Currency { get; set; }
        public DateTime IssueDate { get; set; }
        /// <summary>فارغ = سارية حتى تُعاد (بلا تنبيه)</summary>
        public DateTime? ExpiryDate { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
