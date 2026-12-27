using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Visits
{
    public static class SupervisionVisitRules
    {
        public const int MaxFindings = 100;
        public const int MaxChecks = 200;
        public const int MaxFollowUps = 500;

        /// <summary>أنواع الزيارة في P_03؛ وكشف لجنة الجودة له تقريره</summary>
        public static bool IsVisitType(int value) =>
            (SupervisionVisitType)value is SupervisionVisitType.Periodic or SupervisionVisitType.Final or SupervisionVisitType.Emergency;

        /// <summary>نتائج الفحص: ثلاث في P_03، وأربعة تقييمات في تقرير لجنة الجودة PC_02_02</summary>
        public static bool IsCheckResult(int value, bool quality) => quality
            ? (SupervisionCheckResult)value is SupervisionCheckResult.Conforming or SupervisionCheckResult.ConformingWithNotes
                or SupervisionCheckResult.NonConforming or SupervisionCheckResult.SevereNonConformity
            : (SupervisionCheckResult)value is SupervisionCheckResult.Conforming or SupervisionCheckResult.NonConforming or SupervisionCheckResult.NeedsTest;

        public static bool IsNonConforming(SupervisionCheckResult result) =>
            result is SupervisionCheckResult.NonConforming or SupervisionCheckResult.SevereNonConformity;

        /// <summary>موعد معالجة قبل الكشف نفسه خطأ كتابة</summary>
        public static bool DueAfter(IEnumerable<DateTime?>? dates, DateTime visitedAt) =>
            dates?.All(d => d == null || d.Value.Date >= SupervisionRules.Local(visitedAt).Date) ?? true;

        public static SupervisionVisitState StateOf(SupervisionDocumentStatus status, DateTime? enteredAt, DateTime plannedAt, DateTime now) => status switch
        {
            SupervisionDocumentStatus.Cancelled => SupervisionVisitState.Cancelled,
            SupervisionDocumentStatus.Archived => SupervisionVisitState.Archived,
            _ when enteredAt != null => SupervisionVisitState.AwaitingArchive,
            _ when plannedAt > now => SupervisionVisitState.Planned,
            _ => SupervisionVisitState.AwaitingResults
        };

        /// <summary>
        /// مضت مهلة إدخال النتائج: من موعد الزيارة، أو من تسجيلها إن سُجّلت بعد موعدها (زيارة تمت ثم أُدخلت لا يُذكَّر بها فوراً)
        /// </summary>
        public static bool ResultsOverdue(DateTime plannedAt, DateTime createdAt, int entryDays, DateTime now) =>
            (plannedAt > createdAt ? plannedAt : createdAt).AddDays(entryDays) <= now;
    }
}
