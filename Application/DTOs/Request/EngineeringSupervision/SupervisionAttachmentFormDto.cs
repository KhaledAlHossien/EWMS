namespace Application.DTOs.Request.EngineeringSupervision
{
    /// <summary>نوع المرفق وشرحه والملاحظة التي يوثّقها (تُعدَّل بعد الرفع: شرح صور الزيارة مثلاً)</summary>
    public class SupervisionAttachmentFormDto
    {
        /// <summary>1 صورة الوثيقة الموقّعة، 2 صورة ميدانية، 3 كتاب، 4 ملف آخر</summary>
        public int Kind { get; set; }
        public string? Caption { get; set; }
        /// <summary>لمرفقات الزيارة فقط: ملاحظة من عقدها (فارغ = بلا ربط)</summary>
        public int? FindingId { get; set; }
    }
}
