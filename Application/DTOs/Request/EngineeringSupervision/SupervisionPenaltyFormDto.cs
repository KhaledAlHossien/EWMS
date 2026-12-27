namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>كتاب غرامة التأخير. الأيام والنسبة والمبلغ يحسبها النظام من تواريخ العقد وشروطه</summary>
    public class SupervisionPenaltyFormDto : ISupervisionDocumentHeaderForm
    {
        /// <summary>عقد انتهت أعماله متأخرة، أو مفسوخ؛ لا يتغير بعد الإضافة</summary>
        public int ContractId { get; set; }
        public string? PaperNumber { get; set; }
        public DateTime DocumentDate { get; set; }
        /// <summary>ملاحظات تُكتب في الكتاب</summary>
        public string? Summary { get; set; }
        /// <summary>آخر يوم في التأخير: لعقد مفسوخ لم يُسجَّل انتهاء أعماله وحده (ولغيره الانتهاء الفعلي)</summary>
        public DateTime? DelayTo { get; set; }
        /// <summary>أيام مبررة عدا أيام الجمعة</summary>
        public int JustifiedDays { get; set; }
        /// <summary>مجموع الكشوف النهائية بعملة العقد إن عُرف: الغرامة من الأكبر بينه وبين قيمة العقد</summary>
        public decimal? StatementsTotal { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
