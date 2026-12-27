namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>محضر تسليم أعمال جاهزة للاستثمار: رأس الوثيقة وتفاصيله</summary>
    public class SupervisionInvestmentHandoverDto : ISupervisionDocumentDetailDto
    {
        public SupervisionDocumentDto Document { get; set; } = new();
        /// <summary>نهائي؛ وإلا مرحلي</summary>
        public bool IsFinal { get; set; }
        /// <summary>كل عمل في سطر</summary>
        public string Works { get; set; } = string.Empty;
        public string? Condition { get; set; }
        public string? DelivererName { get; set; }
        public string? DelivererTitle { get; set; }
        public string? ReceiverName { get; set; }
        public string? ReceiverTitle { get; set; }
    }
}
