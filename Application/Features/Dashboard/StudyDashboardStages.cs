using Domain.Entities.CentralStudiesBranch;

namespace Application.Features.Dashboard
{
    /// <summary>مرحلة الدراسة في لوحة المؤشرات — لكل دراسة مرحلة واحدة</summary>
    public enum StudyDashboardStage { AwaitingAssignment, Assigned, Responded, StartOrdered, Delivered, Cancelled }

    public static class StudyDashboardStages
    {
        /// <summary>
        /// أول شرط ينطبق يحدد المرحلة (عقد الواجهة 2026-12-07). «ملغى» = الطلب أو المشروع ملغى، أو أعمق مستند موجود ملغى
        /// (المستند الملغى لا يُعاد إصداره: مستند واحد لكل خطوة). المشروع المعاد تفعيله لم يعد ملغى.
        /// </summary>
        public static StudyDashboardStage Of(
            StudyDocumentStatus request, StudyDocumentStatus? assignment, StudyDocumentStatus? response,
            StudyDocumentStatus? diwan, StudyDocumentStatus? startOrder, StudyProjectStatus? project)
        {
            var deepest = startOrder ?? diwan ?? response ?? assignment;

            if (request == StudyDocumentStatus.Cancelled || project == StudyProjectStatus.Cancelled
                || (project == null && deepest == StudyDocumentStatus.Cancelled))
                return StudyDashboardStage.Cancelled;
            if (project == StudyProjectStatus.Completed) return StudyDashboardStage.Delivered;
            // وجود المشروع يكفي: مشاريع الإحالة المباشرة القديمة للأفرع الجغرافية بلا أمر بدء
            if (project != null || startOrder == StudyDocumentStatus.Approved) return StudyDashboardStage.StartOrdered;
            // لا مرحلة للديوان (لوحة Power BI المعتمدة): الرد الذي في الديوان، أو يُعدَّل بطلبه، رُدَّ عليه
            var diwanOpen = diwan != null && diwan != StudyDocumentStatus.Cancelled;
            if (response == StudyDocumentStatus.Approved || diwanOpen) return StudyDashboardStage.Responded;
            return assignment == StudyDocumentStatus.Approved ? StudyDashboardStage.Assigned : StudyDashboardStage.AwaitingAssignment;
        }
    }
}
