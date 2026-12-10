using Domain.Entities.CentralStudiesBranch;

namespace Application.Features.CentralStudies.Drawings
{
    /// <summary>
    /// مخططات مشاريع الأفرع الجغرافية (قرار المستخدم 2026-12-05): يُعدّها الفرع الجغرافي خارج النظام، ويستقبلها قسم التنسيق والارتباط
    /// وحده فيرفعها كما وردت. تُسجَّل معتمدة عند رفعها — غير المعماري عند إنشائه، والمعماري بكل نسخة — بلا مراجعة ولا اعتماد مخططات (CDA).
    /// ولأن اعتمادها ورد مع الملف لا من توقيع في النظام، يصحّحها رافعها أو يحذفها ما دام المشروع مفتوحاً. المركزية كما كانت.
    /// </summary>
    public static class StudyDrawingRules
    {
        public const string CoordinationOnly = "مخططات مشاريع الأفرع الجغرافية يرفعها قسم التنسيق والارتباط وحده";
        public const string ApprovedOnUpload = "مخططات مشاريع الأفرع الجغرافية تُسجَّل معتمدة عند رفعها كما وردت — لا مراجعة لها ولا اعتماد مخططات (CDA)";

        // نص الرسالة الأولى تعرضه الواجهة نفسها عند منعها المحلي — لا يُغيَّر وحده
        public const string NoFilesForReview = "لا يُرسل المخطط للمراجعة دون مرفقات: أرفق ملف المخطط أولاً";
        public const string LastFileInReview = "لا يُحذف آخر ملف من مخطط بانتظار المراجعة: أرفق الملف البديل أولاً ثم احذف القديم";

        /// <summary>
        /// المخطط المركزي غير المعماري يرسله معدّه للمراجعة (2026-12-10): الإرسال (من غير «بانتظار المراجعة» إليها) يحتاج مرفقاً
        /// واحداً على الأقل للمخطط نفسه — لا تُحسب مرفقات النسخ المعمارية. تعديل بيانات مخطط مُرسَل أصلاً ليس إرسالاً.
        /// </summary>
        public static bool SubmitsForReview(DrawingKind kind, bool regional, DrawingStatus current, DrawingStatus next) =>
            ReviewedByItself(kind, regional) && next == DrawingStatus.PendingReview && current != DrawingStatus.PendingReview;

        /// <summary>وما دام بانتظار المراجعة لا يُحذف آخر ملف له، فلا يبقى بانتظار المراجعة بلا ملف</summary>
        public static bool KeepsLastFile(DrawingKind kind, bool regional, DrawingStatus status) =>
            ReviewedByItself(kind, regional) && status == DrawingStatus.PendingReview;

        private static bool ReviewedByItself(DrawingKind kind, bool regional) => !regional && kind != DrawingKind.Architectural;

        /// <summary>حالة المخطط عند إنشائه: غير المعماري الجغرافي معتمد، والمعماري تتبع حالته نسخه</summary>
        public static DrawingStatus InitialStatus(DrawingKind kind, bool regional) =>
            regional && kind != DrawingKind.Architectural ? DrawingStatus.Approved : DrawingStatus.InPreparation;

        /// <summary>حالة النسخة المعمارية عند إنشائها: الجغرافية معتمدة، والمركزية قيد الإعداد حتى يعتمدها CDA</summary>
        public static DrawingStatus InitialVersionStatus(bool regional) =>
            regional ? DrawingStatus.Approved : DrawingStatus.InPreparation;

        /// <summary>المخطط المركزي المعتمد مقفل (اعتمده غيره بتوقيع)؛ الجغرافي لا يُقفل</summary>
        public static bool IsLocked(DrawingStatus status, bool regional) => !regional && status == DrawingStatus.Approved;

        /// <summary>القسم المُصدِر لمخطط مشروع جغرافي قسمُ تنسيق وارتباط في فرع المشروع</summary>
        public static bool IssuerAllowed(bool regional, int departmentId, IReadOnlySet<int> coordinationDepartments) =>
            !regional || coordinationDepartments.Contains(departmentId);

        /// <summary>حالة المعماري الجغرافي بعد حذف نسخة: معتمد ما بقيت له نسخة، وإلا قيد الإعداد</summary>
        public static DrawingStatus RegionalArchitecturalStatus(bool hasVersions) =>
            hasVersions ? DrawingStatus.Approved : DrawingStatus.InPreparation;
    }
}
