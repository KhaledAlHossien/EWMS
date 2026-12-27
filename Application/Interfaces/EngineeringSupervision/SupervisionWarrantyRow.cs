namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>عقد مستلم مؤقتاً يقترب ضمانه من نهايته أو انتهى، ولم تبدأ خطوات استلامه النهائي (التنبيه الدوري)</summary>
    public sealed record SupervisionWarrantyRow(int ContractId, string? Number, string Title, DateTime WarrantyEnd,
        int BranchId, int? FollowerUserId, string ProjectCode, string ProjectName);
}
