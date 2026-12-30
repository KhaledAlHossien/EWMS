namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>ملحق عقد يصدر عن أمر تغيير معتمد؛ جهة الطلب والأثر على القيمة والمدة من الأمر نفسه</summary>
    public class SupervisionContractAnnexFormDto : ISupervisionDocumentHeaderForm
    {
        /// <summary>رقم وثيقة أمر التغيير؛ لا يتغير بعد الإضافة</summary>
        public int ChangeId { get; set; }
        public string? PaperNumber { get; set; }
        public DateTime DocumentDate { get; set; }
        /// <summary>نص يُكتب في الملحق</summary>
        public string? Summary { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
