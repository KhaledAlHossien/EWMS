using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>وثيقة بانتظار التواقيع؛ بلا مشروع لقراري لجنتي الفض</summary>
    public sealed record SupervisionWaitingDocumentRow(int Id, int BranchId, int? ProjectId, string? ProjectCode, string? ProjectName, SupervisionProjectStatus? ProjectStatus,
        int? ContractId, string? ContractorName, SupervisionDocumentKind Kind, string Number, int CreatedByUserId, string CreatedByName, DateTime? SubmittedAt, DateTime MovedAt);
}
