using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Visits
{
    public static class SupervisionVisitRules
    {
        public const int MaxFindings = 100;
        public const int MaxChecks = 200;
        public const int MaxFollowUps = 500;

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
