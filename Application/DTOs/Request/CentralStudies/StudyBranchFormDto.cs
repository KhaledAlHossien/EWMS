namespace Application.DTOs.Request.CentralStudies
{
    // ════════════════════ فرع الدراسات المركزية: نماذج الإدخال ════════════════════
    // القيم الرقمية للتعدادات كما في Domain.Entities.CentralStudiesBranch (وقوائمها في GET api/StudyLookups/Enums).
    // RowVersion اختياري في التعديل: إن أُرسل يُرفض الحفظ إذا عدّل غيرك السجل بعد أن فتحته.

    /// <summary>نوع مرحلة</summary>
    /// <summary>فرع دراسة (المركزية أو فرع جغرافي) — BranchId عند الإنشاء ولنظرة المؤسسة فقط (غيرهم فرعه)</summary>
    public class StudyBranchFormDto
    {
        public int? BranchId { get; set; }
        /// <summary>الرقم الذي يبدأ به كود المشروع: المركزية 0، الشمالية 1، الجنوبية 2، الوسطى 3، الغربية 4، الشرقية 5</summary>
        public int Code { get; set; }
        public string Name { get; set; } = string.Empty;
        /// <summary>1 دورة كاملة، 2 تنسيق ومتابعة</summary>
        public int Track { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
