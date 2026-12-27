namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>
    /// نتيجة استيراد من Excel (جدول كميات، بنود عقد، كميات محضر حصر، مواد مطابقة). المعاينة لا تحفظ شيئاً. الحفظ يقبل الملف
    /// كاملاً أو لا شيء: سطر واحد فيه خطأ يوقفه.
    /// </summary>
    public class SupervisionItemsImportReportDto
    {
        public bool DryRun { get; set; }
        public int Total { get; set; }
        public int Valid { get; set; }
        /// <summary>مجموع الكمية × السعر للأسطر الصالحة (وللمواد: قيمة فروقها)؛ null = بلا أسعار أو بلا صلاحية رؤيتها</summary>
        public decimal? Amount { get; set; }
        public List<SupervisionItemsImportRowDto> Rows { get; set; } = [];
        /// <summary>بعد الحفظ: النسخة الجديدة من جدول الكميات</summary>
        public int? BoqId { get; set; }
        public int? VersionNumber { get; set; }
    }
}
