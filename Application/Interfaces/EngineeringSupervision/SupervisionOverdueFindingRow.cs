namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>ملاحظة مفتوحة فات موعد معالجتها ولم يُنبَّه عنها (التنبيه الدوري)</summary>
    public sealed record SupervisionOverdueFindingRow(int Id, int RefNumber, DateTime DueDate, int ContractId, string? ContractNumber, string ContractTitle,
        int BranchId, int? FollowerUserId, string ProjectCode, string ProjectName);
}
