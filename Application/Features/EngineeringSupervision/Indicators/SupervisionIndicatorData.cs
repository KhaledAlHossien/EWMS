using Application.Features.EngineeringSupervision.Dashboards;
using Application.Interfaces.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Indicators
{
    /// <summary>كل ما تُحسب منه المؤشرات لفترة وسابقتها</summary>
    public sealed class SupervisionIndicatorData
    {
        public required SupervisionPeriod Period { get; init; }
        public required SupervisionPeriod Previous { get; init; }
        public required IReadOnlyList<SupervisionTenderIndicatorRow> Tenders { get; init; }
        public required IReadOnlyList<SupervisionBidIndicatorRow> Bids { get; init; }
        public required IReadOnlyList<SupervisionAwardIndicatorRow> Awards { get; init; }
        public required IReadOnlyList<SupervisionContractIndicatorRow> Contracts { get; init; }
        public required IReadOnlyList<SupervisionGuaranteeIndicatorRow> GuaranteeDecisions { get; init; }
        public required IReadOnlyList<SupervisionHeldTotalRow> HeldGuarantees { get; init; }
        public required IReadOnlyList<SupervisionPenaltyIndicatorRow> Penalties { get; init; }
        public required IReadOnlyList<SupervisionChangeIndicatorRow> Changes { get; init; }
        public required IReadOnlyList<SupervisionWarningIndicatorRow> Warnings { get; init; }
        public required IReadOnlyList<SupervisionChangeLimitRow> ChangedContracts { get; init; }
        public required IReadOnlyList<SupervisionDocumentCountRow> Documents { get; init; }
        public required IReadOnlyList<SupervisionComplaintIndicatorRow> Complaints { get; init; }
        public required SupervisionReturnsRow Returns { get; init; }
        public required SupervisionReturnsRow PreviousReturns { get; init; }
        public required bool WithEstimates { get; init; }
        public required bool WithSecrets { get; init; }

        /// <summary>سجل المقاولين مشترك بين الفروع والمشاريع: فارغ حين يُطلب مشروع أو مسار أو جهة أو مقاول بعينه</summary>
        public IReadOnlyList<SupervisionContractorCountRow>? Contractors { get; init; }
        public IReadOnlyList<DateTime> NewContractors { get; init; } = [];
        /// <summary>المتعثر الآن؛ فارغ حين يُطلب مسار أو جهة أو مقاول بعينه</summary>
        public IReadOnlyList<SupervisionWaiting>? Late { get; init; }
    }
}
