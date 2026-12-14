using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;

namespace Application.Features.CentralStudies.Responses
{
    /// <summary>
    /// ما يجب أن يكتبه كل طرف في إشعار الرد قبل توقيعه (قرار المستخدم 2026-12-03) — مصدر واحد للإرسال والتوقيع وأعلام الواجهة:
    /// القسم المتابع: مساحة الموقع العام، ونوع بناء واحد على الأقل بتفاصيله وسعره (يُفحص عند الإرسال للاعتماد وعند توقيعه).
    /// التخطيط وإدارة المشاريع: المدة اللازمة، واختصاص هندسي واحد على الأقل في الكوادر (الموارد اللوجستية اختيارية).
    /// التوصية «غير متاح» لا يُشترط معها شيء من ذلك: الدراسة تتوقف بعد الرد.
    /// </summary>
    public static class StudyResponseParts
    {
        /// <summary>الناقص من جزء القسم المتابع (فارغة = مكتمل)</summary>
        public static List<string> FollowingMissing(StudyAssignmentResponse e)
        {
            var missing = new List<string>();
            if (e.Recommendation == StudyRecommendation.NotAvailable) return missing;
            if (e.SiteArea is not > 0) missing.Add("مساحة الموقع العام");
            if (!e.Buildings.Any(b => b.Details.Count > 0)) missing.Add("نوع بناء واحد على الأقل بتفاصيله (الرمز والوظيفة والمساحة)");
            else if (e.CostItems.Count == 0 || e.CostItems.Any(c => c.UnitPrice <= 0)) missing.Add("سعر المتر المربع لكل مبنى");
            return missing;
        }

        /// <summary>الناقص من جزء التخطيط وإدارة المشاريع (فارغة = مكتمل)</summary>
        public static List<string> PlanningMissing(StudyAssignmentResponse e)
        {
            var missing = new List<string>();
            if (e.Recommendation == StudyRecommendation.NotAvailable) return missing;
            if (e.RequiredDays is not > 0) missing.Add("المدة اللازمة لإعداد الدراسة");
            if (!e.StaffEstimates.Any(s => s.StaffCount > 0)) missing.Add("اختصاص هندسي واحد على الأقل في الكوادر المقترحة");
            return missing;
        }

        /// <summary>
        /// ما يمنع الاعتماد على سطر توقيع الرد (null = لا مانع). القسم المتابع يُكمل جزءه؛ التخطيط يُكمل جزءه؛
        /// رئيس الفرع (التوقيع الأخير منذ 2026-12-10، يعتمد الرد قبل الديوان) يُفحص عنده الجزآن معاً.
        /// التخطيط يُفحص عنده جزء القسم المتابع أيضاً (رد أُرسل قبل قاعدة 2026-12-03). الرفض متاح دائماً.
        /// </summary>
        public static string? BlockedApproval(StudyAssignmentResponse e, StudySignerRole role)
        {
            var following = FollowingMissing(e);
            if (role == StudySignerRole.FollowingDepartment)
                return following.Count == 0 ? null : $"أكمل جزء القسم المتابع قبل التوقيع: {Join(following)}";
            if (role == StudySignerRole.BranchHead)
            {
                var parts = following.Concat(PlanningMissing(e)).ToList();
                return parts.Count == 0 ? null
                    : $"إشعار الرد ناقص ({Join(parts)}) — ارفضه ليُكمله القسم المتابع والتخطيط";
            }
            if (role != StudySignerRole.PlanningAndProjects) return null;
            var planning = PlanningMissing(e);
            if (planning.Count > 0)
                return $"أكمل جزء التخطيط وإدارة المشاريع قبل التوقيع: {Join(planning)} — من زر «جزء التخطيط»";
            return following.Count == 0 ? null
                : $"جزء القسم المتابع ناقص ({Join(following)}) — ارفض الرد ليعيده القسم المتابع مكتملاً";
        }

        public static string Join(IEnumerable<string> items) => string.Join("، ", items);
    }
}
