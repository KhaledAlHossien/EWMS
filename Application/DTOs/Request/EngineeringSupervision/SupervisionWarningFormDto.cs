namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>إنذار مقاول. نص الكتاب في summary، وصورة ما يثبت المخالفة مرفق</summary>
    public class SupervisionWarningFormDto : ISupervisionDocumentHeaderForm
    {
        /// <summary>عقد موقّع لم يُفسخ ولم يُستلم نهائياً؛ لا يتغير بعد الإضافة</summary>
        public int ContractId { get; set; }
        public string? PaperNumber { get; set; }
        public DateTime DocumentDate { get; set; }
        /// <summary>نص الإنذار أو تفاصيل المخالفة (اختياري)</summary>
        public string? Summary { get; set; }
        /// <summary>المخالفة (warningReason): 1 تأخر في التنفيذ، 2 عدم مطابقة المواصفات، 3 تقصير في الوثائق، 4 تأخر في تمديد الكفالات</summary>
        public int Reason { get; set; }
        /// <summary>المطلوب من المقاول</summary>
        public string RequiredAction { get; set; } = string.Empty;
        /// <summary>آخر يوم لتنفيذ المطلوب: لا يسبق تاريخ الكتاب، ولا يكون قد فات عند الإرسال</summary>
        public DateTime Deadline { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
