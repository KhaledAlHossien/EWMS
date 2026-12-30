namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>
    /// أمر تغيير على عقد: بنود (أو مبلغ لعقد بلا بنود)، وتمديد مدة أو أيام مبررة. أثر واحد منها يكفي، والقيم قبله وبعده يحسبها
    /// النظام.
    /// </summary>
    public class SupervisionContractChangeFormDto : ISupervisionDocumentHeaderForm
    {
        /// <summary>عقد بدأت مدته ولم يُستلم (والمفسوخ للأيام المبررة وحدها)؛ لا يتغير بعد الإضافة</summary>
        public int ContractId { get; set; }
        public string? PaperNumber { get; set; }
        public DateTime DocumentDate { get; set; }
        public string? Summary { get; set; }

        /// <summary>جهة الطلب: 1 الجهة المالكة، 2 المقاول، 3 جهاز الإشراف</summary>
        public int RequestedBy { get; set; }
        public string Reason { get; set; } = string.Empty;

        /// <summary>القائمة كاملة في كل حفظ</summary>
        public List<SupervisionContractChangeLineFormDto>? Lines { get; set; }
        /// <summary>لعقد بقيمة إجمالية بلا بنود وحده: مبلغ الزيادة (+) أو النقص (−)</summary>
        public decimal? ValueChange { get; set; }
        /// <summary>أيام تُضاف إلى مدة العقد (سالبة = تقصيرها)</summary>
        public int ExtensionDays { get; set; }
        /// <summary>أيام مبررة عدا الجمعة: لا تمدّد العقد وتُطرح من أيام الغرامة. لا تجتمع مع التمديد في أمر واحد</summary>
        public int JustifiedDays { get; set; }

        /// <summary>لما يتجاوز حد أوامر التغيير: رقم القرار الاستثنائي وتاريخه، وتعليله</summary>
        public string? ExceptionalDecision { get; set; }
        public string? ExceptionalReason { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
