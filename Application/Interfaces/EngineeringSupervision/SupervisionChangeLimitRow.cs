using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>عقد قائم غيّرت أوامره قيمته، وما بلغته من حدها</summary>
    public sealed record SupervisionChangeLimitRow(int ContractId, string? Number, string Title, string ContractorName, int BranchId, int ProjectId, string ProjectCode, string ProjectName,
        SupervisionCurrency Currency, decimal Value, decimal LimitPercent, decimal Increases, decimal Decreases);
}
