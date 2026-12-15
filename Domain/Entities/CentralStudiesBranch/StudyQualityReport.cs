using Domain.Entities.Identity;

namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>
    /// تقرير ضبط الجودة (PDF) لجولة من جولات الجودة (2026-12-10، طلب المستخدم): يرفعه المكلَّف بمهمة «رفع تقرير ضبط الجودة»
    /// في المرحلة الإلزامية، فتكتمل المهمة. سطر لكل جولة (ReferredAt = QualityReferredAt لحظة الرفع)، والاستبدال في الجولة نفسها
    /// يحدّث سطرها؛ تقارير الجولات السابقة تبقى سجلاً. المحتوى في مجلد المرفقات (studies/projects/{id}) كملفات الجدول الزمني للتنفيذ.
    /// </summary>
    public class StudyQualityReport
    {
        public int Id { get; set; }

        public int ProjectId { get; set; }
        public StudyProject Project { get; set; } = null!;

        /// <summary>الجولة: لحظة إحالة المشروع إلى ضبط الجودة التي رُفع فيها التقرير</summary>
        public DateTime ReferredAt { get; set; }

        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long Size { get; set; }
        public string StorageKey { get; set; } = string.Empty;

        public int UploadedByUserId { get; set; }
        public User UploadedBy { get; set; } = null!;
        public DateTime UploadedAt { get; set; }
    }
}
