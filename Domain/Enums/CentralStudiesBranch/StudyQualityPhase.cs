namespace Domain.Enums.CentralStudiesBranch
{
    /// <summary>
    /// خطوات المشروع بعد عمل الأقسام — إلزامية في المسارين (العمود QualityPhase):
    /// Execution تعمل الأقسام (مراحل العمل لمن يدير خطة المشروع) ← إحالة ← QualityControl: قسم ضبط الجودة وحده يضيف مراحله ومهامها
    /// ← اعتماد بتوقيع رئيسه ← QualityApproved: التخطيط وإدارة المشاريع يرفع الجدول الزمني لتنفيذ المشروع (PDF + XML) ويؤكده
    /// ← ScheduleUploaded: مكتب الطباعة والأرشفة يطبع المخططات ويؤكد (2026-12-05) ← Archived: يُرسل تسليم المشروع للتوقيع تلقائياً،
    /// وبآخر توقيع يكتمل المشروع. إعادة الجودة (بسبب) ورفض التسليم يعيدان المشروع إلى Execution.
    /// </summary>
    public enum StudyQualityPhase { Execution = 1, QualityControl = 2, QualityApproved = 3, ScheduleUploaded = 4, Archived = 5 }
}
