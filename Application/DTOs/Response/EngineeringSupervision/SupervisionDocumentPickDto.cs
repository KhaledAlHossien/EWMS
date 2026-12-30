namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>وثيقة في قائمة اختيار نموذج وثيقة أخرى: ما يعرّفها فقط، بلا محتواها</summary>
    public class SupervisionDocumentPickDto
    {
        public int Id { get; set; }
        public string Number { get; set; } = string.Empty;
        public int Kind { get; set; }
        public string KindName { get; set; } = string.Empty;
        public DateTime DocumentDate { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;

        /// <summary>تقرير كميات: فترته، وهل هو الحصر النهائي</summary>
        public DateTime? PeriodFrom { get; set; }
        public DateTime? PeriodTo { get; set; }
        public bool? IsFinal { get; set; }
        /// <summary>قرار لجنة فض: آخر يوم يسري فيه (null = بلا نهاية)</summary>
        public DateTime? ValidUntil { get; set; }

        /// <summary>ما يأخذه الخادم إن أُرسل الحقل فارغاً</summary>
        public bool IsDefault { get; set; }
    }
}
