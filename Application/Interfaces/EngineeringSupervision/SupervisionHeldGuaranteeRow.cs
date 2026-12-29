using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>كفالة محجوزة: على عقد، أو على عرض (وعندها حالة عمليته)</summary>
    public sealed record SupervisionHeldGuaranteeRow(int Id, int BranchId, int ProjectId, string ProjectCode, string ProjectName, string ContractorName,
        SupervisionGuaranteeKind Kind, SupervisionGuaranteeForm Form, string? Number, decimal Amount, SupervisionCurrency Currency, DateTime? ExpiryDate,
        SupervisionContractStatus? ContractStatus, SupervisionTenderStatus? TenderStatus, SupervisionBidStatus? BidStatus);
}
