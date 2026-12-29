using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    public sealed record SupervisionContractStageRow(int Id, int BranchId, int ProjectId, string ProjectCode, string ProjectName, SupervisionProjectStatus ProjectStatus,
        int? TenderId, string? Number, string Title, string ContractorName, SupervisionContractStatus Status, DateTime StatusSince, DateTime? ContractDate, DateTime? CertifiedDate);
}
