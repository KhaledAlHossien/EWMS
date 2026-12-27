namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>حلّ موعد الزيارة التالية المكتوب في زيارة، ولم تُسجَّل بعدها زيارة (التنبيه الدوري)</summary>
    public sealed record SupervisionNextVisitRow(int DocumentId, string Number, DateTime NextVisitDate, int ContractId, string? ContractNumber, string ContractTitle,
        int BranchId, int? FollowerUserId, string ProjectCode, string ProjectName);
}
