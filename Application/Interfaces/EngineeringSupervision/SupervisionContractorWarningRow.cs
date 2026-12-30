using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>إنذار معتمد على مقاول في أي فرع</summary>
    public sealed record SupervisionContractorWarningRow(int ContractorId, int DocumentId, DateTime DocumentDate, SupervisionWarningReason Reason);
}
