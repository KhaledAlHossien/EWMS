namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>زيارة لم تُدخل نتائجها ولم يُذكَّر بها (التنبيه الدوري)</summary>
    public sealed record SupervisionVisitDueRow(int DocumentId, string Number, DateTime PlannedAt, DateTime CreatedAt, int BranchId, int? FollowerUserId,
        string ProjectCode, string ProjectName, List<int> StaffIds);
}
