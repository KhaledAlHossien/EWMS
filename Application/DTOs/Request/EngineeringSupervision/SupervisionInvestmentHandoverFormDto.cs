namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>محضر تسليم أعمال منفذة جاهزة للاستثمار (PC_05)</summary>
    public class SupervisionInvestmentHandoverFormDto : ISupervisionDocumentHeaderForm
    {
        /// <summary>لا يتغير بعد الإضافة</summary>
        public int ContractId { get; set; }
        public string? PaperNumber { get; set; }
        public DateTime DocumentDate { get; set; }
        public string? Summary { get; set; }
        /// <summary>نهائي؛ وإلا مرحلي (جزء من الأعمال)</summary>
        public bool IsFinal { get; set; }
        /// <summary>بيان الأعمال المسلَّمة، كل عمل في سطر</summary>
        public string Works { get; set; } = string.Empty;
        /// <summary>الملاحظات وحالة الأعمال عند التسليم</summary>
        public string? Condition { get; set; }
        public string? DelivererName { get; set; }
        public string? DelivererTitle { get; set; }
        public string? ReceiverName { get; set; }
        public string? ReceiverTitle { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
