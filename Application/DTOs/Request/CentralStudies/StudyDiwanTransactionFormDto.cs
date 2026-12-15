namespace Application.DTOs.Request.CentralStudies
{
    // ==================== معاملة الديوان ====================

    /// <summary>
    /// معاملة الديوان (موظف الديوان): الإنشاء يحمل responseId (رد معتمد بلا معاملة) والصادر إلى الديوان المركزي؛ الرد المركزي
    /// (رقمه وتاريخه) يُكمَل بالتعديل قبل الإرسال إلى رئيس الفرع. لا قرار فيه: رئيس الفرع يقرؤه ويحدده عند الإحالة. يُرسل كاملاً في كل حفظ.
    /// </summary>
    public class StudyDiwanTransactionFormDto
    {
        public int ResponseId { get; set; }
        public string DispatchNumber { get; set; } = string.Empty;
        public DateTime DispatchDate { get; set; }
        public string? ReplyNumber { get; set; }
        public DateTime? ReplyDate { get; set; }
        /// <summary>رد شفهي: يُحفظ التاريخ فقط ويُهمل الرقم المرسل (غير مُرسل = false). صادر جديد يرسل false.</summary>
        public bool ReplyIsVerbal { get; set; }
        public string? Notes { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
