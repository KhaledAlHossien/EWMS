using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>عقد ينتظر توقيعه أو تصديقه أو أمر مباشرته، أو بوشر ولم يظهر بدء العمل فيه، ولم يُنبَّه بموعد خطوته بعد (التنبيه الدوري)</summary>
    public sealed record SupervisionContractStepRow(int ContractId, string? Number, string Title, SupervisionContractStatus Status, DateTime StatusSince,
        DateTime? ContractDate, DateTime? CertifiedDate, DateTime? CommencementDate, int BranchId, int? FollowerUserId, string ProjectCode, string ProjectName);
}
