using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Dashboards
{
    /// <summary>معاملة تقف عند خطوة: ما هي، ومنذ متى، وعند من (أشخاص بأعيانهم، أو من يملك صلاحية الخطوة)</summary>
    public sealed record SupervisionWaiting(SupervisionEntityType EntityType, int EntityId, int BranchId, string? Number, string Title,
        SupervisionWaitingStep Step, DateTime Since, IReadOnlyList<SupervisionWaitingParty> Parties)
    {
        public int? ProjectId { get; init; }
        public string? ProjectCode { get; init; }
        public string? ProjectName { get; init; }
        public int? TenderId { get; init; }
        public int? ContractId { get; init; }
        public string? ContractorName { get; init; }
        /// <summary>الوثيقة التي تقف المعاملة عندها</summary>
        public int? DocumentId { get; init; }
        public SupervisionDocumentKind? DocumentKind { get; init; }
        public string? DocumentNumber { get; init; }
    }
}
